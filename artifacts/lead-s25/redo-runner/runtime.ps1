function Enter-RedoLock([string]$Path) {
    while ($true) {
        try { return [IO.File]::Open($Path, 'OpenOrCreate', 'ReadWrite', 'None') }
        catch [IO.IOException] {
            if (($_.Exception.HResult -band 0xffff) -notin 32, 33) { throw }
            Start-Sleep -Seconds 5
        }
    }
}

function Get-LaneName([int]$Number) { "redo-$RunId-$Number" }
function Get-LaneRoot([int]$Number) { "E:/kamion-wt/$(Get-LaneName $Number)" }

function Get-MonkiAscSource {
    "$mainRoot/artifacts/codex-gen-integration-s25/nmt-monki-2025/83334_1748311_N-34-94-D-a-3-4.asc"
}

function Get-TreeBytes([string]$Path) {
    if (Test-Path -LiteralPath $Path -PathType Container) {
        [long](Get-ChildItem -LiteralPath $Path -File -Recurse -Force | Measure-Object Length -Sum).Sum
    } else { 0L }
}

function Assert-Disk([string]$Drive, [long]$Required) {
    $free = [IO.DriveInfo]::new($Drive).AvailableFreeSpace
    if ($free -lt $Required) {
        throw ('Za mało miejsca na {0}. Wolne {1:N2} GiB, potrzeba {2:N2} GiB.' -f $Drive, ($free / 1GB), ($Required / 1GB))
    }
}

function Assert-PlainDirectory([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Oczekiwano zwykłego katalogu: $Path"
    }
}

function Assert-LaneRoot($Plan, [int]$Number) {
    $root = Get-LaneRoot $Number
    foreach ($path in 'E:/kamion-wt', $root, "$root/Data", "$root/Data/raw", "$root/Data/raw/derived") {
        Assert-PlainDirectory $path
    }
    $actual = @(git -C $root rev-parse --path-format=absolute --show-toplevel HEAD --git-common-dir)
    if ($LASTEXITCODE -or $actual.Count -ne 3 -or $actual[0] -ne $root -or
        $actual[1] -cne $Plan.revision -or $actual[2] -ne $gitCommon -or
        (git -C $root branch --show-current) -cne (Get-LaneName $Number)) {
        throw "Nieprawidłowy checkout toru $Number. Oczekiwano $root i $($Plan.revision)."
    }
}

function Write-RedoJson([string]$Path, $Value) {
    $Value | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath "$Path.tmp"
    [IO.File]::Move("$Path.tmp", $Path, $true)
}

function Get-RedoProgress($Plan) {
    foreach ($row in $Plan.rows) {
        $prefix = "$run/tiles/$($row.tile)"
        $state = if (Test-Path -LiteralPath "$prefix.json") {
            Get-Content -LiteralPath "$prefix.json" -Raw | ConvertFrom-Json
        }
        $status = if (Test-Path -LiteralPath "$prefix.published") { 'published' }
        elseif (Test-Path -LiteralPath "$prefix.done") { 'done' }
        elseif ($state) { $state.status }
        else { 'pending' }
        [pscustomobject][ordered]@{
            order=$row.order; tile=$row.tile; lane=$row.lane; estimate_seconds=$row.estimate_seconds
            wait_for=$row.wait_for -join ','; status=$status
            updated_utc=$state.updated_utc; error=$state.error
        }
    }
}

function Update-RedoProgress($Plan, [string]$Tile, [string]$Status, [string]$Failure) {
    $guard = Enter-RedoLock "$run/progress.lock"
    try {
        if ($Tile) {
            Write-RedoJson "$run/tiles/$Tile.json" @{
                status=$Status; updated_utc=[datetime]::UtcNow.ToString('o'); error=$Failure
            }
        }
        Get-RedoProgress $Plan | Export-Csv -LiteralPath "$run/progress.csv.tmp"
        [IO.File]::Move("$run/progress.csv.tmp", "$run/progress.csv", $true)
    }
    finally { $guard.Dispose() }
}

