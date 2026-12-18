$ErrorActionPreference = 'Stop'
$root = "$PSScriptRoot/../../.."
$game = "$root/game/Assets/_Project"
Copy-Item "$game/Gameplay/BilliardSlatePallet.cs","$game/Gameplay/CargoFit.cs" $PSScriptRoot
$source = Get-Content "$game/Tests/EditMode/B6007Tests.cs" -Raw
$body = $source.Substring($source.IndexOf('private const'))
$body = $body.Substring(0,$body.LastIndexOf('}'))
$body = $body.Substring(0,$body.LastIndexOf('}')).Replace('[Test]', '').Replace('Assert.AreEqual(', 'Check(')
(Get-Content "$PSScriptRoot/Program.template" -Raw).Replace('// INSERT',$body) | Set-Content "$PSScriptRoot/Program.cs"
dotnet run --project $PSScriptRoot -c Release --disable-build-servers
exit $LASTEXITCODE
