[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateRange(1, 5)][int]$Lanes,
    [switch]$KeepWorkers,
    [ValidateSet(1, 2)][int]$Build12Stage
)

. "$PSScriptRoot/common.ps1"
. "$PSScriptRoot/reimport-files.ps1"
. "$PSScriptRoot/reimport-worktrees.ps1"

if ($Build12Stage) {
    $scope = & uv run --no-project python -B "$waveRoot/scripts/build12-scope.py" --stage $Build12Stage --mode reimport
    if ($LASTEXITCODE) { throw 'Niekompletny zakres lub wejścia #12.' }
    $scope = $scope | ConvertFrom-Json
    $fullQueue = @($scope.regionIds | ForEach-Object { [pscustomobject]@{ tile = $_ } })
    $waveName = 'build12-s25'
    $evidenceDir = Join-Path $mainRoot "artifacts/$waveName/etap$Build12Stage"
    # Oba etapy współdzielą blokadę publikacji w projekcie.
    $stateDir = "$waveRoot/artifacts/$waveName/run"
}

$worktreeDir = Split-Path -Parent $waveRoot
$generated = "$waveRoot/game/Assets/_Generated"

function Get-ReimportInputs {
    $revision = git -C $waveRoot rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Nie można odczytać rewizji.' }
    $run = if ($Build12Stage) { "$stateDir/etap$Build12Stage/reimport/$revision" } else { "$stateDir/reimport/$revision" }
    $libraryPaths = @('art-source/world/props', 'art-source/world/signs', 'art-source/world/textures',
        'art-source/world/vegetation', 'art-source/world/landmarks', 'art-source/world/megascans/_generated')
    $stagePaths = @('art-source/world/props', 'art-source/world/signs')
    foreach ($tile in $fullQueue.tile) {
        $rel = "Data/raw/derived/$tile"
        $stagePaths += @("$rel/props", "$rel/signs")
        $libraryPaths += @(Get-ChildItem -LiteralPath "$waveRoot/$rel/world" -Filter 'instances_*.json' -File -ErrorAction SilentlyContinue |
            ForEach-Object { "$rel/world/$($_.Name)" })
    }
    $libraryPaths += $stagePaths
    $libraryInput = Get-WaveFingerprint $waveRoot $libraryPaths
    $libraryStamp = Read-WaveStamp "$run/library.ready"
    $stage = if ($libraryStamp.stage) { Get-Item -LiteralPath $libraryStamp.stage -Force -ErrorAction SilentlyContinue }
    $stageOutputs = @('shared', 'regions', 'plant-bases.json')
    if ($libraryStamp.input -cne $libraryInput -or -not $stage -or -not $stage.PSIsContainer -or
        ($stage.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        $stage.Parent.FullName -ne [IO.Path]::GetFullPath($run) -or $stage.Name -cnotmatch '^library-[a-f0-9]{32}$' -or
        -not (Test-Path -LiteralPath "$($stage.FullName)/plant-bases.json" -PathType Leaf) -or
        $libraryStamp.output -cne (Get-WaveFingerprint $stage.FullName $stageOutputs)) {
        $libraryStamp = $null
    }
    $stageBytes = 0L
    if (-not $libraryStamp) {
        # WORKING_VALUE: source libraries can appear in both shared and regional
        # outputs. Allow for the procedural base and temporary export files.
        $stageBytes = 2GB
        foreach ($path in $stagePaths) { $stageBytes += 2 * (Get-ReimportTreeBytes "$waveRoot/$path") }
    }
    $sharedSeedPaths = $reimportPrivateInputs + $reimportSharedInputs + @('game/Assets/_Generated.meta')
    $sharedSeedPaths += @(Get-ChildItem -LiteralPath $generated -Force -ErrorAction SilentlyContinue | Where-Object Name -NE 'World' |
        ForEach-Object { "game/Assets/_Generated/$($_.Name)" })
    [pscustomobject]@{
        Revision = $revision; Run = $run; LibraryPaths = $libraryPaths; LibraryInput = $libraryInput
        LibraryStamp = $libraryStamp; StageBytes = $stageBytes; StageOutputs = $stageOutputs
        SharedSeedPaths = $sharedSeedPaths
        SharedSeed = if ($libraryStamp) { Get-WaveFingerprint $waveRoot $sharedSeedPaths }
    }
}

function Get-ReimportJobs($Inputs, $Queues, [long]$WorkerBytes) {
    if (-not $Inputs.LibraryStamp) { return }
    $revision = $Inputs.Revision
    foreach ($key in $Queues.Keys) {
        $texturePaths = @($Queues[$key] | Where-Object { $_ -cne 'bialystok-industrial-c' } |
            ForEach-Object { "Data/raw/derived/$_/textures" })
        $textures = Get-WaveFingerprint $waveRoot $texturePaths @('vehicle_lod_details_*.png')
        $seed = "sparse-v1/$($Queues[$key] -join ',')/$($Inputs.SharedSeed)/$($Inputs.LibraryStamp.output)/$textures"
        if ($Build12Stage) { $seed = "$waveName/etap$Build12Stage/$seed" }
        $seedId = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($seed)))
        $worker = Join-Path $worktreeDir "w18-$($revision.Substring(0, 8))-$key-$($seedId.Substring(0, 12))"
        [pscustomobject]@{
            Key = $key; Worker = $worker; Tiles = $Queues[$key]; Seed = $seedId
            SeedInput = $seed; Stage = $Inputs.LibraryStamp.stage
            Textures = $textures; TexturePaths = $texturePaths; Library = $null
            PresentBytes = Get-ReimportCheckoutBytes $waveRoot $worker $revision $WorkerBytes
        }
    }
}

