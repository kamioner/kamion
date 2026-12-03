[CmdletBinding()]
param(
    [ValidateSet('High', 'Low')][string[]]$Tier = @('High', 'Low'),
    [string]$OutputDir = 'artifacts/codex-b067-lights-s25/unity',
    [switch]$Plan
)
$ErrorActionPreference = 'Stop'
$states = @(Import-Csv (Join-Path $PSScriptRoot 'b067-states.csv'))
$baseline = $states | Where-Object case -eq 'p0-r0-f0-a0'
$combined = $states | Where-Object case -eq 'p1-r1-f1-a1'
$lampCameras = 'lamp-truck,lamp-trailer,plate-truck-bobtail,plate-trailer'
$wideCameras = "$lampCameras,truck-rear34,trailer-34,trailer-side"
$runs = @(
    foreach ($quality in $Tier) {
        foreach ($state in $states) {
            $cameras = if ($state.case -in @($baseline.case, $combined.case)) { $wideCameras } else { $lampCameras }
            [pscustomobject]@{ Tier = $quality; Weather = 'dusk'; State = $state; Cameras = $cameras }
        }
        if ($quality -eq 'High') {
            foreach ($weather in 'clear', 'overcast') {
                foreach ($state in $baseline, $combined) {
                    [pscustomobject]@{ Tier = $quality; Weather = $weather; State = $state; Cameras = $wideCameras }
                }
            }
        }
    }
)
if ($Plan) {
    $runs | Select-Object Tier, Weather, @{ n = 'Case'; e = { $_.State.case } }, @{ n = 'Flags'; e = { $_.State.flags } }
    return
}

$owner = 'codex-b067-lights-s25'
$phoneLock = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
$output = [IO.Path]::GetFullPath($OutputDir, (Get-Location).Path)
$protected = @('game/ProjectSettings/QualitySettings.asset', 'game/ProjectSettings/ProjectSettings.asset',
    'game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat')
git diff --quiet HEAD -- @protected
if ($LASTEXITCODE) { throw 'Zapisz w Git własne zmiany w ustawieniach przed uruchomieniem QA.' }
$previousArtifacts = $env:KAMION_ARTIFACTS_DIR
$previousLamps = $env:KAMION_QA_LAMPS
$env:KAMION_ARTIFACTS_DIR = $output
$env:KAMION_QA_LAMPS = ''
function Wait-PhoneRun {
    while (Test-Path $phoneLock) { Start-Sleep 60 }
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) {
    $env:KAMION_ARTIFACTS_DIR = $previousArtifacts
    $env:KAMION_QA_LAMPS = $previousLamps
    throw 'Nie udało się zająć slotu heavy.'
}
try {
    . ./scripts/env.ps1
    foreach ($asset in 'Truck', 'Trailer') {
        Wait-PhoneRun
        $log = Join-Path $LogsDir "$asset-import.log"
        $method = "Game.Editor.Setup.${asset}AssetBuilder.BuildBatch"
        $code = Invoke-UnityBatch -BuildTarget Win64 -LogFile $log -Arguments @('-executeMethod', $method)
        if ($code -or -not (Select-String -Path $log -SimpleMatch "$($asset.ToUpperInvariant())_RESULT: OK" -Quiet)) {
            Show-UnityLogErrors $log
            throw "Import $asset, exit $code"
        }
    }
    $lightingPath = 'game/Assets/_Project/Rendering/Settings/Lighting/LP_Dusk.asset'
    $duskEv = [double]((Select-String -Path $lightingPath -Pattern '^  ev100: ([0-9.]+)$').Matches[0].Groups[1].Value)
    $duskExposure = 1 / (1.2 * [Math]::Pow(2, $duskEv))
    $exposureByWeather = @{}
    foreach ($run in $runs) {
        Wait-PhoneRun
        $dest = Join-Path $output "$($run.Tier)/$($run.Weather)/$($run.State.case)"
        pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier $run.Tier -Lighting $run.Weather -Width 1920 -Height 1080 -TruckLamps $run.State.flags -Cameras $run.Cameras -OutputDir $dest
        if ($LASTEXITCODE) { throw "Visual QA $dest" }
        foreach ($camera in $run.Cameras.Split(',')) {
            if (-not (Test-Path (Join-Path $dest "$camera.png"))) { throw "Brak klatki $dest/$camera.png" }
            $lines = @(Select-String -Path (Join-Path $dest 'stats.txt') -Pattern "^\[B-067\] camera=$camera exposure=([^ ]+) active=([0-9,]*)$")
            if ($lines.Count -ne 1) { throw "Brak jednoznacznego odczytu lamp dla $dest/$camera" }
            $fields = $lines[0].Matches[0].Groups
            $exposure = [double]$fields[1].Value
            if ($fields[2].Value -ne [string]$run.State.active) { throw "Stan lamp w $dest/$camera to $($fields[2].Value), oczekiwano $($run.State.active)." }
            if ($run.Weather -eq 'dusk' -and [Math]::Abs($exposure - $duskExposure) -gt 1e-6) {
                throw "Ekspozycja dusk w $dest/$camera to $exposure, oczekiwano $duskExposure."
            }
            if ($exposureByWeather.ContainsKey($run.Weather) -and $exposureByWeather[$run.Weather] -ne $exposure) {
                throw "Ekspozycja różni się między klatkami $($run.Weather)."
            }
            $exposureByWeather[$run.Weather] = $exposure
        }
    }
    Wait-PhoneRun
    pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter 'LampRegulationTests|TruckLampEncodingTests|TruckLampLensTests|TruckRegulationLampTests|NightTruck0297Tests|NightPolish0299Tests'
    if ($LASTEXITCODE) { throw 'EditMode lamp' }
}
finally {
    try { git restore -- @protected }
    finally {
        pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
        $env:KAMION_ARTIFACTS_DIR = $previousArtifacts
        $env:KAMION_QA_LAMPS = $previousLamps
    }
}
