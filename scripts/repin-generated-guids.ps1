<#
.SYNOPSIS
  Re-pin the GUIDs of the generated art prefabs (D84) in a checkout's Assets/_Generated, as text, before Unity opens it.
.DESCRIPTION
  Assets/_Generated is outside git. DrivingLab.unity (git) and the generated world scenes reference the TRAKT tractor and
  the curtainsider trailer by fixed GUIDs (DrivingVehiclePrefabs.TractorGuid / TrailerGuid). A checkout whose prefab was
  first built before the pin got a random GUID; DrivingVehiclePrefabs.PinGuid fixes it only when the asset builder runs
  again, and EnsureBuilt skips an existing prefab - so a stale .meta (main had cac16030... for the trailer, 18.11) was
  copied into every new agent worktree by new-agent-worktree.ps1 and failed ArtPrefabs_HavePinnedGuids there.
  This script rewrites references to the old GUID in generated scenes (*.unity under Assets/_Generated/World), then
  updates the prefab .meta. If a write fails, fix the reported file and rerun while the old GUID is still in the .meta.
  If an older run already wrote the pinned .meta before failing, use a backup of that checkout's old .meta and scenes
  or have Unity rebuild the affected scenes. An already pinned .meta no longer identifies the old GUID.
  Run it only while no Unity has the project open (the AssetDatabase would keep the old GUID until the next refresh).
  GUIDs and paths are read from the C# sources,
  the single place they are defined. Exit 0 = all pinned (or nothing to pin), 1 = error.
.EXAMPLE
  pwsh scripts/repin-generated-guids.ps1 -Root .claude/worktrees/my-agent
#>
param(
    # Checkout root (repo root containing game/). Default: this repo.
    [string]$Root = (Split-Path -Parent $PSScriptRoot)
)
$ErrorActionPreference = 'Stop'
$game = Join-Path $Root 'game'
$setup = Join-Path $game 'Assets/_Project/Editor/Setup'
$src = Get-Content -Raw (Join-Path $setup 'DrivingVehiclePrefabs.cs')

function ConstOf([string]$text, [string]$name) {
    $m = [regex]::Match($text, "const string $name\s*=\s*`"([^`"]+)`"")
    if (-not $m.Success) { throw "const $name not found" }
    $m.Groups[1].Value
}
function PrefabPathOf([string]$file) {
    $t = Get-Content -Raw (Join-Path $setup $file)
    $root = ConstOf $t 'Root'
    $m = [regex]::Match($t, 'const string PrefabPath\s*=\s*Root\s*\+\s*"([^"]+)"')
    if (-not $m.Success) { throw "PrefabPath not found in $file" }
    $root + $m.Groups[1].Value
}

function Replace-TextFile([string]$path, [string]$text) {
    # Stage beside the destination so a failed write cannot truncate the original.
    $staged = Join-Path (Split-Path -Parent $path) ('.repin-' + [guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::WriteAllText($staged, $text)
        [IO.File]::Replace($staged, $path, [NullString]::Value)
    }
    catch {
        throw "Cannot update '$path': $($_.Exception.Message)"
    }
    finally {
        [IO.File]::Delete($staged)
    }
}

$pins = @(
    @{ Path = (PrefabPathOf 'TruckAssetBuilder.cs'); Guid = (ConstOf $src 'TractorGuid') },
    @{ Path = (PrefabPathOf 'TrailerAssetBuilder.cs'); Guid = (ConstOf $src 'TrailerGuid') }
)
$sceneRoot = Join-Path $game 'Assets/_Generated/World'
foreach ($p in $pins) {
    $prefab = Join-Path $game $p.Path
    $meta = $prefab + '.meta'
    if (-not (Test-Path -LiteralPath $prefab -PathType Leaf) -or -not (Test-Path -LiteralPath $meta -PathType Leaf)) {
        "skip (not built): $($p.Path)"
        continue
    }
    $text = [IO.File]::ReadAllText($meta)
    $m = [regex]::Match($text, '(?m)^guid: ([0-9a-f]{32})\s*$')
    if (-not $m.Success) { throw "no guid line in $meta" }
    $old = $m.Groups[1].Value
    if ($old -eq $p.Guid) { "ok $($p.Path) $old"; continue }
    $scenes = 0
    if (Test-Path -LiteralPath $sceneRoot -PathType Container) {
        foreach ($f in Get-ChildItem -LiteralPath $sceneRoot -Recurse -Filter *.unity -File | Sort-Object FullName) {
            $t = [IO.File]::ReadAllText($f.FullName)
            if (-not $t.Contains("guid: $old")) { continue }
            Replace-TextFile $f.FullName ($t.Replace("guid: $old", "guid: $($p.Guid)"))
            $scenes++
        }
    }
    # Keep the old GUID available until every scene has been saved. A retry skips scenes already updated.
    $newMeta = $text.Substring(0, $m.Groups[1].Index) + $p.Guid + $text.Substring($m.Groups[1].Index + 32)
    Replace-TextFile $meta $newMeta
    "re-pinned $($p.Path): $old -> $($p.Guid) ($scenes generated scenes rewritten)"
}
