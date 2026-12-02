param(
    [Parameter(Mandatory)][string]$EvidenceDirectory,
    [Parameter(Mandatory)][string]$FixtureDirectory,
    [Parameter(Mandatory)][string]$RuntimeDirectory,
    [ValidateRange(1, 60000)][int]$IntervalMs = 500,
    [switch]$BatteryResilient,
    [switch]$Physical
)

$ErrorActionPreference = 'Stop'
$evidence = (Resolve-Path -LiteralPath $EvidenceDirectory).Path
$fixture = (Resolve-Path -LiteralPath $FixtureDirectory).Path
$runtime = (Resolve-Path -LiteralPath $RuntimeDirectory).Path
$script = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'test_prospective_capture_supervisor.py')).Path
$python = (Get-Command python.exe).Source
$dotnet = (Get-Command dotnet.exe).Source
$launcher = Join-Path $evidence 'synthetic-launcher.cmd'
$profileArgs = if ($BatteryResilient) { '--battery-resilient' } else { '' }
if ($Physical) { $profileArgs += ' --physical' }
$command = '@"{0}" -B "{1}" windows-positive "{2}" "{3}" "{4}" "{5}" --interval-ms {6} {7} >"{2}\scheduler.stdout" 2>"{2}\scheduler.stderr"' -f $python,$script,$evidence,$fixture,$runtime,$dotnet,$IntervalMs,$profileArgs
if (Test-Path -LiteralPath $launcher) { throw 'Use a fresh qualification evidence directory' }
[IO.File]::WriteAllLines($launcher, @($command, '@exit /b %ERRORLEVEL%'))
$taskName = 'MoneyWay-Synthetic-FullCapture-' + [guid]::NewGuid().ToString('N')
$action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\cmd.exe" -Argument ('/d /c "{0}"' -f $launcher) -WorkingDirectory $evidence
$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
# This test is synthetic and on-demand. Allow the test to run even on battery.
$taskLimit = [TimeSpan]::FromMinutes($(if ($Physical) { 5 } else { 3 }))
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit $taskLimit
$registered = $false
try {
    Register-ScheduledTask -TaskName $taskName -Action $action -Principal $principal -Settings $settings -Description 'Isolated synthetic prospective capture qualification' | Out-Null
    $registered = $true
    Export-ScheduledTask -TaskName $taskName | Set-Content -LiteralPath (Join-Path $evidence 'synthetic-task.xml')
    $requested = Get-Date
    Start-ScheduledTask -TaskName $taskName
    $limit = $requested.AddSeconds($(if ($Physical) { 250 } else { 110 }))
    do {
        Start-Sleep -Milliseconds 350
        $current = Get-ScheduledTask -TaskName $taskName
        $info = Get-ScheduledTaskInfo -TaskName $taskName
    } until (($current.State -eq 'Ready' -and $info.LastRunTime -ge $requested.AddSeconds(-1)) -or (Get-Date) -ge $limit)
    [ordered]@{task=$taskName; exit=$info.LastTaskResult; state=$current.State.ToString();
        lastRun=$info.LastRunTime.ToString('o'); logon=$current.Principal.LogonType.ToString();
        runLevel=$current.Principal.RunLevel.ToString(); intervalMs=$IntervalMs;
        triggerCount=@($current.Triggers | Where-Object { $_ }).Count; restartCount=$current.Settings.RestartCount;
        batteryOverrideSyntheticOnly=(-not $BatteryResilient);
        DisallowStartIfOnBatteries=$current.Settings.DisallowStartIfOnBatteries;
        StopIfGoingOnBatteries=$current.Settings.StopIfGoingOnBatteries} |
        ConvertTo-Json | Tee-Object -FilePath (Join-Path $evidence 'synthetic-task-result.json')
    if ($info.LastTaskResult -ne 0 -or !(Test-Path -LiteralPath (Join-Path $evidence 'windows-positive-result.json'))) {
        Get-Content -LiteralPath (Join-Path $evidence 'scheduler.stderr') -ErrorAction SilentlyContinue
        throw 'Synthetic scheduled supervisor did not pass'
    }
    $launchFile = Get-ChildItem -LiteralPath $evidence -Recurse -File -Filter 'observer-launch.json'
    if (@($launchFile).Count -ne 1) { throw 'Expected exactly one synthetic Worker launch' }
    $launch = Get-Content -LiteralPath $launchFile.FullName -Raw | ConvertFrom-Json
    if (Get-Process -Id $launch.pid -ErrorAction SilentlyContinue) { throw 'Synthetic Worker is still present' }
    if (@($current.Triggers | Where-Object { $_ }).Count -ne 0 -or $current.Settings.RestartCount -ne 0) {
        throw 'Unexpected trigger or retry on the synthetic task'
    }
} finally {
    if ($registered) {
        if ((Get-ScheduledTask -TaskName $taskName).State -eq 'Running') { Stop-ScheduledTask -TaskName $taskName }
        Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
    }
}