function Get-ReimportDiskPlan($Inputs, [long]$FreeBytes, [int]$RequestedLanes) {
    $tileBytes = Get-ReimportTileBytes $waveRoot $fullQueue.tile
    New-ReimportPlan $fullQueue.tile $tileBytes $FreeBytes $RequestedLanes $Inputs.StageBytes {
        param($queues, $workerBytes)
        Get-ReimportJobs $Inputs $queues $workerBytes
    }
}

$inputs = Get-ReimportInputs
$freeBytes = Get-ReimportFreeBytes $worktreeDir
$diskPlan = Get-ReimportDiskPlan $inputs $freeBytes $Lanes
foreach ($key in $diskPlan.Queues.Keys) {
    $tiles = $diskPlan.Queues[$key]
    Write-Host ('{0} ({1} kafli, {2:N1} GiB): {3}' -f
        $key, $tiles.Count, ($diskPlan.QueueBytes[$key] / 1GB), ($tiles -join ', '))
}
Write-Host ('Plan {0} kafli, {1} kolejek. Wolne {2:N2} GiB, robotnik {3:N2} GiB (WORKING_VALUE), już zajęte przez pasujące checkouty {4:N2} GiB, staging {5:N2} GiB (WORKING_VALUE), wymagane {6:N2} GiB z rezerwą.' -f
    $fullQueue.Count, $diskPlan.Queues.Count, ($freeBytes / 1GB), ($diskPlan.WorkerBytes / 1GB),
    ($diskPlan.PreparedBytes / 1GB), ($diskPlan.StageBytes / 1GB), ($diskPlan.RequiredBytes / 1GB))
if ($KeepWorkers) { Write-Host 'Po sukcesie checkouty zostaną zachowane.' }
else { Write-Host 'Po sukcesie checkouty zostaną usunięte.' }
Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) ($diskPlan.RequiredBytes - $reimportDiskReserve) 'przed startem'
if (-not $PSCmdlet.ShouldProcess("$($fullQueue.Count) kafli", 'Przygotuj bibliotekę i uruchom reimport Win64 Low+High')) { return }

