$reimportDiskReserve = 40GB
$reimportSparsePaths = @('Data', 'art-source', 'game', 'scripts', 'tools', 'artifacts/regen-wave-18-s25')
# build_all.py i cc0_fetch.py mogą zapisywać do obu cache CC0, więc zostają prywatne.
$reimportPrivateInputs = @('Data/raw/cc0', 'art-source/world/cc0/_raw', 'art-source/truck/interior/export')
$reimportSharedInputs = @('Data/photos', 'art-source/world/megascans')

function Get-ReimportFreeBytes([string]$Path) {
    [IO.DriveInfo]::new([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($Path))).AvailableFreeSpace
}

function Split-ReimportLanes([string[]]$Tiles, [int]$Count) {
    $plan = [ordered]@{}
    $keys = @('A', 'B', 'C', 'D', 'E')[0..($Count - 1)]
    foreach ($key in $keys) { $plan[$key] = @() }
    for ($i = 0; $i -lt $Tiles.Count; $i++) {
        $plan[$keys[$i % $Count]] += $Tiles[$i]
    }
    $plan
}

function Get-ReimportTreeBytes([string]$Path) {
    if (Test-Path -LiteralPath $Path -PathType Container) {
        [long](Get-ChildItem -LiteralPath $Path -File -Recurse -Force | Measure-Object Length -Sum).Sum
    } else { 0L }
}

function Get-ReimportTileBytes([string]$Root, [string[]]$Tiles) {
    $sizes = @{}
    foreach ($tile in $Tiles) {
        $derived = "$Root/Data/raw/derived/$tile"
        $world = Get-ReimportTreeBytes "$derived/world"
        $output = Get-ReimportTreeBytes "$Root/game/Assets/_Generated/World/$tile"
        # WORKING_VALUE na zasoby Unity, ich cache i pliki tymczasowe.
        $sizes[$tile] = [math]::Max(3 * $world, 2 * $output) +
            (Get-ReimportTreeBytes "$derived/textures") + (Get-ReimportTreeBytes "$derived/props")
    }
    $sizes
}

function New-ReimportPlan([string[]]$Tiles, [hashtable]$TileBytes, [long]$FreeBytes, [int]$RequestedLanes,
                         [long]$StageBytes = 0, [scriptblock]$FindWorkers) {
    # WORKING_VALUE na checkout, wspólne zasoby, PBR i pusty projekt po imporcie.
    $baseBytes = 12GB
    $candidates = if ($RequestedLanes) { @($RequestedLanes) } else { 5..1 }
    foreach ($count in $candidates) {
        $queues = Split-ReimportLanes $Tiles $count
        $queueBytes = @{}
        foreach ($key in $queues.Keys) {
            $bytes = $baseBytes
            foreach ($tile in $queues[$key]) { $bytes += $TileBytes[$tile] }
            $queueBytes[$key] = [long]([math]::Ceiling($bytes / 1GB) * 1GB)
        }
        $workerBytes = [long]($queueBytes.Values | Measure-Object -Maximum).Maximum
        $jobs = @(if ($FindWorkers) { & $FindWorkers $queues $workerBytes })
        $prepared = [long]($jobs | Measure-Object PresentBytes -Sum).Sum
        $required = $workerBytes * $count - $prepared + $StageBytes + $reimportDiskReserve
        $plan = [pscustomobject]@{
            Queues = $queues; QueueBytes = $queueBytes; WorkerBytes = $workerBytes; RequiredBytes = $required
            PreparedBytes = $prepared; StageBytes = $StageBytes; Jobs = $jobs
        }
        if ($FreeBytes -ge $required) { break }
    }
    $plan
}

function Assert-ReimportSpace([long]$FreeBytes, [long]$WriteBytes, [string]$Phase) {
    $required = $WriteBytes + $reimportDiskReserve
    if ($FreeBytes -lt $required) {
        throw ('Za mało miejsca ({0}). Wolne {1:N2} GiB, potrzeba {2:N2} GiB ({3:N2} GiB na zapis i 40 GiB zapasu). Zwolnij miejsce i ponów polecenie.' -f
            $Phase, ($FreeBytes / 1GB), ($required / 1GB), ($WriteBytes / 1GB))
    }
}

function Test-ReimportCheckout([string]$Root, [string]$Worker, [string]$Revision) {
    $item = Get-Item -LiteralPath $Worker -Force -ErrorAction SilentlyContinue
    if (-not $item) { return $false }
    if (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Checkout importera musi być zwykłym katalogiem: $Worker"
    }
    $common = git -C $Root rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE) { throw "Nie można ustalić repozytorium: $Root" }
    $actual = @(git -C $Worker rev-parse --path-format=absolute --show-toplevel HEAD --git-common-dir 2>$null)
    if ($LASTEXITCODE -or $actual.Count -ne 3 -or
        [IO.Path]::GetFullPath($actual[0]) -ne $Worker -or $actual[1] -cne $Revision -or
        [IO.Path]::GetFullPath($actual[2]) -ne [IO.Path]::GetFullPath($common) -or
        -not (Test-Path -LiteralPath "$Worker/game/ProjectSettings/ProjectVersion.txt" -PathType Leaf)) {
        throw "Nieprawidłowa rewizja lub checkout importera: $Worker"
    }
    Assert-UnityClosed "$Worker/game"
    return $true
}

