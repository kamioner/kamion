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
Write-Host 'Plan: PR.export / kontrola 54 kafli -> pięć osobnych projektów -> import Win64 Low+High z hashem wejścia -> publikacja pełnego zestawu ścieżek i bajtów.'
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
    $planFile = "$run/plan.json"
    New-Item -ItemType Directory -Force "$run/done" | Out-Null
    if (Test-Path -LiteralPath "$run/reimport.complete") {
        Remove-Item -LiteralPath "$run/reimport.complete"
    }

    $libraryPaths = @('art-source/world/props', 'art-source/world/signs', 'art-source/world/textures',
        'art-source/world/vegetation', 'art-source/world/landmarks', 'art-source/world/megascans/_generated')
    foreach ($tile in $fullQueue.tile) {
        $rel = "Data/raw/derived/$tile"
        $libraryPaths += @("$rel/props", "$rel/signs")
        $libraryPaths += @(Get-ChildItem -LiteralPath "$waveRoot/$rel/world" -Filter 'instances_*.json' -File |
            ForEach-Object { "$rel/world/$($_.Name)" })
    }
    $libraryInput = Get-WaveFingerprint $waveRoot $libraryPaths
    $libraryStamp = Read-WaveStamp "$run/library.ready"
    $stage = $libraryStamp.stage
    if ($libraryStamp.input -cne $libraryInput -or -not $stage -or
        $libraryStamp.output -cne (Get-WaveFingerprint $stage @('shared', 'regions', 'plant-bases.json'))) {
        # A fresh stage also handles removed prototypes or sign textures.
        $stage = "$run/library-$([guid]::NewGuid().ToString('N'))"
        $log = "$evidenceDir/logs/reimport-library.log"
        Invoke-WithHeavySlot "$waveName-library" $log {
            Invoke-WaveStep 'pełna biblioteka propsów' $python @('-u', "$waveDir/props-library.py", '--stage', $stage) $log
        }
        if ($libraryInput -cne (Get-WaveFingerprint $waveRoot $libraryPaths)) {
            throw 'Wejście biblioteki zmieniło się podczas przygotowania. Ponów reimport.'
        }
        $libraryStamp = @{
            input = $libraryInput; stage = $stage
            output = Get-WaveFingerprint $stage @('shared', 'regions', 'plant-bases.json')
        }
        Write-WaveStamp "$run/library.ready" $libraryStamp
    }

    $generated = "$waveRoot/game/Assets/_Generated"
    foreach ($prefab in 'Truck/Tractor4x2_TRAKT.prefab', 'Trailer/Trailer_Curtainsider_Art.prefab') {
        if (-not (Test-Path -LiteralPath "$generated/$prefab") -or -not (Test-Path -LiteralPath "$generated/$prefab.meta")) {
            throw "Brak $generated/$prefab.meta. Przygotuj wspólne prefaby przed rozdzieleniem scen."
        }
    }
    # Te checkouty mają krótkie ścieżki, odrębne Library, pliki projektu i prywatne nakładki derived.
    $worktreeDir = Split-Path -Parent $waveRoot
    $sharedSeedPaths = @('Data/raw/cc0', 'art-source/world/cc0/_raw', 'art-source/world/megascans',
        'art-source/truck/interior/export', 'Data/photos', 'game/Assets/_Generated.meta')
    $sharedSeedPaths += @(Get-ChildItem -LiteralPath $generated -Force | Where-Object Name -NotIn 'World','World.meta' |
        ForEach-Object { "game/Assets/_Generated/$($_.Name)" })
    $sharedSeed = Get-WaveFingerprint $waveRoot $sharedSeedPaths
    $jobs = foreach ($key in $lanes.Keys) {
        $texturePaths = @($lanes[$key] | Where-Object { $_ -cne 'bialystok-industrial-c' } |
            ForEach-Object { "Data/raw/derived/$_/textures" })
        $textures = Get-WaveFingerprint $waveRoot $texturePaths @('vehicle_lod_details_*.png')
        $seed = "$sharedSeed/$($libraryStamp.output)/$textures"
        $seedId = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($seed)))
        $worker = Join-Path $worktreeDir "w18-$($revision.Substring(0, 8))-$key-$($seedId.Substring(0, 12))"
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
        $seedMarker = "$run/$key-$seedId.seeded"
        $seedStamp = Read-WaveStamp $seedMarker
        if ($seedStamp.input -cne $seed -or $seedStamp.library -cne (Get-WorkerLibraryFingerprint $worker)) {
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
            Copy-WaveTree "$stage/shared" "$worker/art-source/world" @('/IS', '/IT', '/IM') | Out-Host
            foreach ($tile in $lanes[$key]) {
                $overlay = "$worker/Data/raw/derived/$tile"
                $original = "$waveRoot/Data/raw/derived/$tile"
                New-Item -ItemType Directory -Force $overlay | Out-Null
                if ($tile -cne 'bialystok-industrial-c') {
                    if (Test-Path -LiteralPath "$stage/regions/$tile/props") {
                        Copy-WaveTree "$stage/regions/$tile/props" "$overlay/props" @('/IS', '/IT', '/IM') | Out-Host
                    }
                    if (Test-Path -LiteralPath "$original/textures") {
                        Copy-WaveTree "$original/textures" "$overlay/textures" @('/IS', '/IT', '/IM', '/XF', 'vehicle_lod_details_*.png') | Out-Host
                    }
                }
                if (Test-Path -LiteralPath "$generated/World/$tile") {
                    Copy-WaveTree "$generated/World/$tile" "$worker/game/Assets/_Generated/World/$tile" | Out-Host
                    if (Test-Path -LiteralPath "$generated/World/$tile.meta") {
                        Copy-Item -LiteralPath "$generated/World/$tile.meta" -Destination "$worker/game/Assets/_Generated/World"
                    }
                }
            }
            if ($textures -cne (Get-WaveFingerprint $worker $texturePaths @('vehicle_lod_details_*.png'))) {
                throw "Skopiowane tekstury nie odpowiadają wejściu kolejki $key. Ponów reimport."
            }
            $seedStamp = @{ input = $seed; library = Get-WorkerLibraryFingerprint $worker }
            Write-WaveStamp $seedMarker $seedStamp
        }
        foreach ($tile in $lanes[$key]) {
            $overlay = "$worker/Data/raw/derived/$tile"
            $original = "$waveRoot/Data/raw/derived/$tile"
            foreach ($kind in 'world', 'signs') {
                if ((Test-Path -LiteralPath "$original/$kind") -and -not (Get-Item -LiteralPath "$overlay/$kind" -ErrorAction SilentlyContinue)) {
                    New-Item -ItemType Junction -Path "$overlay/$kind" -Target (Get-Item -LiteralPath "$original/$kind").FullName | Out-Null
                }
            }
        }
        [pscustomobject]@{
            Key = $key; Worker = $worker; Tiles = $lanes[$key]; Seed = $seedId; Stage = $stage
            Textures = $textures; TexturePaths = $texturePaths; Library = $seedStamp.library
        }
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
    if ($sharedSeed -cne (Get-WaveFingerprint $waveRoot $sharedSeedPaths) -or
        $libraryInput -cne (Get-WaveFingerprint $waveRoot $libraryPaths) -or
        $libraryStamp.output -cne (Get-WaveFingerprint $stage @('shared', 'regions', 'plant-bases.json'))) {
        throw 'Wspólne wejście zmieniło się w trakcie reimportu. Ponów reimport.'
    }
    foreach ($job in $jobs) {
        if ($job.Textures -cne (Get-WaveFingerprint $waveRoot $job.TexturePaths @('vehicle_lod_details_*.png')) -or
            $job.Textures -cne (Get-WaveFingerprint $job.Worker $job.TexturePaths @('vehicle_lod_details_*.png'))) {
            throw "Tekstury kolejki $($job.Key) zmieniły się w trakcie reimportu. Ponów reimport."
        }
        if ($job.Library -cne (Get-WorkerLibraryFingerprint $job.Worker)) {
            throw "Biblioteka kolejki $($job.Key) zmieniła się w trakcie reimportu. Ponów reimport."
        }
        foreach ($tile in $job.Tiles) {
            $source = "$($job.Worker)/game/Assets/_Generated/World/$tile"
            $target = "$generated/World/$tile"
            Assert-TileScenes $tile $source
            $stamp = Read-WaveStamp "$run/done/$tile"
            $files = @(Get-TileOutputFiles $source)
            if (-not (Test-TileImport $stamp (Get-TileImportInput $job.Worker $tile "$($job.Seed)/$($job.Library)") $source $files)) {
                throw "Brak zgodności wejścia i scen po imporcie $tile. Ponów reimport."
            }
            Publish-TileImport $tile $source $target $stamp.output "$run/quarantine"
        }
    }
    if (-not (Test-Path -LiteralPath "$generated/World.meta")) {
        Copy-Item -LiteralPath "$($jobs[0].Worker)/game/Assets/_Generated/World.meta" -Destination "$generated/World.meta"
    }
    if (-not (Test-Path -LiteralPath "$generated.meta")) {
        Copy-Item -LiteralPath "$($jobs[0].Worker)/game/Assets/_Generated.meta" -Destination "$generated.meta"
    }
    Write-WaveStamp "$run/reimport.complete" @{ revision = $revision; library = $libraryInput; seeds = ($jobs.Seed -join ',') }
    Write-Host "Reimport 54/54. Projekt builda: $waveRoot. Logi: $evidenceDir/logs. Biblioteka wspólna: $stage/shared."
}
finally { $lock.Dispose() }