function Assert-RedoInputs($Plan) {
    $files = @(git -C $sourceRoot ls-tree -r --name-only $Plan.revision -- Data/Regions tools/worldgen/qa)
    if ($LASTEXITCODE) { throw 'Nie udało się odczytać plików wejściowych rewizji bazowej.' }
    $paths = [Collections.Generic.HashSet[string]]::new([string[]]$files, [StringComparer]::Ordinal)
    $missing = @(foreach ($row in $Plan.rows) {
        $id = $row.tile
        foreach ($file in 'roads.graph.json','terrain.json','generated/world_manifest.json','turn_restrictions.json') {
            $path = "Data/Regions/$id/$file"
            if (!$paths.Contains($path)) { "$($Plan.revision):$path" }
        }
        $chunk = "$mainRoot/Data/raw/derived/$id/world/chunk_0_0.glb"
        if (!(Test-Path -LiteralPath $chunk -PathType Leaf)) { $chunk }
    })
    foreach ($path in 'tools/worldgen/qa/monki_nmt_audit.py', 'Data/Regions/monki/sources.authored.json') {
        if (!$paths.Contains($path)) { $missing += "$($Plan.revision):$path" }
    }
    $ascSource = Get-MonkiAscSource
    if (!(Test-Path -LiteralPath $ascSource -PathType Leaf)) { $missing += $ascSource }
    if ($missing.Count) { throw "Brak danych bazowych po fali 20:$([Environment]::NewLine)$($missing -join [Environment]::NewLine)" }
}

function Initialize-RedoRun($Plan) {
    Assert-RedoInputs $Plan
    New-Item -ItemType Directory -Force "$run/tiles", "$run/logs", "$mainRoot/artifacts/locks" | Out-Null
    $guard = Enter-RedoLock "$run/prepare.lock"
    try {
        if (Test-Path -LiteralPath $manifest) {
            $saved = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
            if (($saved | ConvertTo-Json -Depth 10 -Compress) -cne ($Plan | ConvertTo-Json -Depth 10 -Compress)) {
                throw 'Kolejka, baza lub ustawienia różnią się od zapisanego planu. Użyj innego -RunId.'
            }
        }
        else { Write-RedoJson $manifest $Plan }
        $pending = @(1..$Plan.lanes | Where-Object { !(Test-Path -LiteralPath "$run/lane-$_.ready") })
        $copies = 'Data/raw/cc0','art-source/world/cc0/_raw','art-source/world/megascans',
            'game/Assets/_Generated','art-source/truck/interior/export','game/Library','Data/raw/derived'
        Assert-PlainDirectory "$mainRoot/Data/raw/derived"
        $copyBytes = if ($pending.Count) {
            [long]($copies | ForEach-Object { Get-TreeBytes "$mainRoot/$_" } | Measure-Object -Sum).Sum
        } else { 0L }
        # Publish kopiuje kafle po kolei i usuwa poprzednią wersję po znaczniku, a przed
        # każdym kaflem sprawdza miejsce osobno — szczyt na C: to rezerwa + największy kafel
        # (lider s25, 06.12; jak w Publish-RedoRun).
        $publishBytes = [long]($Plan.rows | ForEach-Object {
            Get-TreeBytes "$mainRoot/Data/raw/derived/$($_.tile)"
        } | Measure-Object -Maximum).Maximum
        Assert-Disk 'C' ($Plan.reserve_c_bytes + $publishBytes)
        Assert-Disk 'E' ($Plan.reserve_e_bytes + $pending.Count * ($copyBytes + $Plan.growth_per_lane_bytes))
        foreach ($number in 1..$Plan.lanes) {
            $root = Get-LaneRoot $number
            if ($number -in $pending) {
                if (Test-Path -LiteralPath $root) { throw "Worktree istnieje bez znacznika gotowości: $root. Sprawdź instrukcję wznowienia." }
                & pwsh -NoProfile -File "$sourceRoot/scripts/new-agent-worktree.ps1" -Name (Get-LaneName $number) -Base $Plan.revision -Drive E -CopyDerived
                if ($LASTEXITCODE) { throw "Nie udało się przygotować toru $number." }
                Assert-LaneRoot $Plan $number
                New-Item -ItemType File -Path "$run/lane-$number.ready" | Out-Null
            }
            else { Assert-LaneRoot $Plan $number }
        }
        Update-RedoProgress $Plan
        New-Item -ItemType File -Force -Path "$run/prepared" | Out-Null
    }
    finally { $guard.Dispose() }
}

