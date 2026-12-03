param([Parameter(Mandatory)][string]$OutputDir)

$ErrorActionPreference = 'Stop'
$runtime = Join-Path $PSScriptRoot '../../../game/Assets/_Project/Rendering/Runtime/Sky'
$lighting = Get-Content -Raw (Join-Path $runtime 'EnvironmentLighting.cs')
$atmosphere = Get-Content -Raw (Join-Path $runtime 'WorldAtmosphere.cs')

# Compile the runtime methods verbatim without needing to load an editor or renderer.
function Get-SourceSection($Source, $Pattern) {
    $sections = [regex]::Matches($Source, $Pattern)
    if ($sections.Count -ne 1) { throw "Expected one runtime source section for $Pattern" }
    return $sections[0].Value
}

$fade = Get-SourceSection $lighting '(?ms)^        const float CloudTileFadeSeconds\b.*?^        (?=void OnEnable\()'
$phase = Get-SourceSection $atmosphere '(?ms)^        public static int TilePhase\(double east, double north\).*?^        }'

$obj = New-Item -ItemType Directory -Force (Join-Path $PSScriptRoot obj)
@"
using UnityEngine;
namespace Game.Rendering
{
    sealed class EnvironmentLighting
    {
$fade
    }

    static class PhotographicClouds
    {
$phase
    }
}
"@ | Set-Content -Encoding utf8 (Join-Path $obj.FullName CloudTileSource.cs)

$output = New-Item -ItemType Directory -Force $OutputDir
dotnet run --project (Join-Path $PSScriptRoot CloudTileRunner.csproj) -c Release -- (Join-Path $output.FullName przebiegi.csv)
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
