$ErrorActionPreference = 'Stop'
# Odtwórz bramkę z rewizji objętej przeglądem, także po wdrożeniu poprawki.
$reviewed = git -C $PSScriptRoot show '1c4ef3449:artifacts/regen-wave-18-s25/reimport-worktrees.ps1'
if ($LASTEXITCODE) { throw 'Brak skryptu z rewizji objętej przeglądem.' }
. ([scriptblock]::Create($reviewed -join "`n"))

function Test-Guard([long]$Free, [long]$Worker, [int]$Lanes, [long]$Prepared, [string]$Phase) {
    try {
        Assert-ReimportSpace $Free $Worker $Lanes $Phase $Prepared
        Write-Output "$Phase = PASS"
        return
    }
    catch {
        Write-Output "$Phase = BLOCK: $($_.Exception.Message)"
    }
}

$tiles = @('tile-a','tile-b')
$sizes = @{ 'tile-a' = 1GB; 'tile-b' = 1GB }
$plan = New-ReimportPlan $tiles $sizes 70GB 2
"Plan: $($plan.WorkerBytes / 1GB) GiB per worker, $($plan.RequiredBytes / 1GB) GiB required"
Test-Guard 70GB $plan.WorkerBytes 2 0 'fresh'
"Interrupted: two surviving workers occupy 10 GiB each; free space is 50 GiB"
Test-Guard 50GB $plan.WorkerBytes 2 0 'restart as coded (line 25)'
Test-Guard 50GB $plan.WorkerBytes 2 20GB 'same budget after accounting for matching workers'

"Publication: 41 GiB free, new tile output needs another 2 GiB; fixture uses arithmetic only"
Test-Guard 41GB 0 0 0 'publication as coded (line 170)'
"Expected free space after copy: 39 GiB; subsequent guard would reject"
Test-Guard 39GB 0 0 0 'next publication'