function Get-ReimportCheckoutBytes([string]$Root, [string]$Worker, [string]$Revision, [long]$WorkerBytes) {
    if (-not (Test-ReimportCheckout $Root $Worker $Revision)) { return 0L }
    [math]::Min($WorkerBytes, (Get-ReimportTreeBytes $Worker))
}

function Initialize-ReimportCheckout([string]$Root, [string]$Worker, [string]$Revision) {
    if (Test-ReimportCheckout $Root $Worker $Revision) { return }
    git -C $Root worktree add --detach --no-checkout $Worker $Revision | Out-Host
    if ($LASTEXITCODE) { throw "Nie udało się utworzyć $Worker." }
    try {
        git -C $Worker sparse-checkout set --cone @reimportSparsePaths | Out-Host
        if ($LASTEXITCODE) { throw "Nie udało się ustawić sparse-checkout w $Worker." }
        git -C $Worker reset --hard $Revision | Out-Host
        if ($LASTEXITCODE) { throw "Nie udało się pobrać plików do $Worker." }
    }
    catch {
        # Tu jeszcze nie ma junctionów, a ścieżkę utworzyło powyższe polecenie git.
        git -C $Root worktree remove --force $Worker | Out-Host
        throw
    }
    if (-not (Test-ReimportCheckout $Root $Worker $Revision)) {
        throw "Nieprawidłowa rewizja lub checkout importera: $Worker"
    }
}

function Set-ReimportJunction([string]$Source, [string]$Destination) {
    $sourceItem = Get-Item -LiteralPath $Source -Force -ErrorAction SilentlyContinue
    if (-not $sourceItem) { return }
    if (-not $sourceItem.PSIsContainer) { throw "Wejście junctiona musi być katalogiem: $Source" }
    $target = if ($sourceItem.LinkType -eq 'Junction') { $sourceItem.Target } else { $sourceItem.FullName }
    $current = Get-Item -LiteralPath $Destination -Force -ErrorAction SilentlyContinue
    if ($current) {
        if ($current.LinkType -ne 'Junction' -or $current.Target -ne $target) {
            throw "Oczekiwano junctiona $Destination -> $target."
        }
        return
    }
    New-Item -ItemType Directory -Path (Split-Path -Parent $Destination) -Force | Out-Null
    New-Item -ItemType Junction -Path $Destination -Target $target | Out-Null
}

function Copy-ReimportCommonAssets([string]$Source, [string]$Destination) {
    New-Item -ItemType Directory -Path $Destination -Force | Out-Null
    foreach ($item in Get-ChildItem -LiteralPath $Source -Force) {
        if ($item.Name -eq 'World') { continue }
        if ($item.PSIsContainer) {
            Copy-WaveTree $item.FullName (Join-Path $Destination $item.Name) | Out-Host
        } else {
            Copy-Item -LiteralPath $item.FullName -Destination $Destination -Force
        }
    }
    if (Test-Path -LiteralPath "$Source.meta") {
        Copy-Item -LiteralPath "$Source.meta" -Destination "$Destination.meta" -Force
    }
}

function Remove-ReimportCheckout([string]$Root, $Job, [string]$Revision) {
    $parent = Split-Path -Parent $Root
    if ($Job.Key -cnotmatch '^[A-E]$' -or $Job.Seed -cnotmatch '^[A-F0-9]{64}$') {
        throw 'Nieprawidłowy identyfikator checkoutu importera.'
    }
    $expected = Join-Path $parent "w18-$($Revision.Substring(0, 8))-$($Job.Key)-$($Job.Seed.Substring(0, 12))"
    $worker = Get-Item -LiteralPath $Job.Worker -Force
    if ($worker.FullName -ne $expected -or ($worker.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Odmowa usunięcia checkoutu: $($Job.Worker)"
    }
    $actual = @(git -C $worker.FullName rev-parse --show-toplevel HEAD)
    if ($LASTEXITCODE -or $actual.Count -ne 2 -or
        [IO.Path]::GetFullPath($actual[0]) -ne $expected -or $actual[1] -ne $Revision) {
        throw "Odmowa usunięcia checkoutu o innej rewizji: $expected"
    }
    Assert-UnityClosed "$expected/game"
    # Get-ChildItem nie schodzi w zagnieżdżone junctiony bez -FollowSymlink.
    $links = @(Get-ChildItem -LiteralPath $expected -Recurse -Force -Attributes ReparsePoint)
    foreach ($link in $links) {
        if ($link.LinkType -ne 'Junction') { throw "Nierozpoznany punkt ponownej analizy: $($link.FullName)" }
    }
    foreach ($link in $links) { [IO.Directory]::Delete($link.FullName, $false) }
    git -C $Root worktree remove --force $expected | Out-Host
    if ($LASTEXITCODE) { throw "Nie udało się usunąć checkoutu $expected." }
}
