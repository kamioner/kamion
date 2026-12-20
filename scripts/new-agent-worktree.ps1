<#
.SYNOPSIS
  Create an agent worktree from main with the standard data layout (AGENT-RULES):
  copies of Data/raw/cc0, art-source/world/cc0/_raw, art-source/world/megascans, game/Assets/_Generated,
  game/Library, generated world material PNGs and artifacts/sbs-gate3/rectified;
  junctions Data/raw/{derived,gugik,osm,refs,mapillary,fab,nmt-grajewo-2025,gugik-wave21} -> main.
  Data/raw/derived is a junction (D43, 16.11): a world built in the worktree lands in main and is not lost when the
  worktree is removed; -CopyDerived restores the old private copy (then copy derived/<region> back to main before
  removal: robocopy <wt>\Data\raw\derived\<region> <main>\Data\raw\derived\<region> /E /MT:16).
  -Drive E (or KAMION_WT_DRIVE=E) stores the worktree in E:\kamion-wt\<Name> and exposes it
  under .claude/worktrees/<Name> via a junction. Remove it with scripts/cli-jobs/rmwt.ps1.
.EXAMPLE
  pwsh scripts/new-agent-worktree.ps1 -Name g3b-r2
#>
param(
    [Parameter(Mandatory, ParameterSetName="Create")][string]$Name,
    [Parameter(Mandatory, ParameterSetName="Load")][switch]$FunctionsOnly,
    [string]$Base = 'main',
    [switch]$NoLibrary,
    # Private copy of Data/raw/derived instead of the junction (parallel world builds of the same region in two
    # worktrees would otherwise overwrite each other in main).
    [switch]$CopyDerived,
    [string]$Drive = $(if ($env:KAMION_WT_DRIVE) { $env:KAMION_WT_DRIVE } else { $m = @("C","D") | Sort-Object { (Get-PSDrive $_).Free } -Descending | Select-Object -First 1; if ($m -eq "C") { "" } else { $m } })
)
function Copy-WorktreeDirectory([string]$root, [string]$wt, [string]$c) {
    $src = Join-Path $root $c
    if (-not (Test-Path -LiteralPath $src)) { "skip (missing in main): $c"; return }
    $dst = Join-Path $wt $c
    robocopy $src $dst /E /MT:16 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed ($LASTEXITCODE): $c" }
    "copied $c"
}

function Copy-WorktreeMaterials([string]$root, [string]$wt) {
    Copy-WorktreeDirectory $root $wt 'artifacts/sbs-gate3/rectified'

    # ADR 0190: seed ignored PBR outputs, leaving the base branch's generators and spec in place.
    # Copy-Item preserves the source write time used by build_all.py --check.
    $materials = 'art-source/world/materials'
    $materialSource = Join-Path $root $materials
    $materialCount = 0
    if (Test-Path -LiteralPath $materialSource -PathType Container) {
        foreach ($set in Get-ChildItem -LiteralPath $materialSource -Directory) {
            if ($set.Name -in '_src', '_renders') { continue }
            foreach ($tier in Get-ChildItem -LiteralPath $set.FullName -Directory) {
                if ($tier.Name -notin 'High', 'Medium', 'Low') { continue }
                $pngs = @(Get-ChildItem -LiteralPath $tier.FullName -File -Filter '*.png')
                if (-not $pngs.Count) { continue }
                $dst = Join-Path $wt "$materials/$($set.Name)/$($tier.Name)"
                New-Item -ItemType Directory -Force -Path $dst | Out-Null
                Copy-Item -LiteralPath $pngs.FullName -Destination $dst
                $materialCount += $pngs.Count
            }
        }
    }
    else { "skip (missing in main): $materials" }
    "copied $materialCount material PNGs"
}

if ($FunctionsOnly) { return }
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'worktree-paths.ps1')
Assert-WorktreeName $Name
$root = @(Get-RegisteredWorktreePaths (Split-Path -Parent $PSScriptRoot))[0]
$claude = Join-Path $root '.claude'
$aliases = Join-Path $claude 'worktrees'
$null = Get-PlainWorktreeDirectory $claude
$null = Get-PlainWorktreeDirectory $aliases
$alias = Join-Path $aliases $Name
if (Get-Item -LiteralPath $alias -Force -ErrorAction SilentlyContinue) { throw "worktree path exists: $alias" }

$wt = $alias
if ($Drive) {
    if ($Drive -notmatch '^[a-z]$') { throw "Expected a single drive letter, got: $Drive" }
    $driveRoot = $Drive.ToUpperInvariant() + ':\'
    if (-not (Get-PlainWorktreeDirectory $driveRoot)) { throw "Drive is unavailable: $driveRoot" }
    $storage = Join-Path $driveRoot 'kamion-wt'
    if (-not (Get-PlainWorktreeDirectory $storage)) {
        New-Item -ItemType Directory -Path $storage | Out-Null
    }
    $wt = Join-Path $storage $Name
    if (Get-Item -LiteralPath $wt -Force -ErrorAction SilentlyContinue) { throw "worktree path exists: $wt" }
}

git -c windows.appendAtomically=false -C $root worktree add -q $wt -b $Name $Base
if ($LASTEXITCODE) { throw "git worktree add failed" }
if ($Drive) {
    New-Item -ItemType Directory -Path $aliases -Force | Out-Null
    New-Item -ItemType Junction -Path $alias -Target $wt | Out-Null
}

# art-source/truck/interior/export: SM_CabInterior_LOD0.fbx is gitignored (size) but TruckAssetBuilder/build-lab and
# region imports need it - s24 agents (fields, monument2, mirror-res) each failed until copying it by hand.
$copies = @('Data/raw/cc0', 'art-source/world/cc0/_raw', 'art-source/world/megascans', 'game/Assets/_Generated',
            'art-source/truck/interior/export')
if (-not $NoLibrary) { $copies += 'game/Library' }
if ($CopyDerived) { $copies += 'Data/raw/derived' }
$junctions = @('gugik', 'osm', 'refs', 'mapillary', 'fab', 'nmt-grajewo-2025', 'gugik-wave21')
if (-not $CopyDerived) { $junctions = @('derived') + $junctions }
foreach ($c in $copies) { Copy-WorktreeDirectory $root $wt $c }
Copy-WorktreeMaterials $root $wt

# test-hygiene-s24: main's copied _Generated can carry a prefab .meta from before the D84 GUID pin (trailer cac16030...
# instead of ab5e5ba6..., 18.11); fix it as text before Unity ever opens the worktree (ArtPrefabs_HavePinnedGuids).
& (Join-Path $PSScriptRoot 'repin-generated-guids.ps1') -Root $wt
foreach ($j in $junctions) {
    $src = Join-Path $root "Data/raw/$j"
    if (-not (Test-Path $src)) { "skip junction (missing): $j"; continue }
    $dst = Join-Path $wt "Data/raw/$j"
    if (Get-Item -LiteralPath $dst -Force -ErrorAction SilentlyContinue) { throw "junction path exists: $dst" }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
    New-Item -ItemType Junction -Path $dst -Target $src | Out-Null
    "junction Data/raw/$j"
}
"READY $alias (physical path: $wt, branch $Name from $Base)"
