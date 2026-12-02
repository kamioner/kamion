# Wspólna kolejka fal regionalnych, ze wspólną blokadą dla cache i derived.
function Enter-RegionalWave {
    Initialize-WaveRuntime
    $folder = "$mainRoot/artifacts/locks"
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    try {
        $guard = [IO.File]::Open("$folder/regional-waves.lock", 'OpenOrCreate', 'ReadWrite', 'None')
    } catch [IO.IOException] {
        throw 'Dane współdzielone zajęte przez inną falę. Ponów po jej zakończeniu.'
    }
    $script:previousWaveOffline = $env:KAMION_OFFLINE
    $env:KAMION_OFFLINE = '1'
    $guard
}

function Exit-RegionalWave($Guard) {
    $env:KAMION_OFFLINE = $script:previousWaveOffline
    $Guard.Dispose()
}

function Assert-WaveDisk([string]$Phase, [string]$Id) {
    $derived = "$waveRoot/Data/raw/derived"
    $size = if ($Id) {
        [long](Get-ReimportTileBytes $waveRoot @($Id))[$Id] +
            (Get-ReimportTreeBytes "$derived/$Id")
    } else { 0L }
    # WORKING_VALUE dla zimnego cache, mozaiki i nowych kafli bez wcześniejszego pomiaru.
    $bytes = [long][math]::Max(2GB, $size)
    foreach ($path in @($waveRoot, (Get-Item -LiteralPath $derived).Target, $evidenceDir)) {
        if ($path) { Assert-ReimportSpace (Get-ReimportFreeBytes $path) $bytes "$Phase ($path)" }
    }
}

function Invoke-WavePreflight([string]$Action, [string[]]$Ids, [string[]]$Options = @()) {
    $result = & $python -m tools.worldgen.wave_preflight $Action $planDir @Options --tiles @Ids
    if ($LASTEXITCODE) { throw "Bramka ${Action}: $waveName" }
    $result
}

function Assert-WaveAnchors([switch]$SourcesOnly) {
    $options = @()
    if ($dependencyStages.Count) { $options += @('--stages') + $dependencyStages }
    if ($SourcesOnly) { $options += '--sources-only' }
    Invoke-WavePreflight 'dependencies' $anchors $options
}

function Assert-WaveInputs([string[]]$Ids, [switch]$SourcesOnly) {
    Assert-WaveAnchors -SourcesOnly:$SourcesOnly
    Invoke-WaveStep 'CC0 offline' $python @('art-source/world/materials/_src/cc0_fetch.py') "$evidenceDir/logs/inputs.log"
    Invoke-WavePreflight 'inputs' $Ids
}

function Assert-WaveTerrain([string[]]$Ids) {
    foreach ($id in $Ids) {
        $file = "$waveRoot/Data/Regions/$id/terrain.json"
        $terrain = Get-Content -LiteralPath $file -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
        if ($terrain.missing_samples -ne 0) {
            throw "NoData: $id (missing_samples=$($terrain.missing_samples)). Zobacz $file."
        }
        if ($terrain.nmt_gap_fill.areas | Where-Object { $_.in_road -and $_.samples -ne 1 }) {
            throw "Naprawa IDW w jezdni: $id. Zobacz $file."
        }
    }
}

function Get-WaveStamp([string]$Kind, [string[]]$Ids) {
    Invoke-WavePreflight 'stamp' $Ids @('--kind', $Kind)
}

function Set-WaveStamp([string]$File, [string]$Value) {
    Set-Content -LiteralPath "$File.tmp" -Value $Value
    [IO.File]::Move("$File.tmp", $File, $true)
}

function Test-WaveStamp([string]$File, [string]$Kind, [string[]]$Ids) {
    if (!(Test-Path -LiteralPath $File)) { return $false }
    try { (Get-Content -LiteralPath $File -Raw).Trim() -ceq (Get-WaveStamp $Kind $Ids) }
    catch { $false }
}

