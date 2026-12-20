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

    Write-Host '=== build_world.py --region dk65-grajewo-05 --context --refresh-restrictions ==='
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    & cmd /c "$wgpy" tools/worldgen/roads/build_world.py --region dk65-grajewo-05 --context --refresh-restrictions 2>&1 | Tee-Object -FilePath "$logDir\build_world.log"
    $bwRc = $LASTEXITCODE
    $sw.Stop()
    Write-Host "build_world exit=$bwRc elapsed=$([math]::Round($sw.Elapsed.TotalSeconds,1))s"
    "build_world exit=$bwRc elapsed=$([math]::Round($sw.Elapsed.TotalSeconds,1))s" | Out-File "$logDir\build_world.rc.txt"
    if ($bwRc -ne 0) { throw "build_world failed with exit $bwRc" }

    Write-Host '=== export-route.py --region dk65-grajewo-05 ==='
    & cmd /c "$wgpy" scripts/export-route.py --region dk65-grajewo-05 2>&1 | Tee-Object -FilePath "$logDir\export_route.log"
    $erRc = $LASTEXITCODE
    Write-Host "export-route exit=$erRc"
    if ($erRc -ne 0) { throw "export-route failed with exit $erRc" }

    Write-Host '=== build_world.py --region dk65-grajewo-05 --check-route ==='
    & cmd /c "$wgpy" tools/worldgen/roads/build_world.py --region dk65-grajewo-05 --check-route 2>&1 | Tee-Object -FilePath "$logDir\check_route_post.log"
    $crRc = $LASTEXITCODE
    Write-Host "check-route post exit=$crRc"
    if ($crRc -ne 0) { throw "check-route failed with exit $crRc" }

    Write-Host '=== DONE ==='
} finally {
    if ($acquired) {
        Write-Host "=== Releasing heavy slot ($owner) ==="
        & pwsh -NoProfile -File $slotScript -Release -Pool heavy -Owner $owner
        Write-Host "SLOT RELEASED $(Get-Date -Format s)"
    }
}
