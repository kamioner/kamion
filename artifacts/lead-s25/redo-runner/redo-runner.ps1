[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('Plan', 'Prepare', 'Lane', 'Progress', 'Publish')]
    [string]$Action = 'Plan',
    [ValidateRange(1, 16)][int]$Lanes = 3,
    [ValidateRange(0, 16)][int]$Lane = 0,
    [ValidatePattern('^[a-z0-9][a-z0-9-]{0,40}$')][string]$RunId = 'w21-redo',
    [string]$Base = 'HEAD',
    [string]$Queue,
    [string[]]$Tiles,
    [ValidateRange(1, 1000)][int]$ReserveCGiB = 40,
    [ValidateRange(1, 1000)][int]$ReserveEGiB = 40,
    [ValidateRange(1, 1000)][int]$GrowthPerLaneGiB = 12
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$sourceRoot = (Resolve-Path "$PSScriptRoot/../../..").Path
$gitCommon = git -C $sourceRoot rev-parse --path-format=absolute --git-common-dir
if ($LASTEXITCODE) { throw 'Umieść pakiet w artifacts/lead-s25/redo-runner wewnątrz checkoutu.' }
$mainRoot = Split-Path $gitCommon
$run = "$mainRoot/artifacts/codex-redo-runner-s25/runs/$RunId"
$manifest = "$run/plan.json"
$python = "$mainRoot/scripts/cli-jobs/wgpy.cmd"
if (!$Queue) { $Queue = "$mainRoot/artifacts/codex-gen-integration-s25/redo.csv" }
. "$PSScriptRoot/plan.ps1"
. "$PSScriptRoot/runtime.ps1"

if ($Action -in 'Plan', 'Prepare') {
    $revision = git -C $sourceRoot rev-parse --verify "$Base^{commit}"
    if ($LASTEXITCODE) { throw "Nieprawidłowa rewizja bazowa: $Base" }
    $plan = New-RedoPlan $revision
    $plan.rows | Select-Object order, tile, lane, estimate_seconds, start_seconds, end_seconds,
        @{Name='wait_for';Expression={$_.wait_for -join ','}},
        @{Name='context';Expression={$_.context -join ','}}
    if ($Action -eq 'Plan') { return }
    if (!$PSCmdlet.ShouldProcess($run, "Utwórz plan i $($plan.lanes) prywatne worktree na E:")) { return }
    Initialize-RedoRun $plan
    return
}

if (!(Test-Path -LiteralPath $manifest)) { throw "Brak $manifest. Najpierw -Action Prepare." }
$plan = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
if ($plan.version -ne 1 -or $plan.run_id -cne $RunId) { throw "Niezgodny plan: $manifest" }
switch ($Action) {
    'Progress' { Get-RedoProgress $plan }
    'Lane' {
        if ($Lane -lt 1 -or $Lane -gt $plan.lanes) { throw "Podaj -Lane od 1 do $($plan.lanes)." }
        if ($PSCmdlet.ShouldProcess((Get-LaneRoot $Lane), 'Przebuduj kafle i wykonaj import oraz visual QA')) {
            Invoke-RedoLane $plan $Lane
        }
    }
    'Publish' {
        if ($PSCmdlet.ShouldProcess("$mainRoot/Data/raw/derived", 'Skopiuj zweryfikowane wyniki redo')) {
            Publish-RedoRun $plan
        }
    }
}
