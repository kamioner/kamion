[CmdletBinding(SupportsShouldProcess)]
param()

. "$PSScriptRoot/common.ps1"
. "$PSScriptRoot/reimport-files.ps1"

# Prosty podział przy równej wadze importów. Wagi kolejki fali 16 mierzą GIS.
$lanes = [ordered]@{ A = @(); B = @(); C = @(); D = @(); E = @() }
for ($i = 0; $i -lt $fullQueue.Count; $i++) {
    $key = @($lanes.Keys)[$i % $lanes.Count]
    $lanes[$key] += $fullQueue[$i].tile
}
foreach ($key in $lanes.Keys) {
    Write-Host ("{0} ({1}): {2}" -f $key, $lanes[$key].Count, ($lanes[$key] -join ', '))
}
Write-Host 'Plan: PR.export / kontrola 54 kafli -> pięć osobnych projektów, slot heavy na każdy import Win64 Low+High -> złożenie scen w projekcie fali.'
if (-not $PSCmdlet.ShouldProcess("$($fullQueue.Count) kafle", 'Przygotuj bibliotekę i uruchom reimport')) { return }

Initialize-WaveRuntime
$lock = Enter-WaveLock 'reimport'
try {
    if (-not (Test-Path -LiteralPath "$stateDir/final.checked")) { throw 'Najpierw zakończ final.ps1.' }
    if (git status --porcelain) { throw 'Do reimportu potrzebny jest czysty snapshot Git po finale.' }
    Assert-UnityClosed "$waveRoot/game"
    $revision = git rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Nie można odczytać rewizji.' }
    $run = "$stateDir/reimport/$revision"
    $stage = "$run/library"
    $planFile = "$run/plan.json"
    New-Item -ItemType Directory -Force "$run/done", "$run/published" | Out-Null

    if (-not (Test-Path -LiteralPath "$run/library.ready")) {
        $log = "$evidenceDir/logs/reimport-library.log"
        Invoke-WithHeavySlot "$waveName-library" $log {
            Invoke-WaveStep 'pełna biblioteka propsów' $python @('-u', "$waveDir/props-library.py", '--stage', $stage) $log
        }
        Set-Content -LiteralPath "$run/library.ready" -Value $revision
    }

    $generated = "$waveRoot/game/Assets/_Generated"
    foreach ($prefab in 'Truck/Tractor4x2_TRAKT.prefab', 'Trailer/Trailer_Curtainsider_Art.prefab') {
        if (-not (Test-Path -LiteralPath "$generated/$prefab") -or -not (Test-Path -LiteralPath "$generated/$prefab.meta")) {
            throw "Brak $generated/$prefab.meta. Przygotuj wspólne prefaby przed rozdzieleniem scen."
        }
    }
    # Te checkouty mają krótkie ścieżki, odrębne Library, pliki projektu i prywatne nakładki derived.
    $worktreeDir = Split-Path -Parent $waveRoot
    $jobs = foreach ($key in $lanes.Keys) {
        $worker = Join-Path $worktreeDir "w17-$($revision.Substring(0, 8))-$key"
        if (-not (Test-Path -LiteralPath $worker)) {
            git -C $waveRoot worktree add --detach $worker $revision | Out-Host
            if ($LASTEXITCODE) { throw "Nie udało się utworzyć $worker." }
        }
        $actual = git -C $worker rev-parse --show-toplevel HEAD
        if ($LASTEXITCODE -or $actual.Count -ne 2 -or
            [IO.Path]::GetFullPath($actual[0]) -ne $worker -or $actual[1] -ne $revision) {
            throw "Nieprawidłowa rewizja lub checkout importera: $worker"
        }
        Assert-UnityClosed "$worker/game"
        if (-not (Test-Path -LiteralPath "$run/$key.seeded")) {
            foreach ($rel in 'Data/raw/cc0', 'art-source/world/cc0/_raw', 'art-source/world/megascans',
                'art-source/truck/interior/export', 'Data/photos') {
                if (Test-Path -LiteralPath "$waveRoot/$rel") { Copy-WaveTree "$waveRoot/$rel" "$worker/$rel" | Out-Host }
            }
            if (Test-Path -LiteralPath $generated) {
                Copy-WaveTree $generated "$worker/game/Assets/_Generated" @('/XD', "$generated/World") | Out-Host
                if (Test-Path -LiteralPath "$generated.meta") {
                    Copy-Item -LiteralPath "$generated.meta" -Destination "$worker/game/Assets"
                }
                if (Test-Path -LiteralPath "$generated/World.meta") {
                    Copy-Item -LiteralPath "$generated/World.meta" -Destination "$worker/game/Assets/_Generated"
                }
            }
            Copy-WaveTree "$stage/shared" "$worker/art-source/world" | Out-Host
            foreach ($tile in $lanes[$key]) {
                $overlay = "$worker/Data/raw/derived/$tile"
                $original = "$waveRoot/Data/raw/derived/$tile"
                New-Item -ItemType Directory -Force $overlay | Out-Null
                foreach ($kind in 'world', 'signs') {
                    if ((Test-Path -LiteralPath "$original/$kind") -and -not (Test-Path -LiteralPath "$overlay/$kind")) {
                        New-Item -ItemType Junction -Path "$overlay/$kind" -Target (Get-Item "$original/$kind").FullName | Out-Null
                    }
                }
                if ($tile -cne 'bialystok-industrial-c') {
                    if (Test-Path -LiteralPath "$stage/regions/$tile/props") {
                        Copy-WaveTree "$stage/regions/$tile/props" "$overlay/props" | Out-Host
                    }
                    if (Test-Path -LiteralPath "$original/textures") {
                        Copy-WaveTree "$original/textures" "$overlay/textures" @('/XF', 'vehicle_lod_details_*.png') | Out-Host
                    }
                }
                if (Test-Path -LiteralPath "$generated/World/$tile") {
                    Copy-WaveTree "$generated/World/$tile" "$worker/game/Assets/_Generated/World/$tile" | Out-Host
                    if (Test-Path -LiteralPath "$generated/World/$tile.meta") {
                        Copy-Item -LiteralPath "$generated/World/$tile.meta" -Destination "$worker/game/Assets/_Generated/World"
                    }
                }
            }
            Set-Content -LiteralPath "$run/$key.seeded" -Value $revision
        }
        [pscustomobject]@{ Key = $key; Worker = $worker; Tiles = $lanes[$key] }
    }
    $jobs | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $planFile
    $runner = "$waveDir/reimport-worker.ps1"
    # ForEach-Object -Parallel czeka na wszystkie procesy pwsh. Każdy proces uruchamia Unity na pierwszym planie.
    $results = @($jobs | ForEach-Object -ThrottleLimit 5 -Parallel {
        & pwsh -NoProfile -File $using:runner -Plan $using:planFile -Lane $_.Key | Out-Host
        [pscustomobject]@{ Key = $_.Key; Code = $LASTEXITCODE }
    })
    if ($results.Count -ne 5 -or ($results | Where-Object Code -NE 0)) {
        throw "Import przerwany (kolejki: $($results | ConvertTo-Json -Compress)). Po naprawie ponów to polecenie."
    }

    Assert-UnityClosed "$waveRoot/game"
    foreach ($job in $jobs) {
        foreach ($tile in $job.Tiles) {
            if (-not (Test-Path -LiteralPath "$run/done/$tile")) { throw "Brak potwierdzenia importu $tile." }
            $source = "$($job.Worker)/game/Assets/_Generated/World/$tile"
            $target = "$generated/World/$tile"
            Assert-TileScenes $tile $source
            if (-not (Test-Path -LiteralPath "$run/published/$tile")) {
                Copy-WaveTree $source $target @('/IS', '/IT') | Out-Host
                Copy-Item -LiteralPath "$source.meta" -Destination "$target.meta" -Force
                Set-Content -LiteralPath "$run/published/$tile" -Value $revision
            }
            Assert-TileScenes $tile $target
        }
    }
    if (-not (Test-Path -LiteralPath "$generated/World.meta")) {
        Copy-Item -LiteralPath "$($jobs[0].Worker)/game/Assets/_Generated/World.meta" -Destination "$generated/World.meta"
    }
    if (-not (Test-Path -LiteralPath "$generated.meta")) {
        Copy-Item -LiteralPath "$($jobs[0].Worker)/game/Assets/_Generated.meta" -Destination "$generated.meta"
    }
    Set-Content -LiteralPath "$run/reimport.complete" -Value $revision
    Write-Host "Reimport 54/54. Projekt builda: $waveRoot. Logi: $evidenceDir/logs. Biblioteka wspólna: $stage/shared."
}
finally { $lock.Dispose() }
