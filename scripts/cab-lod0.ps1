<#
.SYNOPSIS
  Preflight for the cab interior LOD0 FBX (art-source/truck/interior/export/SM_CabInterior_LOD0.fbx, outside git:
  art-source/truck/interior/.gitignore). TruckAssetBuilder needs it to build the TRAKT prefab; without it a fresh checkout
  falls back to the graybox (DrivingLab / region scenes) or fails (TruckAssetBuilder.BuildBatch).
.DESCRIPTION
  Exit 0: the Blender binary FBX passes preflight, or it is missing and the generated TRAKT prefab already exists.
  Exit 2: the FBX is invalid or missing without an applicable prefab fallback.
  -Build: regenerates a missing or invalid file with Blender (make_textures.py, then a6_export.py --lods 0 into a temp
  folder). The exported FBX must pass the same preflight before being copied;
  measured 8.5 min CPU on the s24 PC (artifacts/full-build-s24/STATUS.md). The committed textures stay byte-identical
  (make_textures.py is deterministic; build-fix-s24).
  -Require: exit 2 when the FBX is missing even if the prefab exists (before an explicit TRAKT rebuild).
.EXAMPLE
  pwsh scripts/cab-lod0.ps1            # check (setup-project.ps1, build-lab.ps1, import-region.ps1 call this)
  pwsh scripts/cab-lod0.ps1 -Build     # regenerate the FBX
#>
param([switch]$Build, [switch]$Require)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$fbx = Join-Path $root 'art-source/truck/interior/export/SM_CabInterior_LOD0.fbx'
$prefab = Join-Path $root 'game/Assets/_Generated/Truck/Tractor4x2_TRAKT.prefab'

function Get-CabFbxProblem([string]$Path) {
    # Blender's io_scene_fbx/encode_bin.py writes a binary header, absolute node offsets and a padded footer.
    $reader = $null
    try {
        if (Test-Path -LiteralPath $Path -PathType Container) { return 'expected a regular file' }
        $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($Path))
        $stream = $reader.BaseStream
        if ($stream.Length -eq 0) { return 'empty FBX' }
        # Header (27), at least a node header and terminator (2 x 13), minimum footer (161).
        if ($stream.Length -lt (27 + 2 * 13 + 161)) { return 'truncated FBX' }
        if ([Convert]::ToHexString($reader.ReadBytes(23)) -ne '4B617964617261204642582042696E6172792020001A00') {
            return 'invalid binary FBX header'
        }
        $version = $reader.ReadUInt32()
        if ($version -lt 7000 -or $version -ge 8000) { return "unsupported binary FBX version $version" }
        # The three offset/count/length fields widen from 32 to 64 bits at version 7500.
        $nodeSize = if ($version -lt 7500) { 13 } else { 25 }
        $zeroNode = '00' * $nodeSize
        $firstNode = $stream.Position
        $footerLimit = $stream.Length - 161
        while ($stream.Position + $nodeSize -le $footerLimit) {
            $start = $stream.Position
            $node = $reader.ReadBytes($nodeSize)
            if ($start -gt $firstNode -and [Convert]::ToHexString($node) -eq $zeroNode) {
                # The footer ID and four zero bytes precede padding to the next 16-byte boundary.
                $padding = 16 - (($stream.Position + 20) % 16)
                $prefix = [Convert]::ToHexString($reader.ReadBytes(20 + $padding))
                if ($prefix -ne ('FABCAB09D0C8D466B176FB831CF7267E' + '00' * (4 + $padding)) -or
                    $stream.Length - $stream.Position -ne 140 -or $reader.ReadUInt32() -ne $version -or
                    [Convert]::ToHexString($reader.ReadBytes(136)) -ne ('00' * 120 + 'F85A8C6ADEF5D97EECE90CE3758F290B')) {
                    return 'invalid or truncated FBX footer'
                }
                return
            }
            $end = if ($nodeSize -eq 13) { [BitConverter]::ToUInt32($node, 0) } else { [BitConverter]::ToUInt64($node, 0) }
            $nameSize = $node[$nodeSize - 1]
            if ($nameSize -eq 0 -or $end -lt ($stream.Position + $nameSize) -or $end -gt $footerLimit) {
                return "invalid or truncated FBX node at byte $start"
            }
            $stream.Position = [long]$end
        }
        return 'missing or truncated FBX footer'
    }
    catch [IO.FileNotFoundException], [IO.DirectoryNotFoundException] {
        return 'MISSING'
    }
    catch [IO.IOException], [UnauthorizedAccessException] {
        return "cannot read FBX ($($_.Exception.Message))"
    }
    finally {
        if ($reader) { $reader.Dispose() }
    }
}

