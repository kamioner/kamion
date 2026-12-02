$ErrorActionPreference = 'Stop'
$sourceRoot = (Resolve-Path "$PSScriptRoot/../..").Path
$gitCommon = git -C $sourceRoot rev-parse --path-format=absolute --git-common-dir
if ($LASTEXITCODE) { throw 'Brak katalogu wspólnego Git.' }
$mainRoot = Split-Path $gitCommon
$runnerDir = "$mainRoot/artifacts/lead-s25/redo-runner"
$runner = "$runnerDir/redo-runner.ps1"
$Queue = "$sourceRoot/artifacts/lead-s25/redo-runner/queue-build12.csv"
$revision = 'ae1289b728ad7776bc898747f1f7cbc30c76ddac'
$ReserveCGiB = 40
$ReserveEGiB = 40
$GrowthPerLaneGiB = 12
$Tiles = @()
. "$runnerDir/plan.ps1"
. "$runnerDir/runtime.ps1"

$cpu = Get-CimInstance Win32_Processor
$os = Get-CimInstance Win32_OperatingSystem
$copyPaths = 'Data/raw/cc0','art-source/world/cc0/_raw','art-source/world/megascans',
    'game/Assets/_Generated','art-source/truck/interior/export','game/Library','Data/raw/derived'
Assert-PlainDirectory "$mainRoot/Data/raw/derived"
$copySizes = [ordered]@{}
foreach ($path in $copyPaths) { $copySizes[$path] = Get-TreeBytes "$mainRoot/$path" }
$copyBytes = ($copySizes.Values | Measure-Object -Sum).Sum
$rows = @(Import-Csv -LiteralPath $Queue)
$seams = @{}
Import-Csv -LiteralPath "$PSScriptRoot/odciski.csv" | ForEach-Object {
    $seams[$_.tile] = $_.seam_neighbours -split ';'
}
$publishBytes = ($rows | ForEach-Object { Get-TreeBytes "$mainRoot/Data/raw/derived/$($_.tile)" } |
    Measure-Object -Sum).Sum
