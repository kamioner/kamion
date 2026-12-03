# Run from the repository root on the leader's checkout with imported High scenes.
param(
    [Parameter(Mandatory)] [string]$OutputDir,
    [ValidateSet('All', 'Sky', 'Ground', 'Ssao')] [string]$Mode = 'All',
    [string]$SkyScene = 'World_knyszyn-w_High',
    [string]$SkyCamera = 'dk65-fields-nw',
    [string]$GroundScene = 'WorldC_High',
    [string]$GroundCamera = 'dk8-dk19-exit',
    [switch]$Plan
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($OutputDir)
$owner = 'codex-b092-s25'
$phoneLock = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'

# WORKING_VALUE: EV100 15 in all cases. Bias = preset EV (including compensation) minus 15.
$bias = @{clear = '-1.14'; overcast = '-3.48'; lowsun = '-1.86'}
$sunAz = @{clear = 200; overcast = 200; lowsun = 60}
$runs = @(
    if ($Mode -in 'All', 'Sky') {
        foreach ($lighting in 'clear', 'overcast', 'lowsun') {
            foreach ($offset in 0, 90, 180) {
                @{Name="sky-$lighting-$offset"; Scene=$SkyScene; Camera=$SkyCamera; Lighting=$lighting
                  Tier='High'; Pc=$true; View="$(($sunAz[$lighting] + $offset) % 360),5"; Wb=''; Rq=''}
            }
        }
        @{Name='sky-lowsun-180-wb0'; Scene=$SkyScene; Camera=$SkyCamera; Lighting='lowsun'
          Tier='High'; Pc=$true; View='240,5'; Wb='0'; Rq=''}
    }
    if ($Mode -in 'All', 'Ground') {
        foreach ($lighting in 'clear', 'overcast', 'lowsun') {
            foreach ($pair in @(
                @{Name='off'; Rq='rq_worldgi=0,rq_worldsun=0'},
                @{Name='ambient'; Rq='rq_worldgi=1,rq_worldsun=0'},
                @{Name='baked'; Rq='rq_worldgi=1,rq_worldsun=1'}
            )) {
                @{Name="ground-$lighting-$($pair.Name)"; Scene=$GroundScene; Camera=$GroundCamera; Lighting=$lighting
                  Tier='High'; Pc=$true; View=''; Wb=''; Rq="$($pair.Rq),rq_wet=0"}
            }
        }
        @{Name='ground-overcast-wet'; Scene=$GroundScene; Camera=$GroundCamera; Lighting='overcast'
          Tier='High'; Pc=$true; View=''; Wb=''; Rq='rq_worldgi=1,rq_worldsun=0,rq_wet=1'}
    }
    if ($Mode -in 'All', 'Ssao') {
        foreach ($enabled in 0, 1) {
            @{Name="ssao-overcast-$enabled"; Scene=$GroundScene; Camera=$GroundCamera; Lighting='overcast'
              Tier='Ultra'; Pc=$false; View=''; Wb=''; Rq="rq_ssao=$enabled"}
        }
    }
)

if ($Plan) {
    $runs | ForEach-Object { [pscustomobject]$_ } | Format-Table Name, Scene, Camera, Lighting, Tier, Pc, View, Wb, Rq
    return
}

foreach ($run in $runs) {
    if (Test-Path -LiteralPath (Join-Path $root $run.Name)) { throw "Istnieje już katalog $($run.Name). Podaj nowy OutputDir." }
}
& "$PSScriptRoot/unity-slot.ps1" -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE -ne 0) { throw 'Nie zajęto slotu heavy' }
try {
    foreach ($run in $runs) {
        if (Test-Path -LiteralPath $phoneLock) { throw 'PHONE_RUN aktywny' }
        $rq = "rq_ev=$($bias[$run.Lighting])"
        if ($run.Rq) { $rq += ",$($run.Rq)" }
        # Separate process preserves exit codes and resets static overrides between captures.
        $qa = @('-Scene', $run.Scene, '-Cameras', $run.Camera, '-Tier', $run.Tier, '-Lighting', $run.Lighting,
            '-Rq', $rq, '-BuildTarget', 'Win64', '-Width', '1600', '-Height', '900', '-Neighbours', 'none',
            '-OutputDir', (Join-Path $root $run.Name), '-LightingAudit')
        if ($run.Pc) { $qa += '-Pc' }
        if ($run.View) { $qa += @('-SkyView', $run.View) }
        if ($run.Wb) { $qa += @('-WbAdapt', $run.Wb) }
        & pwsh -NoProfile -File "$PSScriptRoot/visual-qa.ps1" @qa
        if ($LASTEXITCODE -ne 0) { throw "visual-qa $($run.Name) exit $LASTEXITCODE" }
    }
}
finally {
    & "$PSScriptRoot/unity-slot.ps1" -Release -Pool heavy -Owner $owner
}