$problem = Get-CabFbxProblem $fbx
if (-not $problem) { Write-Host "[cab-lod0] OK $fbx"; exit 0 }
if (-not $Build) {
    if ($problem -eq 'MISSING' -and -not $Require -and (Test-Path -LiteralPath $prefab -PathType Leaf)) {
        Write-Host "[cab-lod0] FBX missing, TRAKT prefab present (builder will not run): $prefab"
        exit 0
    }
    Write-Host "[cab-lod0] $problem - $fbx" -ForegroundColor Red
    Write-Host "  Regenerate (~9 min, Blender 4.2):  pwsh scripts/cab-lod0.ps1 -Build" -ForegroundColor Yellow
    exit 2
}
if (Test-Path -LiteralPath $fbx -PathType Container) {
    Write-Host "[cab-lod0] $problem - $fbx" -ForegroundColor Red
    exit 2
}

$blender = (Get-Command blender -ErrorAction SilentlyContinue).Source
if (-not $blender) {
    $blender = @("$env:ProgramFiles\Blender Foundation\Blender 4.2\blender.exe",
                 "$env:LOCALAPPDATA\Programs\Blender4.2\blender-4.2.9-windows-x64\blender.exe") |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (-not $blender) { throw "Blender 4.2 not found (PATH, Program Files, LOCALAPPDATA)" }
$tmpRoot = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$tmp = Join-Path $tmpRoot "kamion-cab-lod0-$PID"
New-Item -ItemType Directory -Path $tmp | Out-Null
$logDir = Join-Path $root 'artifacts/logs'
New-Item -ItemType Directory -Force $logDir | Out-Null
$ts = Get-Date -Format 'yyyyMMdd-HHmmss'
Push-Location $root
try {
    # Untracked detail maps (*_var/_nrm/_orm, grime) that a6_export reads; committed PNGs are rewritten byte-identical.
    & uv run --no-project --with pillow --with numpy python tools/blender/truck/interior/make_textures.py *> (Join-Path $logDir "cab-lod0-textures-$ts.log")
    if ($LASTEXITCODE) { throw "make_textures.py failed ($LASTEXITCODE), log artifacts/logs/cab-lod0-textures-$ts.log" }
    $blog = Join-Path $logDir "cab-lod0-blender-$ts.log"
    & $blender -b --factory-startup --python tools/blender/truck/interior/a6_export.py -- --lods 0 --out $tmp --manifest (Join-Path $tmp 'cab_interior_manifest.json') *> $blog
    if ($LASTEXITCODE) { throw "a6_export.py failed ($LASTEXITCODE), log $blog" }
    $out = Join-Path $tmp 'SM_CabInterior_LOD0.fbx'
    $problem = Get-CabFbxProblem $out
    if ($problem) {
        Write-Host "[cab-lod0] $problem - $out (Blender log: $blog)" -ForegroundColor Red
        exit 2
    }
    [IO.File]::Copy($out, $fbx, $true)
    Write-Host "[cab-lod0] built $fbx ($([math]::Round((Get-Item $fbx).Length / 1MB, 1)) MB), log $blog"
    $changed = git status --porcelain -- art-source/truck/interior
    if ($changed) { Write-Host "[cab-lod0] WARNING tracked files changed by the regeneration:`n$changed" -ForegroundColor Yellow }
}
finally {
    Pop-Location
    $tempDirectory = Get-Item -LiteralPath $tmp -ErrorAction SilentlyContinue
    if ($tempDirectory.FullName -eq $tmp -and -not ($tempDirectory.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }
}
exit 0