function Assert-WavePrepared([switch]$ResumeChain) {
    if (!(Test-WaveStamp "$stateDir/prepare.done" 'prepare' ($tiles + $anchors))) {
        throw 'Brak aktualnego prepare.done. Uruchom prepare z aktualnym planem i danymi.'
    }
    foreach ($id in $anchors) {
        if (!(Test-PreparedAnchor $id -ResumeChain:$ResumeChain)) { throw "Kotwica $id zmieniła się od prepare. Ponów prepare." }
    }
}

function Render-WaveTile([string]$Id, [string]$Phase, [string]$Neighbours = 'none') {
    Assert-WaveDisk "visual-qa $Phase" $Id
    $scene = "$(Get-WaveSceneName $Id)_High"
    $log = "$evidenceDir/logs/vqa-$Id.log"
    Invoke-WaveUnity $waveName $log {
        foreach ($light in 'clear','overcast') {
            $dest = "$evidenceDir/vqa/$Phase/$Id/$light"
            $start = [datetime]::UtcNow
            Invoke-WaveStep "VQA $Phase $Id $light" pwsh @('-File','scripts/visual-qa.ps1','-Scene',$scene,'-Pc',
                '-BuildTarget','Win64','-Tier','High','-Lighting',$light,'-Neighbours',$Neighbours,'-OutputDir',$dest) $log
            $pngs = @(Get-ChildItem -LiteralPath $dest -Filter '*.png' -ErrorAction Stop | Where-Object LastWriteTimeUtc -ge $start)
            if (!$pngs.Count) { throw "Brak świeżych PNG: $dest" }
            Set-WaveStamp "$dest/cameras.txt" (($pngs.Name | Sort-Object) -join "`n")
        }
    }
}

function Get-WaveSceneName([string]$Id) {
    if ($Id -ceq 'bialystok-industrial-c') { 'WorldC' } else { "World_$Id" }
}

function Test-WaveBaseline([string]$Id) {
    try {
        foreach ($light in 'clear','overcast') { $null = Get-WaveCameraSet $Id before $light }
        $true
    } catch { $false }
}

function Test-PreparedAnchor([string]$Id, [switch]$ResumeChain) {
    $base = "$stateDir/tiles/$Id"
    if (!(Test-WaveBaseline $Id) -or !(Test-Path -LiteralPath "$base.before-anchor")) { return $false }
    if (Test-Path -LiteralPath "$base.rebuilding-anchor") { return [bool]$ResumeChain }
    (Test-WaveStamp "$base.before-anchor" 'anchor' @($Id)) -or
        (Test-WaveStamp "$base.rebuilt-anchor" 'anchor' @($Id))
}

function Invoke-RegionalPrepare([switch]$CheckAnchorTerrain, [string[]]$UpdateTiles = @()) {
    $guard = Enter-RegionalWave
    try {
        if ($CheckAnchorTerrain) { Assert-WaveTerrain $anchors }
        Assert-WaveDisk 'prepare'
        $selected = if ($pilotTiles.Count) { $pilotTiles } else { $tiles + $UpdateTiles }
        foreach ($id in $anchors) {
            if (Test-Path -LiteralPath "$stateDir/tiles/$id.rebuilding-anchor") {
                throw "Przerwany zapis kotwicy $id. Wznów chain z zapisaną bazą."
            }
        }
        Assert-WaveInputs $selected
        $current = Test-WaveStamp "$stateDir/prepare.done" 'prepare' ($tiles + $anchors)
        foreach ($id in $anchors) {
            if ($current -and (Test-PreparedAnchor $id)) { continue }
            $source = Get-WaveStamp 'anchor' @($id)
            Assert-WaveDisk 'bazowy import' $id
            foreach ($file in "$stateDir/tiles/$id.before-anchor","$stateDir/tiles/$id.rebuilt-anchor") {
                if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
            }
            Import-Tile $id
            Render-WaveTile $id before
            if (!(Test-WaveBaseline $id)) { throw "Niekompletne kadry kotwicy: $id" }
            if ($source -cne (Get-WaveStamp 'anchor' @($id))) { throw "Zmiana źródła podczas zapisu bazy: $id" }
            Set-WaveStamp "$stateDir/tiles/$id.before-anchor" $source
        }
        Set-WaveStamp "$stateDir/prepare.done" (Get-WaveStamp 'prepare' ($tiles + $anchors))
    } finally { Exit-RegionalWave $guard }
}

