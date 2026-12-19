$ErrorActionPreference = 'Stop'
$g = 'game/Assets/_Project/Gameplay'
Copy-Item $g/BowlingLeagueSlot.cs,$g/CargoFit.cs $PSScriptRoot
$source = Get-Content game/Assets/_Project/Tests/EditMode/B6709Tests.cs -Raw
$source.Replace('using NUnit.Framework;', '').Replace('[Test]', '').Replace('Assert.', 'Offline.') | Set-Content "$PSScriptRoot/Cases.cs"
dotnet run --project $PSScriptRoot -c Release
exit $LASTEXITCODE
