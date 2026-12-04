# Uruchom z katalogu worktree na gałęzi z poprawką. .NET 10, bez Unity.
param([string]$Base = 'd47519bc8')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = (git rev-parse --show-toplevel).Trim()
$relative = 'game/Assets/_Project/Vehicle/Runtime/RenderTextureMirror.cs'
$before = Join-Path $PSScriptRoot 'RenderTextureMirror.before.cs'
git show "${Base}:$relative" | Set-Content -Encoding utf8 $before
$after = Join-Path $repo $relative
$project = Join-Path $PSScriptRoot 'Offline.csproj'
$assembly = Join-Path $PSScriptRoot 'bin/Release/net10.0/Offline.dll'
foreach ($run in @(@('przed', $before), @('po', $after))) {
    $label, $source = $run
    dotnet build $project -c Release -t:Rebuild --nologo -v:q -p:NoWarn=CS0649%3BCS0067 "-p:Repo=$repo" "-p:MirrorSource=$source"
    dotnet $assembly $label (Join-Path $PSScriptRoot "$label.csv")
}