function Get-WaveBaselineState([string]$Id) {
    if ($Id -in $anchors) {
        if (Test-WaveBaseline $Id) { return 'captured' }
        throw "Brak bazy kotwicy: $Id"
    }
    $file = "$stateDir/tiles/$Id.before"
    if (!(Test-Path -LiteralPath $file)) { return }
    $value = (Get-Content -LiteralPath $file -Raw).Trim()
    if ($value -ceq 'absent' -and $Id -in $tiles) { return $value }
    if ($value -ceq 'captured' -and (Test-WaveBaseline $Id)) { return $value }
    throw "Niekompletny dowód bazowy: $Id"
}

function Save-WaveBaseline([string]$Id) {
    if (Get-WaveBaselineState $Id) { return }
    if ((Test-Path -LiteralPath "$stateDir/tiles/$Id.world") -or
        (Test-Path -LiteralPath "$stateDir/tiles/$Id.done")) {
        throw "Brak pochodzenia bazy $Id po wcześniejszej generacji. Odzyskaj poprzednią scenę i dowody."
    }
    $scene = "$waveRoot/game/Assets/_Generated/World/$Id/$(Get-WaveSceneName $Id)_High.unity"
    $old = Get-Item -LiteralPath $scene -ErrorAction SilentlyContinue
    if ($null -eq $old -and $Id -in $tiles) {
        Write-Host "Brak starszej sceny High dla $Id. Odbiór obejmie kadry po imporcie."
        Set-WaveStamp "$stateDir/tiles/$Id.before" 'absent'
        return
    }
    if ($null -eq $old) {
        Invoke-WavePreflight 'dependencies' @($Id)
        Assert-WaveDisk 'bazowy import sąsiada' $Id
        Import-Tile $Id
    } elseif ($old.PSIsContainer -or $old.Length -eq 0) {
        throw "Uszkodzona starsza scena: $scene"
    }
    Render-WaveTile $Id before
    if (!(Test-WaveBaseline $Id)) { throw "Niekompletne kadry przed zmianą: $Id" }
    Set-WaveStamp "$stateDir/tiles/$Id.before" 'captured'
}

function Assert-RegionalTile([string]$Id) {
    Assert-TileScenes $Id "$waveRoot/game/Assets/_Generated/World/$Id"
    if (!(Test-WaveStamp "$stateDir/tiles/$Id.done" 'tile' @($Id))) {
        throw "Wejścia lub sceny $Id zmieniły się po imporcie. Wykonaj ponownie chain."
    }
}

