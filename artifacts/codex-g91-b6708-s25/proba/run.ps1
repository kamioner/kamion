$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$root = '../../../game/Assets/_Project'
Copy-Item "$root/Gameplay/CargoFit.cs","$root/Gameplay/BowlingLiftTrips.cs","$root/Tests/EditMode/B6708Tests.cs" .
(Get-Content B6708Tests.cs -Raw).Replace('using NUnit.Framework;', '').Replace('[Test]', '').Replace('Game.Tests.EditMode','Offline').Replace('B6708Tests','Checks').Replace('Assert.AreEqual','Check.AreEqual') | Set-Content Checks.cs
dotnet --version
dotnet run --project proba.csproj -c Release -p:UseSharedCompilation=false
exit $LASTEXITCODE
