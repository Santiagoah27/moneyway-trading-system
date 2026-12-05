Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Mt5CorrelatedTickEvidence.ps1')

function Convert-Mt5WindowUtc([string]$Value) {
    if ($Value -cnotmatch '^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$') { throw 'window_requires_whole_second_explicit_utc' }
    [datetimeoffset]::ParseExact($Value, 'yyyy-MM-ddTHH:mm:ss\Z', [cultureinfo]::InvariantCulture,
        [Globalization.DateTimeStyles]::AssumeUniversal)
}

function Read-Mt5UnattendedPlan([string]$Path, [string]$ApprovedSha256) {
    $file = Read-Mt5TickFile $Path -Json
    $p = $file.data
    $diagnostic = $p.schema -ceq 'moneyway.mt5-unattended-diagnostic-plan/v1'
    if ($file.sha256 -cne $ApprovedSha256 -or (-not $diagnostic -and $p.schema -cne 'moneyway.mt5-unattended-correlation-plan/v1') -or
        $p.window_nonce -cnotmatch '^[0-9a-f]{64}$' -or $p.symbol -cne 'US100' -or $p.server -cne 'OANDA_Global-Demo-1' -or
        $p.reference_host -notmatch '^[A-Za-z0-9][A-Za-z0-9.-]{0,252}$' -or $p.query_timeout_ms -isnot [int] -or
        $p.query_timeout_ms -lt 1000 -or $p.query_timeout_ms -gt 30000 -or
        (-not $diagnostic -and ($p.host_deviation_budget_ms -isnot [int] -or
        $p.host_deviation_budget_ms -lt 0 -or $p.host_deviation_budget_ms -gt 60000 -or
        ($p.maximum_validity_ms -isnot [int] -and $p.maximum_validity_ms -isnot [long]) -or $p.maximum_validity_ms -le 0 -or
        $p.maximum_validity_ms -gt [timespan]::FromDays(1).TotalMilliseconds)) -or $p.attempts -isnot [array] -or
        $p.attempts.Length -lt 1 -or $p.attempts.Length -gt 32 -or $p.canonical_admission_permitted -isnot [bool] -or
        $p.canonical_admission_permitted -or $p.operational_signal -isnot [bool] -or $p.operational_signal) {
        throw 'invalid_or_unapproved_unattended_plan'
    }
    if ($diagnostic) {
        if ($p.maximum_external_queries -isnot [int] -or $p.maximum_external_queries -ne 2 * $p.attempts.Length -or
            @($p.PSObject.Properties.Name | Where-Object { $_ -in @('clock_policy_basis','host_deviation_budget_ms','maximum_validity_ms','maximum_drift_ppm') }).Count -ne 0) {
            throw 'invalid_diagnostic_query_scope_or_policy'
        }
    } else {
        $basis = Read-Mt5TickFile $p.clock_policy_basis.path -Raw
        if ($basis.sha256 -cne $p.clock_policy_basis.sha256) { throw 'clock_policy_basis_hash_mismatch' }
    }
    $from = Convert-Mt5WindowUtc $p.starts_utc
    $through = Convert-Mt5WindowUtc $p.expires_utc
    $bogota = [timespan]::FromHours(-5)
    if ($from -ge $through -or $from.ToOffset($bogota).ToString('yyyy-MM-dd') -cne $p.operating_date -or
        $through.ToOffset($bogota).ToString('yyyy-MM-dd') -cne $p.operating_date) { throw 'window_scope_not_one_bogota_day' }
    $last = $from
    $slots = @($p.attempts | ForEach-Object {
        $begin = Convert-Mt5WindowUtc $_.starts_utc
        $end = Convert-Mt5WindowUtc $_.expires_utc
        $seconds = ($end - $begin).TotalSeconds
        if ($begin -lt $last -or $end -gt $through -or $seconds -lt 1 -or $seconds -gt 900 -or
            $seconds * 1000 -le 2 * $p.query_timeout_ms) { throw 'invalid_or_overlapping_authorized_attempts' }
        $last = $end
        [pscustomobject]@{ start = $begin; end = $end; limit = [int]$seconds }
    })
    [pscustomobject]@{ approved = $p; sha256 = $file.sha256; text = $file.text; start = $from; end = $through; slots = $slots; diagnostic = $diagnostic
        offer = "moneyway.mt5-correlated-tick-window/v1`n$($p.window_nonce)`n$($file.sha256)`n$($from.ToUnixTimeSeconds())`n$($through.ToUnixTimeSeconds())`n$($slots.Length)`nUS100`n" }
}