function Invoke-RedoStep([string]$Name, [string]$Program, [string[]]$Arguments, [string]$Log) {
    Write-Host "[$(Get-Date -Format s)] $Name ($Log)"
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Add-Content -LiteralPath $Log -Value "[$(Get-Date -Format o)] BEGIN $Name"
    & $Program @Arguments *>> $Log
    $code = $LASTEXITCODE
    Add-Content -LiteralPath $Log -Value "[$(Get-Date -Format o)] END $Name exit=$code seconds=$([math]::Round($clock.Elapsed.TotalSeconds, 1))"
    if ($code -ne 0) { throw "$Name zakończył się kodem $code. Log: $Log" }
}

function Invoke-RedoSlot([string]$Pool, [string]$Owner, [string]$Log, [scriptblock]$Work) {
    $slotArguments = @('-NoProfile','-File',"$sourceRoot/scripts/unity-slot.ps1",'-Pool',$Pool,'-Owner',$Owner)
    Invoke-RedoStep "slot $Pool acquire" 'pwsh' ($slotArguments + '-Acquire') $Log
    try { & $Work }
    finally { Invoke-RedoStep "slot $Pool release" 'pwsh' ($slotArguments + '-Release') $Log }
}

function Invoke-RedoUnity([string]$Owner, [string]$Log, [scriptblock]$Work) {
    $guard = Enter-RedoLock "$mainRoot/artifacts/locks/redo-runner-unity.lock"
    $protected = @('game/ProjectSettings','game/Packages',':(glob)**/*.asmdef',
        'game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat','game/Assets/Resources','game/Assets/Resources.meta')
    $restore = @('game/ProjectSettings/QualitySettings.asset','game/ProjectSettings/ProjectSettings.asset',
        'game/ProjectSettings/EditorBuildSettings.asset','game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat')
    try {
        if (git status --porcelain -- @protected) { throw 'Worktree ma zmiany w chronionych ścieżkach Unity.' }
        $unityWork = $Work
        Invoke-RedoSlot 'heavy' $Owner $Log {
            Invoke-RedoSlot 'unity' $Owner $Log {
                $editorLock = 'game/Temp/UnityLockfile'
                if (Test-Path -LiteralPath $editorLock) {
                    [IO.File]::Open($editorLock, 'Open', 'Read', 'None').Dispose()
                }
                try { & $unityWork }
                finally {
                    foreach ($path in $restore) {
                        git diff --quiet -- $path
                        if ($LASTEXITCODE -eq 1) {
                            git restore --worktree -- $path
                            if ($LASTEXITCODE) { throw "Nie udało się odtworzyć $path." }
                        }
                    }
                    if (git status --porcelain -- @protected) { throw 'Unity zmieniło chronioną ścieżkę. Sprawdź git status.' }
                }
            }
        }
    }
    finally { $guard.Dispose() }
}

function Get-RedoScene([string]$Tile) {
    if ($Tile -ceq 'bialystok-industrial-c') { 'WorldC' } else { "World_$Tile" }
}

function Assert-RedoScenes([string]$Tile) {
    $scene = Get-RedoScene $Tile
    $folder = "game/Assets/_Generated/World/$Tile"
    foreach ($file in "$folder.meta", "$folder/Instances.asset", "$folder/Instances.asset.meta") {
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Brak wyniku importu: $file" }
    }
    foreach ($suffix in '', '_Tile', '_High', '_High_Tile') {
        foreach ($ext in '.unity','.unity.meta') {
            $file = "$folder/$scene$suffix$ext"
            if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Brak wyniku importu: $file" }
        }
    }
}

function Import-RedoTile([string]$Tile, [string]$Log) {
    foreach ($file in "Data/raw/derived/$Tile/world/chunk_0_0.glb", "Data/Regions/$Tile/route_start.json") {
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Brak wejścia importu: $file" }
    }
    $oldPath = $env:PATH
    try {
        $env:PATH = "$PSScriptRoot/shim;$oldPath"
        Invoke-RedoStep "import $Tile Win64 Low+High" 'pwsh' @('-NoProfile','-File','scripts/import-region.ps1',
            '-Region',$Tile,'-BuildTarget','Win64','-Tiers','Low,High','-MaterialTier','High') $Log
    }
    finally { $env:PATH = $oldPath }
    Assert-RedoScenes $Tile
}