function Invoke-RegionalChain([string[]]$Selected, [bool]$Expand, [switch]$CheckAnchorTerrain) {
    $guard = Enter-RegionalWave
    try {
        if ($CheckAnchorTerrain) { Assert-WaveTerrain $anchors }
        Assert-WaveDisk 'start kolejki'
        Assert-WavePrepared -ResumeChain
        # Prepare verified baseline GLBs. During a retry, an interrupted world write must be rebuilt from source.
        Assert-WaveInputs $Selected -SourcesOnly
        if ($Expand -and !(Test-WaveStamp "$stateDir/pilot.accepted" 'pilot' ($pilotTiles + $anchors))) {
            foreach ($id in $pilotTiles) {
                Assert-RegionalTile $id
                if (!(Get-WaveBaselineState $id)) { throw "Brak statusu bazy pilota: $id" }
            }
            Set-WaveStamp "$stateDir/pilot.accepted" (Get-WaveStamp 'pilot' ($pilotTiles + $anchors))
        }
        $existing = @((($anchors + @(Invoke-WavePreflight 'adjacent' $Selected)) |
            Where-Object { $_ -and $_ -notin $tiles } | Sort-Object -Unique))
        Invoke-WavePreflight 'dependencies' $existing @('--sources-only')
        Invoke-WavePreflight 'counties' $existing
        Invoke-WavePreflight 'restrictions' $existing
        $worlds = @($Selected + $existing | Sort-Object -Unique)
        foreach ($id in $worlds) { Save-WaveBaseline $id }
        Invoke-WavePreflight 'inputs' $Selected @('--write')
        # Zapis grafów i wysokości dla całej bieżącej fazy poprzedza pierwszą siatkę.
        foreach ($id in $Selected) {
            Assert-WaveDisk 'build_region' $id
            $log = "$evidenceDir/logs/build-$id.log"
            if ($id -in $anchors) {
                Set-WaveStamp "$stateDir/tiles/$id.rebuilding-anchor" 'pending'
            }
            Invoke-WithHeavySlot $waveName $log {
                Invoke-WaveStep 'build_region' $python @('tools/worldgen/build_region.py','--region',$id,'--offline-index') $log
            }
            $rdir = "$waveRoot/Data/Regions/$id"
            foreach ($product in 'terrain','ortho') {
                Copy-Item "$rdir/$product.json" "$evidenceDir/logs/$product-$id.json"
            }
            Assert-WaveTerrain $id
            $ortho = Get-Content "$rdir/ortho.json" -Raw | ConvertFrom-Json
            if ($null -eq $ortho.source_mask -or $ortho.source_mask.missing_pixels -ne 0) { throw "Maska ORTO: $id" }
        }
        Invoke-WavePreflight 'restrictions' $worlds @('--compare')
        # Sąsiedzi czytają te pliki podczas budowy szwu. Ustal wszystkie wejścia przed pierwszym GLB.
        foreach ($id in $worlds) {
            $log = "$evidenceDir/logs/build-$id.log"
            Invoke-WithHeavySlot $waveName $log {
                Invoke-WaveStep 'kontekst szwów' $python @('tools/worldgen/roads/build_world.py','--region',$id,'--context-only') $log
            }
        }
        foreach ($id in $worlds) {
            $base = "$stateDir/tiles/$id"
            $anchor = $id -in $anchors
            if (!(Test-Path -LiteralPath "$base.rebuilding-anchor") -and
                (Test-WaveStamp "$base.world" 'world' @($id))) { continue }
            Assert-WaveDisk 'build_world' $id
            $log = "$evidenceDir/logs/build-$id.log"
            if ($anchor) { Set-WaveStamp "$base.rebuilding-anchor" 'pending' }
            Invoke-WithHeavySlot $waveName $log {
                Invoke-WaveStep 'check-route' $python @('tools/worldgen/roads/build_world.py','--region',$id,'--check-route') $log
                Invoke-WaveStep 'build_world' $python @('-u','tools/worldgen/roads/build_world.py','--region',$id) $log
                Invoke-WaveStep 'export-route' $python @('scripts/export-route.py','--region',$id) $log
                Invoke-WaveStep 'KRTG i audyt OSM' $python @('tools/worldgen/navgraph/build_route_graph.py',
                    '--region',$id,'--strict-restrictions') $log
                Invoke-WaveNavMap $id $log
                Invoke-WaveFidelity $id $log
            }
            if ($anchor) {
                Invoke-WavePreflight 'dependencies' @($id)
                Set-WaveStamp "$base.rebuilt-anchor" (Get-WaveStamp 'anchor' @($id))
            }
            Set-WaveStamp "$base.world" (Get-WaveStamp 'world' @($id))
            if ($anchor) { Remove-Item -LiteralPath "$base.rebuilding-anchor" }
        }
        foreach ($id in $worlds) {
            $current = Test-WaveStamp "$stateDir/tiles/$id.done" 'tile' @($id)
            if (!$current) {
                Assert-WaveDisk 'import Low+High' $id
                Import-Tile $id
            }
            if (!$current) { Set-WaveStamp "$stateDir/tiles/$id.done" (Get-WaveStamp 'tile' @($id)) }
        }
        Set-WaveStamp "$stateDir/rebuilt.txt" ($worlds -join "`n")
    } finally { Exit-RegionalWave $guard }
}