$summary = [ordered]@{
    revision = $revision
    head = (git -C $sourceRoot rev-parse HEAD)
    main_ref = (git -C $sourceRoot rev-parse refs/heads/main)
    cpu = $cpu.Name
    cores = $cpu.NumberOfCores
    threads = $cpu.NumberOfLogicalProcessors
    ram_total_bytes = $os.TotalVisibleMemorySize * 1KB
    ram_free_bytes = $os.FreePhysicalMemory * 1KB
    copy_sizes_bytes = $copySizes
    copy_per_lane_bytes = $copyBytes
    publish_bytes = $publishBytes
    nmt_asc = Get-MonkiAscSource
    requested_run_path_exists = Test-Path -LiteralPath "$mainRoot/artifacts/codex-redo-runner-s25/runs/build12-redo"
    requested_lane_paths_exist = @(1..4 | ForEach-Object { "E:/kamion-wt/redo-build12-redo-$_" } |
        Where-Object { Test-Path -LiteralPath $_ })
    requested_lane_branches = @(git -C $sourceRoot for-each-ref --format='%(refname:short)' 'refs/heads/redo-build12-redo-*')
    plans = @()
}
$summary.invalid_turn_restrictions = @(foreach ($entry in $rows) {
    $path = "$sourceRoot/Data/Regions/$($entry.tile)/turn_restrictions.json"
    try {
        $doc = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        if ($doc.schema -cne 'truck-sim-pl/turn-restrictions/1' -or $doc.restrictions -isnot [array]) { $entry.tile }
    } catch { $entry.tile }
})
$summary.nmt_inputs = @(foreach ($id in 'gugik-nmt-2022-monki','gugik-nmt-2025-monki-gap-fill','wave-offline-nmt-dk65-grajewo-01') {
    $files = (Get-Content -LiteralPath "$sourceRoot/Data/SourceManifests/$id.json" -Raw | ConvertFrom-Json).files
    foreach ($file in $files) {
        $path = if ($file.local_path -like 'Data/raw/nmt-monki-2025/*') { $summary.nmt_asc }
            else { "$mainRoot/$($file.local_path)" }
        $item = Get-Item -LiteralPath $path -ErrorAction SilentlyContinue
        $matchesPin = $item -and $item.Length -eq $file.size_bytes -and
            (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -eq $file.sha256
        [ordered]@{ manifest = $id; path = $file.local_path; matches_pin = [bool]$matchesPin }
    }
})
$summary.missing_baseline_scenes = @(foreach ($entry in $rows) {
    $id = $entry.tile
    $scene = Get-RedoScene $id
    $folder = "$mainRoot/game/Assets/_Generated/World/$id"
    $paths = @("$folder.meta", "$folder/Instances.asset", "$folder/Instances.asset.meta")
    $paths += foreach ($suffix in '', '_Tile', '_High', '_High_Tile') {
        "$folder/$scene$suffix.unity"
        "$folder/$scene$suffix.unity.meta"
    }
    if (@($paths | Where-Object { !(Test-Path -LiteralPath $_ -PathType Leaf) }).Count) { $id }
})

foreach ($Lanes in 3, 4) {
    $RunId = "build12-redo-dry-n$Lanes"
    $run = "$mainRoot/artifacts/codex-redo-runner-s25/runs/$RunId"
    $laneDirs = @(1..$Lanes | ForEach-Object { Get-LaneRoot $_ })
    $checkPaths = @($run) + $laneDirs
    if (@($checkPaths | Where-Object { Test-Path -LiteralPath $_ }).Count) {
        throw "Identyfikator dry-run jest zajęty: $RunId"
    }
    $dry = @(& $runner -Action Prepare -WhatIf -Base $revision -RunId $RunId -Lanes $Lanes -Queue $Queue)
    $dry | Export-Csv -LiteralPath "$PSScriptRoot/whatif-n$Lanes.csv"
    if (@($checkPaths | Where-Object { Test-Path -LiteralPath $_ }).Count) {
        throw "Dry-run utworzył katalog: $RunId"
    }
    $checked = [ordered]@{
        lanes = $Lanes
        rows = $dry.Count
        lane_counts = @($dry | Group-Object lane | Sort-Object Name | ForEach-Object Count)
        serial_seconds = ($dry | Measure-Object estimate_seconds -Sum).Sum
        makespan_seconds = ($dry | Measure-Object end_seconds -Maximum).Maximum
        input_error = $null
        disk_errors = @()
        disks = @()
    }
    if ($dry.Count -ne $rows.Count -or $dry[0].tile -cne 'monki') { throw 'Niezgodna kolejka dry-run.' }
    $byTile = @{}
    $checked.seam_dependencies = 0
    foreach ($row in $dry) {
        $waits = $row.wait_for -split ','
        foreach ($dep in $waits | Where-Object { $_ }) {
            if (!$byTile.ContainsKey($dep) -or $byTile[$dep].end_seconds -gt $row.start_seconds) {
                throw "Niezgodna zależność $dep -> $($row.tile)."
            }
        }
        foreach ($dep in $seams[$row.tile] | Where-Object { $_ -and $byTile.ContainsKey($_) }) {
            if ($dep -notin $waits) { throw "Pominięty szew $dep -> $($row.tile)." }
            $checked.seam_dependencies++
        }
        $byTile[$row.tile] = $row
    }
    try { Assert-RedoInputs ([pscustomobject]@{ revision = $revision; rows = $dry }) }
    catch { $checked.input_error = $_.Exception.Message }
    $required = @{ C = $ReserveCGiB * 1GB + $publishBytes
                   E = $ReserveEGiB * 1GB + $Lanes * ($copyBytes + $GrowthPerLaneGiB * 1GB) }
    foreach ($drive in 'C', 'E') {
        $checked.disks += [ordered]@{ drive = $drive
            free_bytes = [IO.DriveInfo]::new($drive).AvailableFreeSpace
            required_bytes = $required[$drive] }
        try { Assert-Disk $drive $required[$drive] }
        catch { $checked.disk_errors += $_.Exception.Message }
    }
    $summary.plans += $checked
}
$json = $summary | ConvertTo-Json -Depth 7
$json | Set-Content -LiteralPath "$PSScriptRoot/preflight.json"
$json