function Render-RedoTile([string]$Tile, [string]$Phase, [string]$Log) {
    $scene = "$(Get-RedoScene $Tile)_High"
    foreach ($light in 'clear', 'overcast') {
        $out = "$run/vqa/$Phase/$Tile/$light"
        $start = [datetime]::UtcNow
        Invoke-RedoStep "VQA $Phase $Tile $light" 'pwsh' @('-NoProfile','-File','scripts/visual-qa.ps1',
            '-Scene',$scene,'-Pc','-BuildTarget','Win64','-Tier','High','-Lighting',$light,
            '-Width','1920','-Height','1080','-OutputDir',$out) $Log
        if (!(Get-ChildItem -LiteralPath $out -Filter '*.png' | Where-Object LastWriteTimeUtc -ge $start)) {
            throw "Brak świeżego PNG: $out."
        }
    }
}

function Build-RedoTile([string]$Tile, [string]$Log) {
    $region = "Data/Regions/$Tile"
    $generator = 'tools/worldgen/roads/build_world.py'
    if ($Tile -ceq 'monki') {
        $asc = Get-MonkiAscSource
        $local = 'Data/raw/nmt-monki-2025'
        New-Item -ItemType Directory -Force $local | Out-Null
        Assert-PlainDirectory $local
        Copy-Item -LiteralPath $asc -Destination $local -Force
        Invoke-RedoStep 'audyt źródeł NMT Moniek' $python @('-m','tools.worldgen.qa.monki_nmt_audit') $Log
        Invoke-RedoStep 'build_region monki' $python @('tools/worldgen/build_region.py','--region',$Tile) $Log
        $terrain = Get-Content -LiteralPath "$region/terrain.json" -Raw | ConvertFrom-Json
        if ($null -eq $terrain.missing_samples -or $terrain.missing_samples -ne 0 -or $terrain.nmt_fallback.samples -ne 979) {
            throw 'Kotwica monki wymaga 0 brakujących próbek i 979 próbek uzupełnionych według przyjętego audytu NMT.'
        }
    }
    Invoke-RedoStep 'check-route' $python @($generator,'--region',$Tile,'--check-route') $Log
    $doc = Get-Content -LiteralPath "$region/turn_restrictions.json" -Raw | ConvertFrom-Json
    if ($doc.schema -cne 'truck-sim-pl/turn-restrictions/1' -or $doc.restrictions -isnot [array]) {
        throw "Nieprawidłowy schemat zakazów skrętu: $region/turn_restrictions.json"
    }
    Invoke-RedoStep 'build_world' $python @('-u',$generator,'--region',$Tile,'--context') $Log
    Invoke-RedoStep 'export-route' $python @('scripts/export-route.py','--region',$Tile) $Log
    Invoke-RedoStep 'far_field po eksporcie trasy' $python @('tools/worldgen/streetscape/far_field.py','--region',$Tile) $Log
    Invoke-RedoStep 'KRTG' $python @('tools/worldgen/navgraph/build_route_graph.py','--region',$Tile) $Log

    $stage = "$run/knav/$Tile"
    New-Item -ItemType Directory -Force $stage | Out-Null
    $bin = "$stage/$Tile.bytes"
    if (Test-Path -LiteralPath $bin) { Remove-Item -LiteralPath $bin }
    Invoke-RedoStep 'KNAV v2' $python @('-u','tools/ui/build_nav_map.py','--region',$Tile,'--out-dir',$stage) $Log
    $header = [byte[]]::new(6)
    $stream = [IO.File]::OpenRead($bin)
    try { $stream.ReadExactly($header) }
    finally { $stream.Dispose() }
    if ([Convert]::ToHexString($header) -cne '4B4E41560200') { throw "Nieprawidłowy nagłówek KNAV v2: $bin" }
    $asset = Get-RedoNavAsset $Tile
    Copy-Item -LiteralPath $bin -Destination $asset -Force
    # s25: fidelity/run.py wymaga --art wewnątrz worktree (relative_to) — piszemy w torze, kopiujemy do stanu przebiegu.
    $artLocal = "artifacts/redo-fidelity/$Tile"
    Invoke-RedoStep 'fidelity' $python @('tools/worldgen/fidelity/run.py','--region',$Tile,'--art',$artLocal) $Log
    $artRun = "$run/fidelity/$Tile"
    New-Item -ItemType Directory -Force $artRun | Out-Null
    Copy-Item -Path "$artLocal/*" -Destination $artRun -Recurse -Force
}

