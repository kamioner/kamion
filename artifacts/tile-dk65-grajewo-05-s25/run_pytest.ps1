$ErrorActionPreference = 'Stop'
$wt = 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-05-s25'
Set-Location -LiteralPath $wt
$logDir = "artifacts\tile-dk65-grajewo-05-s25"
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'

$phoneLock = 'C:\Users\matma\Documents\Claude\kamion\artifacts\locks\PHONE_RUN'
while (Test-Path -LiteralPath $phoneLock) {
    Write-Host "[lock] PHONE_RUN exists, waiting 60s..."
    Start-Sleep -Seconds 60
}

$slotScript = 'scripts\unity-slot.ps1'
$owner = 'tile-dk65-grajewo-05-s25'
$acquired = $false
try {
    Write-Host "=== Acquiring heavy slot ($owner) ==="
    & pwsh -NoProfile -File $slotScript -Acquire -Pool heavy -Owner $owner
    if ($LASTEXITCODE -ne 0) { throw "Failed to acquire heavy slot (exit $LASTEXITCODE)" }
    $acquired = $true
    Write-Host "SLOT ACQUIRED $(Get-Date -Format s)"

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    & cmd /c "$wgpy" -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py 2>&1 | Tee-Object -FilePath "$logDir\pytest_budget.log"
    $rc = $LASTEXITCODE
    $sw.Stop()
    Write-Host "pytest exit=$rc elapsed=$([math]::Round($sw.Elapsed.TotalSeconds,1))s"
    "pytest exit=$rc elapsed=$([math]::Round($sw.Elapsed.TotalSeconds,1))s" | Out-File "$logDir\pytest_budget.rc.txt"
} finally {
    if ($acquired) {
        & pwsh -NoProfile -File $slotScript -Release -Pool heavy -Owner $owner
        Write-Host "SLOT RELEASED $(Get-Date -Format s)"
    }
}
