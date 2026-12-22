$ErrorActionPreference = 'Stop'
$root = 'game/Assets/_Project/World/Runtime/Procedural'
$work = 'artifacts/grok-ktl-q10-06-s25/probe'
New-Item -ItemType Directory -Force $work | Out-Null
Copy-Item "$root/Q10ForestMath.cs" $work
Copy-Item "$root/Q10ForestHlodMath.cs" $work
Copy-Item tests/ktl/Q10ForestOffline.cs $work
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>disable</ImplicitUsings>
    <UseSharedCompilation>false</UseSharedCompilation>
    <RestoreSources>.</RestoreSources>
  </PropertyGroup>
</Project>
"@ | Set-Content "$work/Probe.csproj"
dotnet run --project "$work/Probe.csproj"
exit $LASTEXITCODE