function Get-Mt5WindowDirectory([string]$Root, $Plan) {
    if ($Plan.approved.window_nonce -cnotmatch '^[0-9a-f]{64}$') { throw 'invalid_window_nonce' }
    Join-Path (Join-Path $Root 'windows') $Plan.approved.window_nonce
}

function Initialize-Mt5UnattendedWindow([string]$Root, $Plan) {
    if ([datetimeoffset]::UtcNow -ge $Plan.start) { throw 'unattended_window_already_started_or_expired' }
    Assert-Mt5TickLocalPath ([IO.Path]::GetDirectoryName($Root))
    $directory = Get-Mt5WindowDirectory $Root $Plan
    foreach ($parent in @($Root, (Split-Path -LiteralPath $directory))) {
        if (Test-Path -LiteralPath $parent) { Assert-Mt5TickLocalPath $parent }
    }
    if (Test-Path -LiteralPath $directory) { throw 'duplicate_window_directory' }
    [IO.Directory]::CreateDirectory($directory) | Out-Null
    Publish-Mt5TickFile (Join-Path $directory 'approved-plan.json') $Plan.text
    Publish-Mt5TickFile (Join-Path $directory 'window.txt') $Plan.offer
    [pscustomobject]@{ WindowNonce = $Plan.approved.window_nonce; Directory = $directory; PlanSha256 = $Plan.sha256 }
}

function Get-Mt5UnattendedClock {
    [pscustomobject]@{ utc = [datetimeoffset]::UtcNow; ticks = [Diagnostics.Stopwatch]::GetTimestamp() }
}

function Get-Mt5WindowBudget($Current, $Origin, $Previous, [datetimeoffset]$Deadline, [int]$DeviationMs) {
    $frequency = [Diagnostics.Stopwatch]::Frequency
    $elapsed = ($Current.ticks - $Origin.ticks) * 1000.0 / $frequency
    $step = ($Current.ticks - $Previous.ticks) * 1000.0 / $frequency
    if ($elapsed -lt 0 -or $step -lt 0 -or $Current.utc -lt $Previous.utc -or
        [math]::Abs(($Current.utc - $Origin.utc).TotalMilliseconds - $elapsed) -gt $DeviationMs -or
        [math]::Abs(($Current.utc - $Previous.utc).TotalMilliseconds - $step) -gt $DeviationMs) { throw 'window_host_clock_discontinuity' }
    [long][math]::Floor([math]::Min(($Deadline - $Current.utc).TotalMilliseconds, ($Deadline - $Origin.utc).TotalMilliseconds - $elapsed))
}

