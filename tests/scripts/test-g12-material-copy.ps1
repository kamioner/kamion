$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../../scripts/new-agent-worktree.ps1" -FunctionsOnly

$artifacts = [IO.Path]::GetFullPath("$PSScriptRoot/../../artifacts")
$temp = Join-Path $artifacts "b133-$([guid]::NewGuid())"
$source = Join-Path $temp 'source'
$target = Join-Path $temp 'target'
$materials = 'art-source/world/materials'
$rectified = 'artifacts/sbs-gate3/rectified'
$paths = @(
    "$materials/set-a/High/base.png"
    "$materials/set-a/Low/base.png"
    "$materials/set-b/Low/base.png"
    "$rectified/nested/frame.jpg"
)

New-Item -ItemType Directory -Path $temp | Out-Null
try {
    New-Item -ItemType Directory -Path $source | Out-Null
    $messages = @(Copy-WorktreeMaterials $source $target)
    $messages
    foreach ($optional in $materials, $rectified) {
        if ($messages -notcontains "skip (missing in main): $optional") {
            throw "Missing diagnostic for $optional"
        }
    }

    # Distinct byte payloads expose collisions without requiring an image decoder.
    $expected = @{}
    foreach ($path in $paths) {
        $file = Join-Path $source $path
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $file) | Out-Null
        [IO.File]::WriteAllText($file, $path)
        $expected[$path] = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
    }

    foreach ($pass in 1, 2) {
        Copy-WorktreeMaterials $source $target
        $files = @(Get-ChildItem -LiteralPath $target -File -Recurse -Force)
        if ($files.Count -ne $paths.Count) { throw "Pass $pass unexpected file count $($files.Count)" }
        foreach ($path in $paths) {
            $hash = (Get-FileHash -LiteralPath (Join-Path $target $path) -Algorithm SHA256).Hash
            if ($hash -ne $expected[$path]) { throw "Pass $pass SHA256 mismatch for $path" }
            "PASS $pass $hash $path"
        }
    }
}
finally {
    if ((Split-Path -Parent $temp) -ne $artifacts) { throw "Unexpected test directory $temp" }
    Remove-Item -LiteralPath $temp -Recurse -Force
}
