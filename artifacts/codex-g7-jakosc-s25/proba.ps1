$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$game = Join-Path $root 'game/Assets/_Project'
$run = New-Item -ItemType Directory -Force (Join-Path $PSScriptRoot ('dotnet-' + [guid]::NewGuid().ToString('N')))
$files = @(
    'Rendering/Runtime/PcTierTable.cs', 'Rendering/Runtime/PcTierChoice.cs', 'Rendering/Runtime/QualityTiers.cs',
    'UI/Settings/PcSettingsRuntime.cs', 'Core/Settings/PcSettingsData.cs', 'Core/Settings/PcSettingsStore.cs',
    'Core/Settings/DisplayModes.cs', 'Core/Settings/UserJson.cs', 'Core/AudioMixLevels.cs'
)
foreach ($file in $files) { Copy-Item (Join-Path $game $file) $run.FullName }
Copy-Item (Join-Path $PSScriptRoot '*.cs') $run.FullName

function Get-SourceBlock($source, $start, $end) {
    $from = $source.IndexOf($start, [StringComparison]::Ordinal)
    if ($from -lt 0) { throw "Nie znaleziono początku: $start" }
    $to = $source.IndexOf($end, $from, [StringComparison]::Ordinal)
    if ($to -lt 0) { throw "Nie znaleziono końca: $end" }
    $source.Substring($from, $to - $from)
}

$boot = Get-Content -Raw (Join-Path $game 'Gameplay/GameBootstrap.cs')
$desktop = Get-SourceBlock $boot 'public const int DesktopTargetFps' '[SerializeField] bool showOverlay'
$tier = Get-SourceBlock $boot 'string tierArg = ' '// ADR 0152 diagnostics'
$pacing = Get-SourceBlock $boot 'int fps = DesktopDefaultFps' 'AdaptiveFrameDriver.ThermalStatusProvider'
@"
using System.Globalization;
using Game.Rendering;
using UnityEngine;
public static class BootstrapExcerpt
{
    $desktop
    public static void Awake(FixtureLaunchArguments Platform, int defaultTargetFps = 30)
    {
        $tier
        $pacing
    }
}
"@ | Set-Content (Join-Path $run 'BootstrapExcerpt.cs') -Encoding utf8

$graphics = Get-Content -Raw (Join-Path $game 'Rendering/Runtime/PcGraphicsTiers.cs')
$detect = Get-SourceBlock $graphics 'public static PcTier DefaultFor(PcHardwareInfo hw)' '/// <summary>Called by QualityTiers.Apply'
@"
using UnityEngine;
namespace Game.Rendering
{
    public static class PcGraphicsTiers
    {
        $detect
        internal static void OnQualityLevelApplied(string levelName) {}
    }
}
"@ | Set-Content (Join-Path $run 'PcGraphicsTiersExcerpt.cs') -Encoding utf8

@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <NuGetAudit>false</NuGetAudit>
    <RestoreSources>$($run.FullName)</RestoreSources>
  </PropertyGroup>
</Project>
"@ | Set-Content (Join-Path $run 'B225.csproj') -Encoding utf8
& dotnet run --project (Join-Path $run 'B225.csproj') -- (Join-Path $PSScriptRoot 'macierz.csv') (Join-Path $run 'profiles')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
