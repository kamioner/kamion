# Offline integration test. The export path uses stand-ins for uv and Blender.
param([switch]$Observe, [string]$Script)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$source = "$repo/art-source/truck/interior/export/SM_CabInterior_LOD0.fbx"
$bytes = [IO.File]::ReadAllBytes($source)
$sourceHash = (Get-FileHash -LiteralPath $source).Hash
$artifacts = Join-Path $repo 'artifacts'
$fixture = Join-Path $artifacts ('test-cab-lod0-' + [guid]::NewGuid().ToString('N'))
$fbx = "$fixture/art-source/truck/interior/export/SM_CabInterior_LOD0.fbx"
$prefab = "$fixture/game/Assets/_Generated/Truck/Tractor4x2_TRAKT.prefab"
$wrapper = "$fixture/scripts/cab-lod0.ps1"
$oldPath = $env:PATH
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
$oldExport = $env:KAMION_TEST_CAB_EXPORT

try {
    foreach ($dir in (Split-Path $fbx), (Split-Path $prefab), (Split-Path $wrapper), "$fixture/bin", "$fixture/temp") {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    if (-not $Script) { $Script = "$repo/scripts/cab-lod0.ps1" }
    Copy-Item -LiteralPath $Script -Destination $wrapper
    Set-Content -LiteralPath "$fixture/bin/uv.ps1" -Value 'exit 0'
    @'
$out = $args[[array]::IndexOf($args, '--out') + 1]
if ((Split-Path -Parent $out).TrimEnd('\', '/') -ne $env:TEMP) { exit 1 }
if ($env:KAMION_TEST_CAB_EXPORT) {
    Copy-Item -LiteralPath $env:KAMION_TEST_CAB_EXPORT -Destination "$out/SM_CabInterior_LOD0.fbx"
}
exit 0
'@ | Set-Content -LiteralPath "$fixture/bin/blender.ps1"
    $env:PATH = "$fixture/bin$([IO.Path]::PathSeparator)$oldPath"
    $env:TEMP = Join-Path $fixture 'temp'
    $env:TMP = $env:TEMP
    $short = "$fixture/truncated.fbx"
    $tailCut = "$fixture/tail-cut.fbx"
    [IO.File]::WriteAllBytes($short, $bytes[0..63])
    $stream = [IO.File]::Create($tailCut)
    try { $stream.Write($bytes, 0, $bytes.Length - 1) }
    finally { $stream.Dispose() }

    $cases = @(
        @{ Name = 'require-valid'; Input = 'valid'; Args = @('-Require'); Code = 0; Message = '[cab-lod0] OK' }
        @{ Name = 'require-missing'; Args = @('-Require'); Code = 2; Message = 'MISSING' }
        @{ Name = 'require-directory'; Input = 'directory'; Args = @('-Require'); Code = 2; Message = 'regular file' }
        @{ Name = 'require-empty'; Input = 'empty'; Args = @('-Require'); Code = 2; Message = 'empty' }
        @{ Name = 'require-truncated-header'; Input = $short; Args = @('-Require'); Code = 2; Message = 'truncated' }
        @{ Name = 'require-truncated-tail'; Input = $tailCut; Args = @('-Require'); Code = 2; Message = 'footer' }
        @{ Name = 'require-unreadable'; Input = 'valid'; Lock = $true; Args = @('-Require'); Code = 2; Message = 'read' }
        @{ Name = 'ordinary-prefab'; Prefab = $true; Args = @(); Code = 0; Message = 'prefab present' }
        @{ Name = 'ordinary-corrupt-with-prefab'; Input = 'empty'; Prefab = $true; Args = @(); Code = 2; Message = 'empty' }
        @{ Name = 'require-prefab'; Prefab = $true; Args = @('-Require'); Code = 2; Message = 'MISSING' }
        @{ Name = 'build-missing-export'; Args = @('-Build'); Code = 2; Message = 'MISSING'; CheckExport = $true }
        @{ Name = 'build-truncated-export'; Export = $tailCut; Args = @('-Build'); Code = 2; Message = 'footer'; CheckExport = $true }
        @{ Name = 'build-valid-export'; Export = $source; Args = @('-Build'); Code = 0; Message = 'built'; Installed = $true }
        @{ Name = 'build-corrupt-destination-bad-export'; Input = 'empty'; Export = $short; Args = @('-Build'); Code = 2; Message = 'truncated'; CheckExport = $true }
        @{ Name = 'build-corrupt-destination-valid-export'; Input = 'empty'; Export = $source; Args = @('-Build'); Code = 0; Message = 'built'; Installed = $true }
    )
    $failed = 0
    foreach ($case in $cases) {
        foreach ($path in $fbx, $prefab) {
            if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
        }
        switch ($case.Input) {
            'valid' { Copy-Item -LiteralPath $source -Destination $fbx }
            'directory' { New-Item -ItemType Directory -Path $fbx | Out-Null }
            'empty' { [IO.File]::WriteAllBytes($fbx, [byte[]]@()) }
            default { if ($case.Input) { Copy-Item -LiteralPath $case.Input -Destination $fbx } }
        }
        if ($case.Prefab) { Set-Content -LiteralPath $prefab -Value '%YAML 1.1' }
        $env:KAMION_TEST_CAB_EXPORT = $case.Export
        $lock = $null
        try {
            if ($case.Lock) { $lock = [IO.File]::Open($fbx, 'Open', 'Read', 'None') }
            $arguments = $case.Args
            $output = & pwsh -NoProfile -File $wrapper @arguments 2>&1 | Out-String
            $code = $LASTEXITCODE
        }
        finally {
            if ($lock) { $lock.Dispose() }
        }
        $messageOk = $output.Contains($case.Message)
        $pathOk = if ($case.CheckExport) {
            $output -match 'kamion-cab-lod0-\d+[/\\]SM_CabInterior_LOD0\.fbx'
        } elseif ($case.Name -eq 'ordinary-prefab') {
            $output.Contains($prefab) -or $output.Contains($prefab.Replace('/', '\'))
        } else {
            $output.Contains($fbx) -or $output.Contains($fbx.Replace('/', '\'))
        }
        $destinationOk = if ($case.Installed) {
            (Test-Path -LiteralPath $fbx -PathType Leaf) -and (Get-FileHash -LiteralPath $fbx).Hash -eq $sourceHash
        } elseif ($case.CheckExport -and $case.Input -eq 'empty') {
            (Test-Path -LiteralPath $fbx -PathType Leaf) -and (Get-Item -LiteralPath $fbx).Length -eq 0
        } elseif ($case.CheckExport) {
            -not (Test-Path -LiteralPath $fbx)
        } else { $true }
        $tempClean = -not (Get-ChildItem -LiteralPath "$fixture/temp" -Force)
        $pass = $code -eq $case.Code -and $messageOk -and $pathOk -and $destinationOk -and $tempClean
        if (-not $pass) { $failed++ }
        Write-Host "$($case.Name): code=$code expected=$($case.Code) pass=$pass"
        Write-Host $output.Trim()
    }
    Write-Host "Passed $($cases.Count - $failed)/$($cases.Count)"
    if ($failed -and -not $Observe) { exit 1 }
}
finally {
    $env:PATH = $oldPath
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    $env:KAMION_TEST_CAB_EXPORT = $oldExport
    $resolved = (Resolve-Path -LiteralPath $fixture).Path
    if ($resolved -eq $fixture -and $resolved.StartsWith("$artifacts\test-cab-lod0-")) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