function Get-RedoNavAsset([string]$Tile) {
    "game/Assets/_Project/UI/Resources/CabDisplay/Nav/$Tile.bytes"
}

function Sync-RedoContext($Plan, $Row) {
    foreach ($id in $Row.context) {
        $other = $Plan.rows | Where-Object tile -CEQ $id
        if ($other.lane -eq $Row.lane) { continue }
        $from = Get-LaneRoot $other.lane
        foreach ($file in 'route_start.json','roads.graph.json','generated/osm_context.json',
                'generated/streetscape_sources.json','forest_chm.json','forest_chm.png') {
            $relative = "Data/Regions/$id/$file"
            if (Test-Path -LiteralPath "$from/$relative" -PathType Leaf) {
                Copy-Item -LiteralPath "$from/$relative" -Destination $relative -Force
            }
        }
    }
}

function Assert-Prepared($Plan) {
    if (!(Test-Path -LiteralPath "$run/prepared")) { throw 'Najpierw ukończ -Action Prepare.' }
    foreach ($number in 1..$Plan.lanes) { Assert-LaneRoot $Plan $number }
}

function Invoke-RedoTile($Plan, $Row, [string]$Owner) {
    $id = $Row.tile
    $prefix = "$run/tiles/$id"
    $log = "$run/logs/$id.log"
    if (Test-Path -LiteralPath "$prefix.done") { return }
    Update-RedoProgress $Plan $id 'waiting'
    try {
        foreach ($dep in $Row.wait_for) {
            while (!(Test-Path -LiteralPath "$run/tiles/$dep.done")) {
                $stateFile = "$run/tiles/$dep.json"
                if ((Test-Path -LiteralPath $stateFile) -and
                    (Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json).status -eq 'failed') {
                    throw "Najpierw wznów tor zależnego kafla $dep."
                }
                Start-Sleep -Seconds 10
            }
        }
        Assert-Disk 'C' $Plan.reserve_c_bytes
        Assert-Disk 'E' ($Plan.reserve_e_bytes + $Plan.growth_per_lane_bytes)
        if (!(Test-Path -LiteralPath "$prefix.before")) {
            Update-RedoProgress $Plan $id 'visual-before'
            if (!(Test-Path -LiteralPath "Data/Regions/$id/route_start.json" -PathType Leaf)) {
                Invoke-RedoSlot 'heavy' $Owner $log {
                    Invoke-RedoStep 'export-route dla sceny bazowej' $python @('scripts/export-route.py','--region',$id) $log
                }
            }
            Invoke-RedoUnity $Owner $log {
                try { Assert-RedoScenes $id }
                catch { Import-RedoTile $id $log }
                Render-RedoTile $id 'before' $log
            }
            New-Item -ItemType File -Path "$prefix.before" | Out-Null
        }
        if (!(Test-Path -LiteralPath "$prefix.generated")) {
            Update-RedoProgress $Plan $id 'generating'
            Sync-RedoContext $Plan $Row
            Invoke-RedoSlot 'heavy' $Owner $log { Build-RedoTile $id $log }
            New-Item -ItemType File -Path "$prefix.generated" | Out-Null
        }
        Update-RedoProgress $Plan $id 'import-and-visual-after'
        Invoke-RedoUnity $Owner $log {
            Import-RedoTile $id $log
            $asset = Get-RedoNavAsset $id
            if (!(Test-Path -LiteralPath "$asset.meta" -PathType Leaf)) { throw "Unity nie utworzyło metadanych KNAV: $asset.meta" }
            Render-RedoTile $id 'after' $log
        }
        New-Item -ItemType File -Path "$prefix.done" | Out-Null
        Update-RedoProgress $Plan $id 'done'
    }
    catch {
        if (!(Test-Path -LiteralPath "$prefix.done")) { Update-RedoProgress $Plan $id 'failed' $_.Exception.Message }
        throw
    }
}

