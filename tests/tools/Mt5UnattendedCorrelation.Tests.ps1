# Synthetic clock and terminal protocol only. All clock query functions are replaced with fail-closed stubs.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../tools/market-data/mt5/Mt5UnattendedCorrelation.ps1')

function Get-Mt5TickReference { throw 'external_reference_access_in_synthetic_test' }
function Invoke-Mt5BoundedTimeQuery { throw 'external_time_query_in_synthetic_test' }
function Check($condition) { if (-not $condition) { throw 'assertion_failed' } }
function Reject([scriptblock]$action, [string]$reason) {
    $actual = $null
    try { & $action | Out-Null } catch { $actual = $_.Exception.Message }
    if ($actual -cne $reason) { throw "Expected $reason, got $actual" }
}

function Fixture([string]$Scenario) {
    $temp = Join-Path ([IO.Path]::GetTempPath()) ('moneyway-unattended-test-' + [guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($temp) | Out-Null
    $root = Join-Path $temp 'receipts'
    $day = [datetimeoffset]::UtcNow.ToOffset([timespan]::FromHours(-5)).Date.AddDays(1)
    $beforeLondon = ([datetimeoffset]::new($day, [timespan]::FromHours(-5))).AddHours(1).AddMinutes(50).ToUniversalTime()
    function Iso([datetimeoffset]$At) { $At.ToString('yyyy-MM-ddTHH:mm:ss\Z') }
    $prep = $beforeLondon.AddHours(6).AddMinutes(10)
    try {
        $basis = Join-Path $temp 'basis.txt'
        Publish-Mt5TickFile $basis 'synthetic evidence basis only'
        $data = [ordered]@{ schema = 'moneyway.mt5-unattended-correlation-plan/v1'; window_nonce = New-Mt5TickNonce
            server = 'OANDA_Global-Demo-1'; symbol = 'US100'; operating_date = $day.ToString('yyyy-MM-dd')
            starts_utc = Iso $beforeLondon; expires_utc = Iso $prep; reference_host = 'synthetic.invalid'; query_timeout_ms = 1000
            host_deviation_budget_ms = 1; maximum_validity_ms = 28800000
            canonical_admission_permitted = $false; operational_signal = $false
            clock_policy_basis = @{ path = $basis; sha256 = (Read-Mt5TickFile $basis).sha256 }
            attempts = @(@{ starts_utc = Iso $beforeLondon; expires_utc = Iso $beforeLondon.AddMinutes(2) },
                @{ starts_utc = Iso $prep.AddMinutes(-15); expires_utc = Iso $prep.AddMinutes(-13) }) }
        if ($Scenario -ceq 'support-expired') { $data.maximum_validity_ms = 60000 }
        if ($Scenario -ceq 'overlap') { $data.attempts[1].starts_utc = Iso $beforeLondon.AddMinutes(1) }
        $path = Join-Path $temp 'plan.json'
        Publish-Mt5TickFile $path (ConvertTo-Json $data -Depth 8)
        $pin = (Read-Mt5TickFile $path).sha256
        Reject { Read-Mt5UnattendedPlan $path ('b' * 64) } 'invalid_or_unapproved_unattended_plan'
        if ($Scenario -ceq 'overlap') { Reject { Read-Mt5UnattendedPlan $path $pin } 'invalid_or_overlapping_authorized_attempts'; return }
        $plan = Read-Mt5UnattendedPlan $path $pin
        $prepared = Initialize-Mt5UnattendedWindow $root $plan
        Reject { Initialize-Mt5UnattendedWindow $root $plan } 'duplicate_window_directory'
        $windowFile = Join-Path $prepared.Directory 'window.txt'
        $endFile = Join-Path $prepared.Directory 'terminal-end.txt'
        Publish-Mt5TickFile (Join-Path $prepared.Directory 'window-ready.txt') ((Read-Mt5TickFile $windowFile).sha256 + "`n")
        $fake = @{ wall = $beforeLondon; seconds = 0L; dispatched = 0; nonce = $null }
        $frequency = [Diagnostics.Stopwatch]::Frequency
        $read = { [pscustomobject]@{ utc = $fake.wall; ticks = $fake.seconds * $frequency } }
        $pause = {
            $fake.wall = $fake.wall.AddMinutes(1); $fake.seconds += 60
            if ($Scenario -ceq 'clock-step') { $fake.wall = $fake.wall.AddSeconds(5) }
            if ($Scenario -ceq 'disconnect' -and -not (Test-Path -LiteralPath $endFile)) {
                Publish-Mt5TickFile $endFile "window_disconnected`n0`n0`n"
            }
            if ($fake.wall -ge $prep -and -not (Test-Path -LiteralPath $endFile)) {
                Publish-Mt5TickFile $endFile "window_deadline`n0`n0`n"
            }
        }
        $run = {
            param($base, $limit, $reference, $timeout, $budget, $publish)
            Check ((& $budget) -gt 0)
            $fake.dispatched++
            $nonce = if ($Scenario -ceq 'duplicate' -and $fake.dispatched -gt 1) { $fake.nonce } else { New-Mt5TickNonce }
            $fake.nonce = $nonce
            & $publish $nonce
            $offset = if ($Scenario -ceq 'conflict' -and $fake.dispatched -gt 1) { 10800 } else { 7200 }
            $stale = $Scenario -ceq 'stale' -and $fake.dispatched -eq 1
            $attempt = [pscustomobject]@{ nonce = $nonce; outcome = if ($stale) { 'data_unavailable' } else { 'captured' }
                bounds = @{ receipt_after = @{ utc_candidate = $fake.wall.ToString('o') } }
                response = @{ tick = @{ time_msc = ($fake.wall.ToUnixTimeSeconds() + $offset) * 1000 } }
                assessment = @{ classification = if ($stale) { 'data_unavailable' } else { 'context_specific' }
                    policy_hypotheses = @(@{ policy_offset_seconds = $offset; within_uncorrected_host_observation_interval = $true }) } }
            $evidence = Join-Path $temp ($nonce + '.json')
            Publish-Mt5TickFile $evidence (ConvertTo-Json $attempt -Depth 8)
            $actual = (Read-Mt5TickFile $evidence).sha256
            [pscustomobject]@{ ReportPath = $evidence; SHA256 = if ($Scenario -ceq 'tampered') { 'a' * 64 } else { $actual }
                Nonce = $nonce; Reason = if ($stale) { 'cached_tick_only' } else { 'subsequent_ontick_timestamp_progressed' } }
        }
        if ($Scenario -ceq 'expired') {
            $fake.wall = $prep
            Reject { Invoke-Mt5UnattendedWindow $root $plan $read $pause $run } 'window_authorization_expired'
            Check ($fake.dispatched -eq 0)
            return
        }
        $result = Invoke-Mt5UnattendedWindow $root $plan $read $pause $run
        $report = (Read-Mt5TickFile $result.ReportPath -Json).data
        $expected = switch ($Scenario) { 'duplicate' { 'window_duplicate_attempt_nonce' } 'clock-step' { 'window_host_clock_discontinuity' }
            'disconnect' { 'window_terminal_ended' } 'tampered' { 'window_attempt_evidence_integrity_failed' }
            'conflict' { 'window_conflicting_clock_hypotheses' } 'support-expired' { 'window_calibration_support_expired' }
            default { 'window_deadline' } }
        if ($report.status -cne $expected) { throw "Expected $expected, got $($report.status)" }
        Check (-not $report.canonical_admission_permitted -and -not $report.operational_signal)
        Check (Test-Path -LiteralPath (Join-Path $prepared.Directory 'stop.txt'))
        if ($Scenario -in @('success', 'stale')) {
            Check ($report.attempts.Count -eq 2 -and $report.attempts[0].nonce -cne $report.attempts[1].nonce)
            Check ((Read-Mt5TickFile (Join-Path $prepared.Directory 'attempt-01-observed.json') -Raw).sha256 -ceq
                $report.attempts[0].observation_sha256)
            Check ($report.terminal_end.text -match '^window_deadline')
        }
        if ($Scenario -ceq 'stale') { Check ($report.attempts[0].status -ceq 'cached_tick_only') }
        if ($Scenario -ceq 'disconnect') { Check ($report.terminal_end.text -match '^window_disconnected') }
        $fake.wall = $beforeLondon
        Reject { Invoke-Mt5UnattendedWindow $root $plan $read $pause $run } 'diagnostic_path_already_exists'
    } finally {
        $resolved = (Resolve-Path -LiteralPath $temp).Path
        if ($resolved -cne $temp -or [IO.Path]::GetFileName($resolved) -notmatch '^moneyway-unattended-test-[0-9a-f]{32}$') { throw 'unexpected_fixture_path' }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}

foreach ($case in @('success','stale','clock-step','disconnect','duplicate','expired','overlap','tampered','conflict','support-expired')) {
    Fixture $case
    Write-Output "PASS: $case"
}
