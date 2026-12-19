$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$root = '../../../game/Assets/_Project'
Copy-Item "$root/Gameplay/CargoFit.cs","$root/Gameplay/BowlingRackDeposit.cs" .
$tests = Get-Content "$root/Tests/EditMode/B6715Tests.cs" -Raw
$tests.Replace('using NUnit.Framework;', '').Replace('[Test]', '') | Set-Content Cases.cs
dotnet run --project proba.csproj
exit $LASTEXITCODE