function Invoke-RedoLane($Plan, [int]$Number) {
    Assert-Prepared $Plan
    if (!(Test-Path -LiteralPath $python -PathType Leaf)) { throw "Brak $python." }
    $guard = Enter-RedoLock "$run/lane-$Number.lock"
    Push-Location -LiteralPath (Get-LaneRoot $Number)
    try {
        $env:KAMION_REDO_WGPY = $python
        $env:PYTHONPATH = (Get-Location).Path
        $env:PYTHONIOENCODING = 'utf-8'
        $env:KAMION_OFFLINE = '1'
        $env:KAMION_ARTIFACTS_DIR = $run
        $owner = Get-LaneName $Number
        foreach ($row in $Plan.rows | Where-Object lane -EQ $Number) {
            Invoke-RedoTile $Plan $row $owner
        }
        Update-RedoProgress $Plan
    }
    finally {
        Pop-Location
        $guard.Dispose()
    }
}

function Get-RedoPublishFiles([string]$Root) {
    $files = @{}
    if (Test-Path -LiteralPath $Root) {
        Assert-PlainDirectory $Root
        foreach ($item in Get-ChildItem -LiteralPath $Root -Recurse -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Pliki kafla nie mogą zawierać dowiązań: $($item.FullName)"
            }
            if (!$item.PSIsContainer) {
                $relative = [IO.Path]::GetRelativePath($Root, $item.FullName).Replace('\', '/')
                $files.Add($relative, $item)
            }
        }
    }
    return $files
}

function Test-RedoManagedExport([string]$Path) {
    $Path -match '^world/(?:chunk_-?\d+_-?\d+(?:\.low)?\.glb|instances_-?\d+_-?\d+\.json|far_field(?:\.low)?\.glb)\z'
}

function Get-RedoRetiredExports([string]$Tile) {
    $retired = @{}
    $path = "$run/publish-retired/$Tile.json"
    if (Test-Path -LiteralPath $path) {
        $entries = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -NoEnumerate
        if ($entries -isnot [array]) { throw "Oczekiwano tablicy ścieżek w $path." }
        foreach ($entry in $entries) {
            if ($entry -isnot [string] -or !(Test-RedoManagedExport $entry) -or $retired.ContainsKey($entry)) {
                throw "Nieprawidłowa lub powtórzona ścieżka wycofania w ${path}: $entry"
            }
            $retired.Add($entry, $true)
        }
    }
    return $retired
}

function Add-RedoManifestExport($Exports, $Entry, [string]$Tile, [string]$Relative) {
    $expected = "Data/raw/derived/$Tile/$Relative"
    if ($Entry -isnot [Collections.IDictionary] -or $Entry.file -cne $expected -or
        $Entry.sha256 -isnot [string] -or $Entry.sha256 -notmatch '^[0-9a-f]{64}\z' -or
        $Exports.ContainsKey($Relative) -or
        ($Entry.Contains('bytes') -and ($Entry.bytes -isnot [long] -or $Entry.bytes -le 0))) {
        throw "Nieprawidłowy lub powtórzony wpis eksportu w manifeście: $expected"
    }
    $Exports.Add($Relative, $Entry)
}

function Get-RedoManifestExports([string]$LaneRoot, [string]$Tile, $Retired) {
    $path = "$LaneRoot/Data/Regions/$Tile/generated/world_manifest.json"
    $doc = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -AsHashtable
    if ($doc.schema -cne 'truck-sim-pl/world-manifest/1' -or $doc.region -cne $Tile -or
        $doc.chunks -isnot [array]) {
        throw "Nieprawidłowy manifest eksportu: $path"
    }
    $exports = @{}
    foreach ($chunk in $doc.chunks) {
        $id = $chunk.id
        if ($id -isnot [string] -or $id -cnotmatch '^-?\d+_-?\d+\z') {
            throw "Nieprawidłowy identyfikator chunka w ${path}: $id"
        }
        Add-RedoManifestExport $exports $chunk $Tile "world/chunk_$id.glb"
        Add-RedoManifestExport $exports $chunk.low $Tile "world/chunk_$id.low.glb"
        Add-RedoManifestExport $exports $chunk.instances $Tile "world/instances_$id.json"
    }
    if (!$exports.ContainsKey('world/chunk_0_0.glb')) { throw "Brak chunka 0_0 w manifeście: $path" }
    foreach ($tier in 'High', 'Low') {
        $name = if ($tier -eq 'High') { 'world/far_field.glb' } else { 'world/far_field.low.glb' }
        $entry = $doc.far_field.$tier
        if ($null -eq $entry -and $Retired.ContainsKey($name)) { continue }
        Add-RedoManifestExport $exports $entry $Tile $name
    }
    return $exports
}