function Invoke-RegionalReimport([string[]]$Selected) {
    $guard = Enter-RegionalWave
    try {
        Assert-WaveDisk 'reimport'
        Assert-WavePrepared
        Assert-WaveAnchors
        Invoke-WavePreflight 'restrictions' $Selected
        foreach ($id in $Selected) {
            if (!(Test-WaveStamp "$stateDir/tiles/$id.world" 'world' @($id))) { throw "Najpierw aktualny chain: $id" }
            Assert-WaveDisk 'reimport Low+High' $id
            Import-Tile $id
            Set-WaveStamp "$stateDir/tiles/$id.done" (Get-WaveStamp 'tile' @($id))
        }
    } finally { Exit-RegionalWave $guard }
}

function Get-WaveCameraSet([string]$Id, [string]$Phase, [string]$Light) {
    $folder = "$evidenceDir/vqa/$Phase/$Id/$Light"
    $names = @(Get-Content -LiteralPath "$folder/cameras.txt")
    if (!$names.Count) { throw "Pusty zestaw kamer: $folder" }
    foreach ($name in $names) {
        if ($name -cnotmatch '^[^/\\]+\.png$') { throw "Nieprawidłowa nazwa kadru: $name" }
        $file = Get-Item -LiteralPath "$folder/$name"
        if ($file.PSIsContainer -or $file.Length -eq 0) { throw "Pusty PNG: $file" }
    }
    $names
}

function Assert-WaveCameraPairs([string[]]$Ids) {
    foreach ($id in $Ids) {
        $baseline = Get-WaveBaselineState $id
        if (!$baseline) { throw "Brak statusu bazy: $id" }
        foreach ($light in 'clear','overcast') {
            $alone = @(Get-WaveCameraSet $id after-none $light)
            $with = @(Get-WaveCameraSet $id after-neighbours $light)
            $before = if ($baseline -ceq 'captured') { Get-WaveCameraSet $id before $light } else { $alone }
            if (($before -join ',') -cne ($alone -join ',') -or ($with -join ',') -cne ($alone -join ',')) {
                throw "Różne zestawy kamer przed/po lub z sąsiadem/bez: $id/$light."
            }
        }
    }
}

function Get-VisualStamp([string[]]$Ids, [string[]]$Resources) {
    $files = @($Resources) + @($Ids | ForEach-Object { "$stateDir/tiles/$_.done" })
    foreach ($id in $Ids) {
        $baseline = Get-WaveBaselineState $id
        $phases = @('after-none','after-neighbours')
        if ($baseline -ceq 'captured') { $phases = @('before') + $phases }
        $baselineFile = if ($id -in $anchors) { "$id.before-anchor" } else { "$id.before" }
        $files += "$stateDir/tiles/$baselineFile"
        foreach ($light in 'clear','overcast') {
            foreach ($phase in $phases) {
                $files += @(Get-WaveCameraSet $id $phase $light | ForEach-Object { "$evidenceDir/vqa/$phase/$id/$light/$_" })
            }
        }
    }
    ((Get-FileHash -LiteralPath $files).Hash -join "`n")
}

