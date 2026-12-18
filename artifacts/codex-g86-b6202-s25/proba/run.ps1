$p = $PSScriptRoot
$root = Join-Path $p '../../..'
$g = "$root/game/Assets/_Project/Gameplay"
Copy-Item "$g/GelatoLots.cs","$g/CargoFit.cs" $p
(Get-Content "$root/game/Assets/_Project/Tests/EditMode/B6202Tests.cs" -Raw).Replace('using NUnit.Framework;', '').Replace('[Test]', '').Replace('B6202Tests','Offline').Replace('Assert.AreEqual','Check.AreEqual') | Set-Content "$p/Offline.cs"
dotnet --version
dotnet build $p -c Release
if ($LASTEXITCODE) { exit $LASTEXITCODE }
dotnet run --project $p -c Release --no-build
exit $LASTEXITCODE
