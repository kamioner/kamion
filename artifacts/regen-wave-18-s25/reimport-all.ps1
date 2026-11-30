[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateRange(1, 5)][int]$Lanes,
    [switch]$KeepWorkers
)

. "$PSScriptRoot/common.ps1"
. "$PSScriptRoot/reimport-files.ps1"
. "$PSScriptRoot/reimport-worktrees.ps1"

# Prosty podział przy równej wadze importów. Wagi kolejki fali 16 mierzą GIS.
$worktreeDir = Split-Path -Parent $waveRoot
$freeBytes = Get-ReimportFreeBytes $worktreeDir
$tileBytes = Get-ReimportTileBytes $waveRoot $fullQueue.tile
$diskPlan = New-ReimportPlan $fullQueue.tile $tileBytes $freeBytes $Lanes
$queues = $diskPlan.Queues
foreach ($key in $queues.Keys) {
    Write-Host ('{0} ({1} kafli, {2:N1} GiB): {3}' -f
        $key, $queues[$key].Count, ($diskPlan.QueueBytes[$key] / 1GB), ($queues[$key] -join ', '))
}
Write-Host ('Plan {0} kafli, {1} kolejek. Wolne {2:N1} GiB, szacunek na robotnika {3:N1} GiB (WORKING_VALUE), wymagane {4:N1} GiB z 40 GiB zapasu.' -f
    $fullQueue.Count, $queues.Count, ($freeBytes / 1GB), ($diskPlan.WorkerBytes / 1GB), ($diskPlan.RequiredBytes / 1GB))
if ($KeepWorkers) { Write-Host 'Po sukcesie checkouty zostaną zachowane.' }
else { Write-Host 'Po sukcesie checkouty zostaną usunięte.' }
Assert-ReimportSpace $freeBytes $diskPlan.WorkerBytes $queues.Count 'przed startem'
if (-not $PSCmdlet.ShouldProcess("$($fullQueue.Count) kafli", 'Przygotuj bibliotekę i uruchom reimport Win64 Low+High')) { return }

Initialize-WaveRuntime
$lock = Enter-WaveLock 'reimport'
try {
    Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) $diskPlan.WorkerBytes $queues.Count 'po zajęciu blokady reimportu'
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
    $sharedSeedPaths = $reimportPrivateInputs + $reimportSharedInputs + @('game/Assets/_Generated.meta')
    $sharedSeedPaths += @(Get-ChildItem -LiteralPath $generated -Force | Where-Object Name -NE 'World' |
        ForEach-Object { "game/Assets/_Generated/$($_.Name)" })
    $sharedSeed = Get-WaveFingerprint $waveRoot $sharedSeedPaths
    $preparedBytes = 0L
    $jobs = foreach ($key in $queues.Keys) {
        $texturePaths = @($queues[$key] | Where-Object { $_ -cne 'bialystok-industrial-c' } |
            ForEach-Object { "Data/raw/derived/$_/textures" })
        $textures = Get-WaveFingerprint $waveRoot $texturePaths @('vehicle_lod_details_*.png')
        $seed = "sparse-v1/$($queues[$key] -join ',')/$sharedSeed/$($libraryStamp.output)/$textures"
        $seedId = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($seed)))
        $worker = Join-Path $worktreeDir "w18-$($revision.Substring(0, 8))-$key-$($seedId.Substring(0, 12))"
        Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) $diskPlan.WorkerBytes $queues.Count "przed robotnikiem $key" $preparedBytes
        Initialize-ReimportCheckout $waveRoot $worker $revision
        $seedMarker = "$run/$key-$seedId.seeded"
        $seedStamp = Read-WaveStamp $seedMarker
        if ($seedStamp.input -cne $seed -or $seedStamp.library -cne (Get-WorkerLibraryFingerprint $worker)) {
            foreach ($rel in $reimportPrivateInputs) {
                if (Test-Path -LiteralPath "$waveRoot/$rel") { Copy-WaveTree "$waveRoot/$rel" "$worker/$rel" | Out-Host }
            }
            Copy-ReimportCommonAssets $generated "$worker/game/Assets/_Generated"
            Copy-WaveTree "$stage/shared" "$worker/art-source/world" @('/IS', '/IT', '/IM') | Out-Host
            foreach ($tile in $queues[$key]) {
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
        foreach ($rel in $reimportSharedInputs) {
            Set-ReimportJunction "$waveRoot/$rel" "$worker/$rel"
        }
        foreach ($tile in $queues[$key]) {
            $overlay = "$worker/Data/raw/derived/$tile"
            $original = "$waveRoot/Data/raw/derived/$tile"
            foreach ($kind in 'world', 'signs') {
                Set-ReimportJunction "$original/$kind" "$overlay/$kind"
            }
        }
        $preparedBytes += [math]::Min($diskPlan.WorkerBytes, (Get-ReimportTreeBytes $worker))
        [pscustomobject]@{
            Key = $key; Worker = $worker; Tiles = $queues[$key]; Seed = $seedId; Stage = $stage
            Textures = $textures; TexturePaths = $texturePaths; Library = $seedStamp.library
        }
    }
    Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) $diskPlan.WorkerBytes $queues.Count 'przed uruchomieniem importerów' $preparedBytes
    ConvertTo-Json -InputObject @($jobs) -Depth 4 | Set-Content -LiteralPath $planFile
    $runner = "$waveDir/reimport-worker.ps1"
    # ForEach-Object -Parallel czeka na wszystkie procesy pwsh. Każdy proces uruchamia Unity na pierwszym planie.
    $results = @($jobs | ForEach-Object -ThrottleLimit $queues.Count -Parallel {
        & pwsh -NoProfile -File $using:runner -Plan $using:planFile -Lane $_.Key | Out-Host
        [pscustomobject]@{ Key = $_.Key; Code = $LASTEXITCODE }
    })
    if ($results.Count -ne $queues.Count -or ($results | Where-Object Code -NE 0)) {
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
            Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) 0 0 "przed publikacją $tile"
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
    if (-not $KeepWorkers) {
        foreach ($job in $jobs) {
            try { Remove-ReimportCheckout $waveRoot $job $revision }
            catch { Write-Warning "Nie udało się posprzątać $($job.Worker): $_" }
        }
    }
    Write-Host "Reimport $($fullQueue.Count)/$($fullQueue.Count). Projekt builda: $waveRoot. Logi: $evidenceDir/logs. Biblioteka wspólna: $stage/shared."
}
finally { $lock.Dispose() }
