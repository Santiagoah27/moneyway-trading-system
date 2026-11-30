param(
    [ValidateRange(4, 7200)][int]$DurationSeconds = 4,
    [ValidateRange(100, 60000)][int]$IntervalMs = 60000
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$worker = (Resolve-Path -LiteralPath (Join-Path $repo 'src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll')).Path
$fixture = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'test_scheduled_observation_worker.py')).Path
$pythonw = (Resolve-Path -LiteralPath (Join-Path (Split-Path (Get-Command python.exe).Source) 'pythonw.exe')).Path
$dotnet = (Get-Command dotnet.exe).Source
$id = [guid]::NewGuid().ToString('N')
$taskName = "MoneyWay-Synthetic-ObservationLifecycle-$id"
$evidence = Join-Path ([IO.Path]::GetTempPath()) "moneyway-observation-scheduler-$id"
$null = New-Item -ItemType Directory -Path $evidence
Write-Host "Synthetic task $taskName"
Write-Host "Evidence directory $evidence"

$arguments = '-B "{0}" --scheduler-case "{1}" "{2}" "{3}" {4} {5}' -f
    $fixture, $evidence, $dotnet, $worker, $DurationSeconds, $IntervalMs
$action = New-ScheduledTaskAction -Execute $pythonw -Argument $arguments -WorkingDirectory $evidence
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$principal = New-ScheduledTaskPrincipal -UserId $identity -LogonType Interactive -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (
    [TimeSpan]::FromMinutes(150)) -WakeToRun
$registered = $false
try {
    $description = 'Temporary on-demand fixture. Synthetic source only.'
    Register-ScheduledTask -TaskName $taskName -Action $action -Principal $principal -Settings $settings -Description $description | Out-Null
    $registered = $true
    Export-ScheduledTask -TaskName $taskName | Set-Content -LiteralPath (Join-Path $evidence 'synthetic-task.xml')
    $requested = Get-Date
    Start-ScheduledTask -TaskName $taskName
    $waitUntil = $requested.AddSeconds($DurationSeconds + 45)
    do {
        Start-Sleep -Milliseconds 250
        $current = Get-ScheduledTask -TaskName $taskName
        $info = Get-ScheduledTaskInfo -TaskName $taskName
        # Task Scheduler reports LastRunTime to whole seconds.
        $finished = $current.State -eq 'Ready' -and $info.LastRunTime -ge $requested.AddSeconds(-1)
    } until ($finished -or (Get-Date) -ge $waitUntil)

    [ordered]@{
        Task = $taskName
        Root = $evidence
        State = $current.State.ToString()
        Exit = $info.LastTaskResult
        LastRun = $info.LastRunTime.ToString('o')
        Logon = $current.Principal.LogonType.ToString()
        RunLevel = $current.Principal.RunLevel.ToString()
        StopIfGoingOnBatteries = $current.Settings.StopIfGoingOnBatteries
        DisallowStartIfOnBatteries = $current.Settings.DisallowStartIfOnBatteries
    } | ConvertTo-Json | Tee-Object -FilePath (Join-Path $evidence 'scheduler-result.json')

    if (!$finished -or $info.LastTaskResult -ne 0) {
        throw "Synthetic task failed or was interrupted. Review evidence in $evidence."
    }
    $result = Get-Content -LiteralPath (Join-Path $evidence 'result.ndjson')
    if (($result[-1] | ConvertFrom-Json).event -ne 'fixture_completed') {
        throw "Missing synthetic fixture completion in $evidence."
    }
    $result
    Get-Content -LiteralPath (Join-Path $evidence 'lifecycle.ndjson')
}
finally {
    if ($registered) {
        if ((Get-ScheduledTask -TaskName $taskName).State -eq 'Running') {
            Stop-ScheduledTask -TaskName $taskName
        }
        Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
    }
}