function Measure-Mt5DiagnosticWindowClock($Current, $Origin, $Previous, [datetimeoffset]$Deadline, $Measurements) {
    $frequency = [Diagnostics.Stopwatch]::Frequency
    $elapsed = ($Current.ticks - $Origin.ticks) * 1000.0 / $frequency
    $residual = ($Current.utc - $Origin.utc).TotalMilliseconds - $elapsed
    $stepResidual = ($Current.utc - $Previous.utc).TotalMilliseconds -
        ($Current.ticks - $Previous.ticks) * 1000.0 / $frequency
    $Measurements.minimum_residual_ms = [math]::Min($Measurements.minimum_residual_ms, $residual)
    $Measurements.maximum_residual_ms = [math]::Max($Measurements.maximum_residual_ms, $residual)
    if ([math]::Abs($stepResidual) -gt [math]::Abs($Measurements.largest_step_residual_ms)) {
        $Measurements.largest_step_residual_ms = $stepResidual
        $Measurements.largest_step_at_host_utc_candidate = $Current.utc.ToString('o')
    }
    if ($Current.ticks -lt $Previous.ticks -or $Current.utc -lt $Previous.utc) { throw 'diagnostic_clock_regression' }
    [long][math]::Floor([math]::Min(($Deadline - $Current.utc).TotalMilliseconds, ($Deadline - $Origin.utc).TotalMilliseconds - $elapsed))
}