Initialize-WaveRuntime
$lock = Enter-WaveLock 'reimport'
try {
    if (-not $Build12Stage -and -not (Test-Path -LiteralPath "$stateDir/final.checked")) { throw 'Najpierw zakończ final.ps1.' }
    if (git status --porcelain) { throw 'Do reimportu potrzebny jest czysty snapshot Git po finale.' }
    Assert-UnityClosed "$waveRoot/game"
    $inputs = Get-ReimportInputs
    $diskPlan = Get-ReimportDiskPlan $inputs (Get-ReimportFreeBytes $worktreeDir) $diskPlan.Queues.Count
    $workerBudget = $diskPlan.WorkerBytes * $diskPlan.Queues.Count
    Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) ($diskPlan.RequiredBytes - $reimportDiskReserve) 'po zajęciu blokady reimportu'
    $revision = $inputs.Revision
    $run = $inputs.Run
    $planFile = "$run/plan.json"
    New-Item -ItemType Directory -Force "$run/done" | Out-Null
    if (Test-Path -LiteralPath "$run/reimport.complete") {
        Remove-Item -LiteralPath "$run/reimport.complete"
    }

    if (-not $inputs.LibraryStamp) {
        # A fresh stage also handles removed prototypes or sign textures.
        $stage = "$run/library-$([guid]::NewGuid().ToString('N'))"
        $log = "$evidenceDir/logs/reimport-library.log"
        $libraryArgs = @('-u', "$waveDir/props-library.py", '--stage', $stage)
        if ($Build12Stage) {
            $queueFile = "$run/queue-full.csv"
            $fullQueue | Export-Csv -LiteralPath $queueFile -NoTypeInformation
            $libraryArgs += @('--queue-file', $queueFile)
        }
        Invoke-WithHeavySlot "$waveName-library" $log {
            Invoke-WaveStep 'pełna biblioteka propsów' $python $libraryArgs $log
        }
        if ($inputs.LibraryInput -cne (Get-WaveFingerprint $waveRoot $inputs.LibraryPaths)) {
            throw 'Wejście biblioteki zmieniło się podczas przygotowania. Ponów reimport.'
        }
        $inputs.LibraryStamp = @{
            input = $inputs.LibraryInput; stage = $stage
            output = Get-WaveFingerprint $stage $inputs.StageOutputs
        }
        Write-WaveStamp "$run/library.ready" $inputs.LibraryStamp
        $inputs.SharedSeed = Get-WaveFingerprint $waveRoot $inputs.SharedSeedPaths
        $diskPlan.Jobs = @(Get-ReimportJobs $inputs $diskPlan.Queues $diskPlan.WorkerBytes)
    }

    $stage = $inputs.LibraryStamp.stage
    foreach ($prefab in 'Truck/Tractor4x2_TRAKT.prefab', 'Trailer/Trailer_Curtainsider_Art.prefab') {
        if (-not (Test-Path -LiteralPath "$generated/$prefab") -or -not (Test-Path -LiteralPath "$generated/$prefab.meta")) {
            throw "Brak $generated/$prefab.meta. Przygotuj wspólne prefaby przed rozdzieleniem scen."
        }
    }
    # Te checkouty mają krótkie ścieżki, odrębne Library, pliki projektu i prywatne nakładki derived.
    $jobs = $diskPlan.Jobs
    $preparedBytes = [long]($jobs | Measure-Object PresentBytes -Sum).Sum
    foreach ($job in $jobs) {
        $key = $job.Key
        $worker = $job.Worker
        $seed = $job.SeedInput
        Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) ($workerBudget - $preparedBytes) "przed robotnikiem $key"
        Initialize-ReimportCheckout $waveRoot $worker $revision
        $seedMarker = "$run/$key-$($job.Seed).seeded"
        $seedStamp = Read-WaveStamp $seedMarker
        if ($seedStamp.input -cne $seed -or $seedStamp.library -cne (Get-WorkerLibraryFingerprint $worker)) {
            foreach ($rel in $reimportPrivateInputs) {
                if (Test-Path -LiteralPath "$waveRoot/$rel") { Copy-WaveTree "$waveRoot/$rel" "$worker/$rel" | Out-Host }
            }
            Copy-ReimportCommonAssets $generated "$worker/game/Assets/_Generated"
            Copy-WaveTree "$stage/shared" "$worker/art-source/world" @('/IS', '/IT', '/IM') | Out-Host
            foreach ($tile in $job.Tiles) {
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
            if ($job.Textures -cne (Get-WaveFingerprint $worker $job.TexturePaths @('vehicle_lod_details_*.png'))) {
                throw "Skopiowane tekstury nie odpowiadają wejściu kolejki $key. Ponów reimport."
            }
            $seedStamp = @{ input = $seed; library = Get-WorkerLibraryFingerprint $worker }
            Write-WaveStamp $seedMarker $seedStamp
        }
        foreach ($rel in $reimportSharedInputs) {
            Set-ReimportJunction "$waveRoot/$rel" "$worker/$rel"
        }
        foreach ($tile in $job.Tiles) {
            $overlay = "$worker/Data/raw/derived/$tile"
            $original = "$waveRoot/Data/raw/derived/$tile"
            foreach ($kind in 'world', 'signs') {
                Set-ReimportJunction "$original/$kind" "$overlay/$kind"
            }
        }
        $preparedBytes += [math]::Min($diskPlan.WorkerBytes, (Get-ReimportTreeBytes $worker)) - $job.PresentBytes
        $job.Library = $seedStamp.library
    }
    Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) ($workerBudget - $preparedBytes) 'przed uruchomieniem importerów'
    ConvertTo-Json -InputObject @($jobs) -Depth 4 | Set-Content -LiteralPath $planFile
    $runner = "$waveDir/reimport-worker.ps1"
    # ForEach-Object -Parallel czeka na wszystkie procesy pwsh. Każdy proces uruchamia Unity na pierwszym planie.
    $results = @($jobs | ForEach-Object -ThrottleLimit $jobs.Count -Parallel {
        $workerArgs = @('-Plan', $using:planFile, '-Lane', $_.Key)
        if ($using:Build12Stage) { $workerArgs += @('-Build12Stage', $using:Build12Stage) }
        & pwsh -NoProfile -File $using:runner @workerArgs | Out-Host
        [pscustomobject]@{ Key = $_.Key; Code = $LASTEXITCODE }
    })
    if ($results.Count -ne $jobs.Count -or ($results | Where-Object Code -NE 0)) {
        throw "Import przerwany (kolejki: $($results | ConvertTo-Json -Compress)). Po naprawie ponów to polecenie."
    }

    Assert-UnityClosed "$waveRoot/game"
    if ($inputs.SharedSeed -cne (Get-WaveFingerprint $waveRoot $inputs.SharedSeedPaths) -or
        $inputs.LibraryInput -cne (Get-WaveFingerprint $waveRoot $inputs.LibraryPaths) -or
        $inputs.LibraryStamp.output -cne (Get-WaveFingerprint $stage $inputs.StageOutputs)) {
        throw 'Wspólne wejście zmieniło się w trakcie reimportu. Ponów reimport.'
    }
    $publication = foreach ($job in $jobs) {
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
            [pscustomobject]@{
                Tile = $tile; Source = $source; Target = $target; Output = $stamp.output
                Bytes = Get-TilePublishBytes $source $target $stamp.output $files
            }
        }
    }
    $parentMeta = foreach ($file in '_Generated/World.meta', '_Generated.meta') {
        $target = "$waveRoot/game/Assets/$file"
        if (-not (Test-Path -LiteralPath $target -PathType Leaf)) {
            $source = Get-Item -LiteralPath "$($jobs[0].Worker)/game/Assets/$file" -Force -ErrorAction Stop
            [pscustomobject]@{ Source = $source.FullName; Target = $target; Bytes = $source.Length }
        }
    }
    $metaBytes = [long]($parentMeta | Measure-Object Bytes -Sum).Sum
    $pendingBytes = $metaBytes + [long]($publication | Measure-Object Bytes -Sum).Sum
    Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) $pendingBytes 'przed publikacją całego zestawu'
    foreach ($entry in $publication) {
        Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) $pendingBytes "przed publikacją $($entry.Tile)"
        Publish-TileImport $entry.Tile $entry.Source $entry.Target $entry.Output "$run/quarantine"
        $pendingBytes -= $entry.Bytes
    }
    Assert-ReimportSpace (Get-ReimportFreeBytes $worktreeDir) $metaBytes 'przed publikacją nadrzędnych .meta'
    foreach ($entry in $parentMeta) {
        Copy-Item -LiteralPath $entry.Source -Destination $entry.Target
    }
    Write-WaveStamp "$run/reimport.complete" @{ revision = $revision; library = $inputs.LibraryInput; seeds = ($jobs.Seed -join ',') }
    if (-not $KeepWorkers) {
        foreach ($job in $jobs) {
            try { Remove-ReimportCheckout $waveRoot $job $revision }
            catch { Write-Warning "Nie udało się posprzątać $($job.Worker): $_" }
        }
    }
    Write-Host "Reimport $($fullQueue.Count)/$($fullQueue.Count). Projekt builda: $waveRoot. Logi: $evidenceDir/logs. Biblioteka wspólna: $stage/shared."
}
finally { $lock.Dispose() }
