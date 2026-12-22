$ErrorActionPreference = 'Stop'
$repo = Resolve-Path "$PSScriptRoot/../.."
$work = Join-Path ([IO.Path]::GetTempPath()) ("q9-stream-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $work | Out-Null
try {
    Copy-Item (Join-Path $PSScriptRoot 'Q9StreamOffline.cs') $work
    [IO.File]::WriteAllText((Join-Path $work 'Probe.csproj'), @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseAppHost>false</UseAppHost>
    <UseSharedCompilation>false</UseSharedCompilation>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
</Project>
"@)
    dotnet build -c Release --nologo -v minimal $work | Out-Host
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet (Join-Path $work 'bin/Release/net10.0/Probe.dll') $repo | Out-Host
    exit $LASTEXITCODE
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
