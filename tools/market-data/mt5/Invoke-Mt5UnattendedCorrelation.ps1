[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$PlanPath,
    [Parameter(Mandatory = $true)][ValidatePattern('^[0-9a-f]{64}$')][string]$PlanSha256,
    [switch]$PrepareOnly,
    [switch]$AllowExternalClockQueries
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Mt5UnattendedCorrelation.ps1')

$root = Join-Path $env:APPDATA 'MetaQuotes\Terminal\Common\Files\MoneyWayCorrelatedTick'
$plan = Read-Mt5UnattendedPlan $PlanPath $PlanSha256
if ($PrepareOnly) {
    Initialize-Mt5UnattendedWindow $root $plan
} else {
    if (-not $AllowExternalClockQueries) { throw 'explicit_clock_query_authorization_required' }
    Invoke-Mt5UnattendedWindow $root $plan
}