function Get-RedoPublishInventory([string]$LaneRoot, [string]$Tile, [string]$Destination) {
    $origin = "$LaneRoot/Data/raw/derived/$Tile"
    $retired = Get-RedoRetiredExports $Tile
    $exports = Get-RedoManifestExports $LaneRoot $Tile $retired
    $sourceFiles = Get-RedoPublishFiles $origin
    foreach ($name in $exports.Keys) {
        if ($retired.ContainsKey($name)) { throw "Eksport nadal zadeklarowany w manifeście: $name" }
        if (!$sourceFiles.ContainsKey($name)) { throw "Brak pliku eksportu wskazanego przez manifest: $origin/$name" }
    }
    $inventory = @{}
    foreach ($name in $sourceFiles.Keys) {
        $file = $sourceFiles[$name]
        $entry = $exports[$name]
        if ((Test-RedoManagedExport $name) -and !$entry) {
            throw "Zarządzany plik źródłowy poza manifestem: $($file.FullName)"
        }
        $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        if ($entry -and ($hash -ne $entry.sha256 -or $file.Length -eq 0 -or
                ($entry.Contains('bytes') -and $file.Length -ne $entry.bytes))) {
            throw "Rozbieżność zawartości eksportu z manifestem (SHA-256 lub rozmiar): $($file.FullName)"
        }
        $inventory.Add($name, @{ sha256=$hash; bytes=$file.Length })
    }
    $preserve = @{}
    $destinationFiles = Get-RedoPublishFiles $Destination
    foreach ($name in $destinationFiles.Keys) {
        if ($inventory.ContainsKey($name) -or $retired.ContainsKey($name)) { continue }
        $file = $destinationFiles[$name]
        if (Test-RedoManagedExport $name) {
            throw "Zarządzany plik tylko w celu, bez jawnego wycofania: $($file.FullName)"
        }
        $preserve.Add($name, $file.FullName)
        $inventory.Add($name, @{
            sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash; bytes=$file.Length
        })
    }
    @{ origin=$origin; files=$inventory; preserve=$preserve }
}