function Invoke-RegionalFinal([bool]$VisualAccepted, [string]$PlanTest) {
    $guard = Enter-RegionalWave
    try {
        Assert-WaveDisk 'final'
        Assert-WavePrepared
        Assert-WaveAnchors
        $worlds = @(Get-Content -LiteralPath "$stateDir/rebuilt.txt")
        if (@($tiles + $anchors | Where-Object { $_ -notin $worlds }).Count) { throw 'Najpierw wykonaj pełne chain.' }
        foreach ($id in $worlds) { Assert-RegionalTile $id }
        $log = "$evidenceDir/logs/final.log"
        $staging = "$stateDir/final"
        [IO.Directory]::CreateDirectory($staging) | Out-Null
        $streaming = "$waveRoot/game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming"
        $catalog = "$waveRoot/game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
        $catalogBytes = [IO.File]::ReadAllBytes($catalog)
        $accepted = (Get-Content -LiteralPath $catalog -Raw | ConvertFrom-Json).regions.stage
        $stages = @(($accepted + $dependencyStages + $stage) | Where-Object { $_ -gt 0 } | Sort-Object -Unique)
        $stagedLinks = "$staging/route_links.json"
        $stagedGraph = "$staging/tile_graph.json"
        Invoke-WaveStep 'linki tras' $python @('-m','tools.worldgen.streaming.route_links','--out',$stagedLinks) $log
        Invoke-WaveStep 'ciągłość korytarzy' $python (@('-m','tools.worldgen.wave_corridors','--links',$stagedLinks,'--stages') + $stages) $log
        Invoke-WaveStep 'graf kafli' $python @('-m','tools.worldgen.streaming.tile_graph','--out',$stagedGraph) $log
        Invoke-WaveStep 'szwy' $python @('-m','tools.worldgen.qa.seams','--tiles',($worlds -join ','),
            '--json',"$evidenceDir/seams.json",'--md',"$evidenceDir/seams.md") $log
        $report = Get-Content "$evidenceDir/seams.json" -Raw | ConvertFrom-Json
        if ($report.main.summary.fail_rows -ne 0) { throw "Niezaliczone szwy. Zobacz $evidenceDir/seams.md." }
        Invoke-WaveStep 'budżety' $python @('-m','pytest','-q','tests/gis/test_budget_0221.py',
            'tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py') $log
        if ($PlanTest) { Invoke-WaveStep 'plan GIS' $python @('-m','pytest','-q',$PlanTest) $log }
        $qaTiles = $worlds
        $graphTiles = (Get-Content -LiteralPath $stagedGraph -Raw | ConvertFrom-Json).tiles
        $resources = @($stagedLinks, $stagedGraph)
        $backup = @{}
        foreach ($file in $resources) {
            $dest = "$streaming/$(Split-Path -Leaf $file)"
            $backup[$dest] = [IO.File]::ReadAllBytes($dest)
        }
        $published = $false
        try {
            if ($VisualAccepted) {
                Assert-WaveCameraPairs $qaTiles
                $current = Get-VisualStamp $qaTiles $resources
                if (!(Test-Path "$stateDir/visual.checked") -or
                    (Get-Content "$stateDir/visual.checked" -Raw).Trim() -cne $current) {
                    throw 'Dowody wizualne są nieaktualne. Ponów final i obejrzyj PNG przed odbiorem.'
                }
            }
            foreach ($file in $resources) { Copy-Item -LiteralPath $file -Destination $streaming }
            if ($VisualAccepted) {
                Invoke-WaveStep 'publikacja katalogu' $python @("$package/catalog.py") $log
                Invoke-WaveStep 'kontrola katalogu' $python @('scripts/export-region-catalog.py','--check') $log
                $published = $true
            } else {
                foreach ($id in $qaTiles) {
                    $neighbours = @(@(($seams | Where-Object z -CEQ $id).do) + @(
                                    ($seams | Where-Object do -CEQ $id).z) | Where-Object { $_ } | Sort-Object -Unique)
                    if (!$neighbours.Count) {
                        $neighbours = @(($graphTiles | Where-Object id -CEQ $id).neighbors.id |
                            Where-Object { $_ -in $worlds } | Sort-Object -Unique)
                    }
                    if (!$neighbours.Count) { throw "Brak zaimportowanego sąsiada do pary visual-QA: $id" }
                    Render-WaveTile $id 'after-none'
                    Render-WaveTile $id 'after-neighbours' ($neighbours -join ',')
                }
                Assert-WaveCameraPairs $qaTiles
                $qaTiles | ForEach-Object {
                    [pscustomobject]@{ tile = $_; before = (Get-WaveBaselineState $_) }
                } | Export-Csv -LiteralPath "$evidenceDir/vqa/baselines.csv" -NoTypeInformation
                Set-WaveStamp "$stateDir/visual.checked" (Get-VisualStamp $qaTiles $resources)
                Write-Host "Sprawdź baselines.csv i obejrzyj PNG w $evidenceDir/vqa, potem wywołaj final -VisualAccepted."
            }
        } finally {
            if (!$published) {
                foreach ($dest in $backup.Keys) { [IO.File]::WriteAllBytes($dest, $backup[$dest]) }
                if ($VisualAccepted) { [IO.File]::WriteAllBytes($catalog, $catalogBytes) }
            }
        }
    } finally { Exit-RegionalWave $guard }
}
