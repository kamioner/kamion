$ErrorActionPreference = 'Stop'
Copy-Item game/Assets/_Project/Gameplay/BowlingLaneRelease.cs,game/Assets/_Project/Gameplay/CargoFit.cs $PSScriptRoot
Get-Content game/Assets/_Project/Tests/EditMode/B6712Tests.cs |
    Where-Object { $_.Trim() -notin 'using NUnit.Framework;', '[Test]' } |
    Set-Content "$PSScriptRoot/Cases.cs" -Encoding utf8
dotnet build "$PSScriptRoot/proba.csproj" -c Release
if ($LASTEXITCODE) { exit $LASTEXITCODE }
dotnet "$PSScriptRoot/bin/Release/net10.0/proba.dll"
exit $LASTEXITCODE