function Assert-RedoPublishCopy([string]$Root, $Expected) {
    $actual = Get-RedoPublishFiles $Root
    foreach ($name in $actual.Keys) {
        if (!$Expected.ContainsKey($name)) { throw "Nadmiarowy plik kopii publikacji: $Root/$name" }
    }
    foreach ($name in $Expected.Keys) {
        $item = $actual[$name]
        $entry = $Expected[$name]
        if (!$item -or $item.Length -ne $entry.bytes -or
            (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash -ne $entry.sha256) {
            throw "Rozbieżność kopii publikacji (brak pliku, rozmiar lub SHA-256): $Root/$name"
        }
    }
}

function Clear-RedoPublishScratch([string]$Transaction, [ValidateSet('stage','previous')][string]$Name) {
    $path = [IO.Path]::GetFullPath([IO.Path]::Combine($Transaction, $Name))
    if ([IO.Path]::GetDirectoryName($path) -ne [IO.Path]::GetFullPath($Transaction)) {
        throw "Katalog roboczy poza transakcją publikacji: $path"
    }
    if (Test-Path -LiteralPath $path) {
        # Check the directory and descendants before removing runner-owned copies.
        $null = Get-RedoPublishFiles $path
        Remove-Item -LiteralPath $path -Recurse -Force
    }
}

function Repair-RedoPublication([string]$Transaction, [string]$Destination, [bool]$Published) {
    if (!(Test-Path -LiteralPath $Transaction)) { return }
    Assert-PlainDirectory $Transaction
    $previous = "$Transaction/previous"
    if (!$Published -and (Test-Path -LiteralPath $previous)) {
        Assert-PlainDirectory $previous
        if (Test-Path -LiteralPath $Destination) {
            Assert-PlainDirectory $Destination
            [IO.Directory]::Move($Destination, "$Transaction/stage")
        }
        [IO.Directory]::Move($previous, $Destination)
    }
    Clear-RedoPublishScratch $Transaction 'stage'
    if ($Published) { Clear-RedoPublishScratch $Transaction 'previous' }
    [IO.Directory]::Delete($Transaction)
}

function Copy-RedoPublication($Inventory, [string]$Transaction, [string]$Destination, [string]$Tile) {
    $stage = "$Transaction/stage"
    $prefix = "$run/tiles/$Tile"
    $installed = $false
    try {
        & robocopy $Inventory.origin $stage /E /MT:16 /XJ /R:2 /W:2 /IS /IT *>> "$run/logs/publish-$Tile.log"
        if ($LASTEXITCODE -ge 8) { throw "Błąd kopiowania $Tile (robocopy $LASTEXITCODE)." }
        foreach ($name in $Inventory.preserve.Keys) {
            $target = "$stage/$name"
            [IO.Directory]::CreateDirectory((Split-Path $target)) | Out-Null
            Copy-Item -LiteralPath $Inventory.preserve[$name] -Destination $target
        }
        Assert-RedoPublishCopy $stage $Inventory.files
        if (Test-Path -LiteralPath $Destination) {
            [IO.Directory]::Move($Destination, "$Transaction/previous")
        }
        # Both directories are on the destination volume. The rename installs the verified tree.
        [IO.Directory]::Move($stage, $Destination)
        $installed = $true
        New-Item -ItemType File -Path "$prefix.published" | Out-Null
    }
    catch {
        if ($installed -and !(Test-Path -LiteralPath "$prefix.published") -and
            !(Test-Path -LiteralPath "$Transaction/previous")) {
            [IO.Directory]::Move($Destination, $stage)
        }
        Repair-RedoPublication $Transaction $Destination (Test-Path -LiteralPath "$prefix.published")
        throw
    }
}

function Publish-RedoRun($Plan) {
    Assert-Prepared $Plan
    $guard = Enter-RedoLock "$mainRoot/artifacts/locks/redo-runner-publish.lock"
    try {
        $pending = @($Plan.rows | Where-Object { !(Test-Path -LiteralPath "$run/tiles/$($_.tile).done") })
        if ($pending.Count) { throw "Brak zakończonych kafli: $($pending.tile -join ', ')." }
        $mainDerived = "$mainRoot/Data/raw/derived"
        Assert-PlainDirectory $mainDerived
        $inventories = @{}
        $tileBytes = @{}
        $maxBytes = 0L
        foreach ($row in $Plan.rows) {
            $id = $row.tile
            if ($id -cnotmatch '^[a-z0-9]+(?:-[a-z0-9]+)*$') { throw "Nieprawidłowy identyfikator kafla: $id" }
            $destination = "$mainDerived/$id"
            $transaction = "$mainDerived/.redo-publish-$RunId.$id"
            $published = Test-Path -LiteralPath "$run/tiles/$id.published"
            if ($published -and (Test-Path -LiteralPath $transaction)) {
                Update-RedoProgress $Plan $id 'published'
            }
            Repair-RedoPublication $transaction $destination $published
            if ($published) { continue }
            $inventory = Get-RedoPublishInventory (Get-LaneRoot $row.lane) $id $destination
            $inventories.Add($id, $inventory)
            $tileBytes[$id] = [long]($inventory.files.Values | Measure-Object -Property { $_.bytes } -Sum).Sum
            if ($tileBytes[$id] -gt $maxBytes) { $maxBytes = $tileBytes[$id] }
        }
        Assert-Disk 'C' ($Plan.reserve_c_bytes + $maxBytes)
        foreach ($row in $Plan.rows) {
            $id = $row.tile
            if (!$inventories.ContainsKey($id)) { continue }
            $transaction = "$mainDerived/.redo-publish-$RunId.$id"
            New-Item -ItemType Directory -Path $transaction | Out-Null
            # Kafle są publikowane po kolei, a poprzednia wersja jest usuwana po znaczniku,
            # więc szczyt zajętości to rezerwa + kopia jednego kafla (lider s25, 05.12).
            Assert-Disk 'C' ($Plan.reserve_c_bytes + $tileBytes[$id])
            Copy-RedoPublication $inventories[$id] $transaction "$mainDerived/$id" $id
            Update-RedoProgress $Plan $id 'published'
            Repair-RedoPublication $transaction "$mainDerived/$id" $true
        }
    }
    finally { $guard.Dispose() }
}
