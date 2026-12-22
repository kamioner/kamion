$ErrorActionPreference = 'Stop'
$repo = Resolve-Path "$PSScriptRoot/../.."
$world = Join-Path $repo 'game/Assets/_Project/World/Runtime'
$work = Join-Path ([IO.Path]::GetTempPath()) ("ktl-start-blad-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $work | Out-Null
try {
    foreach ($rel in @('Streaming/KtlReader.cs', 'MiniJson.cs', 'Streaming/KtlPackage.cs', 'Streaming/KtlCatalog.cs')) {
        Copy-Item (Join-Path $world $rel) $work
    }
    Copy-Item (Join-Path $PSScriptRoot 'KtlStartBladOffline.cs') $work
    $stream = [IO.File]::ReadAllText((Join-Path $world 'Streaming/WorldStreamer.cs'))
    $frameStart = $stream.LastIndexOf('namespace Game.World.Streaming')
    [IO.File]::WriteAllText((Join-Path $work 'Frame.cs'), $stream.Substring($frameStart))
    $sliceStart = $stream.IndexOf('        static bool? s_KtlLaunch')
    $sliceEnd = $stream.IndexOf('        void OnDestroy()')
    $body = $stream.Substring($sliceStart, $sliceEnd - $sliceStart)
    $readyCut = $body.IndexOf('            var root = go.GetComponent<WorldRegionRoot>')
    $body = $body.Substring(0, $readyCut)
    [IO.File]::WriteAllText((Join-Path $work 'Stream.cs'), "using UnityEngine; using Game.World.Streaming; partial class Probe {`n" + $body + "Activated++; } }")
    [IO.File]::WriteAllText((Join-Path $work 'Probe.csproj'), @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseAppHost>false</UseAppHost>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
</Project>
"@)

    $pkg = Join-Path $work 'package'
    New-Item -ItemType Directory -Force $pkg | Out-Null

    Write-Host '=== Build & Run: Player (no KAMION_EXPERIMENTAL_KTL) ==='
    dotnet build -c Player -p:DefineConstants=UNITY_STANDALONE_WIN --nologo -v minimal $work | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet (Join-Path $work 'bin/Player/net10.0/Probe.dll') player $pkg -ktlDir $pkg -ktl 1 | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host '=== Build & Run: Experiment (UNITY_STANDALONE_WIN;KAMION_EXPERIMENTAL_KTL) ==='
    dotnet build -c Experiment -p:DefineConstants=UNITY_STANDALONE_WIN%3BKAMION_EXPERIMENTAL_KTL --nologo -v minimal $work | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $dll = Join-Path $work 'bin/Experiment/net10.0/Probe.dll'
    dotnet $dll off $pkg -ktlDir $pkg | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet $dll off $pkg -ktlDir $pkg -ktl 0 | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet $dll bad-manifests $pkg -ktlDir $pkg -ktl 1 | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet $dll experiment $pkg -ktlDir $pkg -ktl 1 | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Write-Host '=== KtlStartBladOffline: ALL PASS ==='
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