function Invoke-Mt5UnattendedWindow {
    param([string]$Root, $Plan, [scriptblock]$ReadClock = { Get-Mt5UnattendedClock },
        [scriptblock]$Pause = { Start-Sleep -Milliseconds 100 },
        [scriptblock]$RunAttempt = { param($root, $limit, $reference, $timeout, $budget, $publish, $unqualified)
            Invoke-Mt5TickSession $root $limit $reference $timeout $budget $publish -UnqualifiedDiagnostic:$unqualified })

    $directory = Get-Mt5WindowDirectory $Root $Plan
    $window = Read-Mt5TickFile (Join-Path $directory 'window.txt')
    $retained = Read-Mt5TickFile (Join-Path $directory 'approved-plan.json') -Raw
    if ($window.text -cne $Plan.offer -or $retained.sha256 -cne $Plan.sha256) { throw 'prepared_window_integrity_mismatch' }
    $origin = & $ReadClock
    if ($origin.utc -ge $Plan.end) { throw 'window_authorization_expired' }
    Publish-Mt5TickFile (Join-Path $directory 'run.lock') ($Plan.sha256 + "`n")
    $state = @{ last = $origin; capture_end = $null; native = $null; offsets = @() }
    $clock = [ordered]@{ minimum_residual_ms = 0.0; maximum_residual_ms = 0.0; largest_step_residual_ms = 0.0
        largest_step_at_host_utc_candidate = $null }
    $attempts = [Collections.Generic.List[object]]::new()
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $p = $Plan.approved
    $status = 'window_deadline'
    $ready = $null
    $terminal = Join-Path $directory 'terminal-end.txt'
    $stop = Join-Path $directory 'stop.txt'

    function ObserveBudget($now, [datetimeoffset]$Deadline) {
        $remaining = if ($Plan.diagnostic) { Measure-Mt5DiagnosticWindowClock $now $origin $state.last $Deadline $clock }
            else { Get-Mt5WindowBudget $now $origin $state.last $Deadline $p.host_deviation_budget_ms }
        $state.last = $now
        $remaining
    }

    function WindowBudget([datetimeoffset]$Deadline) {
        $now = & $ReadClock
        $remaining = ObserveBudget $now $Deadline
        if ($now.utc -ge $Plan.end) { return 0L }
        if (Test-Path -LiteralPath $terminal) { throw 'window_terminal_ended' }
        if (Test-Path -LiteralPath $stop) { throw 'window_cancelled' }
        if (-not $Plan.diagnostic -and $null -ne $state.capture_end -and ($now.utc - $state.capture_end).TotalMilliseconds -ge $p.maximum_validity_ms) {
            throw 'window_calibration_support_expired'
        }
        $remaining
    }

    try {
        for ($index = 0; $index -lt $Plan.slots.Length; $index++) {
            $slot = $Plan.slots[$index]
            $number = $index + 1
            while ((WindowBudget $slot.end) -gt 0 -and ($state.last.utc -lt $slot.start -or
                ($Plan.diagnostic -and ($state.last.ticks - $origin.ticks) / [Diagnostics.Stopwatch]::Frequency -lt
                    ($slot.start - $origin.utc).TotalSeconds))) { & $Pause }
            if ((WindowBudget $slot.end) -le 0) {
                $attempts.Add([pscustomobject]@{ attempt = $number; status = 'missed_authorized_slot' })
                # Advance the EA and authorization together. A later slot cannot consume an earlier slot's dispatch.
                throw 'window_attempt_slot_expired'
            }
            $readyFile = Join-Path $directory 'window-ready.txt'
            if (-not (Test-Path -LiteralPath $readyFile)) { throw 'window_ea_readiness_not_verified' }
            $ready = Read-Mt5TickFile $readyFile
            if ($ready.text -cne ($window.sha256 + "`n")) { throw 'window_ea_readiness_not_verified' }
            $dispatch = Join-Path $directory ('attempt-{0:D2}.txt' -f $number)
            $result = & $RunAttempt $Root $slot.limit $p.reference_host $p.query_timeout_ms { WindowBudget $slot.end } {
                param([string]$Nonce)
                if ($Nonce -cnotmatch '^[0-9a-f]{64}$' -or -not $seen.Add($Nonce)) { throw 'window_duplicate_attempt_nonce' }
                if ((WindowBudget $slot.end) -le 0) { throw 'window_attempt_slot_expired' }
                Publish-Mt5TickFile $dispatch "$Nonce`n$($slot.start.ToUnixTimeSeconds())`n$($slot.end.ToUnixTimeSeconds())`n"
            } $Plan.diagnostic
            $evidence = Read-Mt5TickFile $result.ReportPath -Json
            $dispatchEvidence = Read-Mt5TickFile $dispatch
            $retainedEvidence = $evidence.data
            if ($evidence.sha256 -cne $result.SHA256 -or
                $dispatchEvidence.text -cne "$($result.Nonce)`n$($slot.start.ToUnixTimeSeconds())`n$($slot.end.ToUnixTimeSeconds())`n" -or
                -not $seen.Contains($result.Nonce) -or $retainedEvidence.nonce -cne $result.Nonce -or
                ($Plan.diagnostic -and $retainedEvidence.schema -cne 'moneyway.mt5-unqualified-diagnostic-tick-evidence')) {
                throw 'window_attempt_evidence_integrity_failed'
            }
            $available = & $ReadClock
            $remaining = ObserveBudget $available $slot.end
            $attemptStatus = if ($remaining -le 0) { 'evidence_available_after_slot' } else { $result.Reason }
            $observed = [pscustomobject]@{ plan_sha256 = $Plan.sha256; attempt = $number; nonce = $result.Nonce; status = $attemptStatus
                evidence = $result.ReportPath; sha256 = $evidence.sha256; dispatch_sha256 = $dispatchEvidence.sha256
                available_host_utc_candidate = $available.utc.ToString('o')
                available_monotonic = $available.ticks; monotonic_frequency = [Diagnostics.Stopwatch]::Frequency }
            if ($Plan.diagnostic) {
                $observed | Add-Member -NotePropertyName temporal_qualification -NotePropertyValue 'unqualified_diagnostic_only'
                $observed | Add-Member -NotePropertyName host_wall_minus_monotonic_ms -NotePropertyValue (
                    ($available.utc - $origin.utc).TotalMilliseconds - ($available.ticks - $origin.ticks) * 1000.0 / [Diagnostics.Stopwatch]::Frequency)
                if ($retainedEvidence.assessment.classification -ceq 'context_specific') {
                    $native = [long]$retainedEvidence.response.tick.time_msc
                    $observed | Add-Member -NotePropertyName native_tick_order -NotePropertyValue $(
                        if ($null -eq $state.native) { 'first_observed' }
                        elseif ($native -le $state.native) { 'regressed_or_duplicate' }
                        else { 'advanced' })
                    $state.native = $native
                }
            }
            $observedPath = Join-Path $directory ('attempt-{0:D2}-observed.json' -f $number)
            Publish-Mt5TickFile $observedPath (($observed | ConvertTo-Json -Depth 5) + "`n")
            $observed | Add-Member -NotePropertyName observation_sha256 -NotePropertyValue (Read-Mt5TickFile $observedPath -Raw).sha256
            $attempts.Add($observed)
            if ($remaining -le 0) { throw 'window_attempt_evidence_not_available_in_slot' }
            if (-not $Plan.diagnostic -and $retainedEvidence.assessment.classification -ceq 'context_specific') {
                $native = [long]$retainedEvidence.response.tick.time_msc
                if ($null -ne $state.native -and $native -le $state.native) { throw 'window_native_tick_regression_or_duplicate' }
                $hypotheses = @($retainedEvidence.assessment.policy_hypotheses | Where-Object within_uncorrected_host_observation_interval |
                    ForEach-Object policy_offset_seconds)
                if ($hypotheses.Count -eq 0) {
                    $observed | Add-Member -NotePropertyName clock_support -NotePropertyValue 'window_clock_hypothesis_unresolved'
                    continue
                }
                if ($state.offsets.Count -gt 0) { $hypotheses = @($hypotheses | Where-Object { $_ -in $state.offsets }) }
                if ($hypotheses.Count -eq 0) { throw 'window_conflicting_clock_hypotheses' }
                $state.offsets = $hypotheses
                $state.native = $native
                $state.capture_end = [datetimeoffset]::Parse($retainedEvidence.bounds.receipt_after.utc_candidate)
            }
        }
        while ((WindowBudget $Plan.end) -gt 0) { & $Pause }
    } catch {
        $status = $_.Exception.Message
    } finally {
        if (-not (Test-Path -LiteralPath $stop)) { Publish-Mt5TickFile $stop ($Plan.sha256 + "`n") }
    }
    # Collect the EA's acknowledgement locally. No attempts or reference queries run here.
    $cleanup = [Diagnostics.Stopwatch]::StartNew()
    while ($null -ne $ready -and $cleanup.ElapsedMilliseconds -lt 1000 -and -not (Test-Path -LiteralPath $terminal)) {
        Start-Sleep -Milliseconds 50
    }
    $diagnostics = if (Test-Path -LiteralPath $terminal) { Read-Mt5TickFile $terminal } else { $null }
    $policyBasisHash = $null
    if (-not $Plan.diagnostic) { $policyBasisHash = $p.clock_policy_basis.sha256 }
    $report = [pscustomobject][ordered]@{ schema = 'moneyway.mt5-unattended-correlation-report/v1'; plan_sha256 = $Plan.sha256
        window_nonce = $p.window_nonce; window_offer_sha256 = $window.sha256; status = $status
        ea_ready_sha256 = if ($null -ne $ready) { $ready.sha256 } else { $null }
        monotonic_frequency = [Diagnostics.Stopwatch]::Frequency; clock_policy_basis_sha256 = $policyBasisHash
        terminal_end = $diagnostics; attempts = $attempts.ToArray(); remaining_offset_hypotheses = @($state.offsets)
        temporal_qualification = 'requires_independent_review_and_exact_m1_receipt_binding'; canonical_ready = $false
        canonical_admission_permitted = $false; operational_signal = $false }
    if ($Plan.diagnostic) {
        $report.schema = 'moneyway.mt5-unattended-diagnostic-report/v1'
        $report.temporal_qualification = 'unqualified_diagnostic_only'
        $report | Add-Member -NotePropertyName maximum_external_queries -NotePropertyValue $p.maximum_external_queries
        $report | Add-Member -NotePropertyName host_clock_measurements -NotePropertyValue $clock
    }
    $path = Join-Path $directory 'window-report.json'
    Publish-Mt5TickFile $path (($report | ConvertTo-Json -Depth 12 -Compress:$Plan.diagnostic) + "`n")
    [pscustomobject]@{ ReportPath = $path; Status = $status; SHA256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
}
