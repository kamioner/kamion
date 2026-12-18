$ErrorActionPreference = 'Stop'
$p = "$PSScriptRoot/proba"
$g = 'game/Assets/_Project'
Copy-Item "$g/Gameplay/CargoFit.cs","$g/Gameplay/GelatoCharge.cs","$g/Tests/EditMode/B6214Tests.cs" $p
$source = Get-Content "$p/B6214Tests.cs" -Raw
$methods = [regex]::Matches($source, 'public void (\w+)\(')
$offline = $source.Replace('[Test]', '').Replace('B6214Tests','OfflineChecks')
$offline | Set-Content "$p/OfflineChecks.cs"
$calls = foreach ($m in $methods) {
    $name = $m.Groups[1].Value
    "checks.$name(); System.Console.WriteLine(""PASS $name"");"
}
@(
    'var checks = new Game.Tests.EditMode.OfflineChecks();'
    $calls
    'System.Console.WriteLine("Assertions: " + NUnit.Framework.TestContext.CurrentContext.AssertCount);'
) | Set-Content "$p/Program.cs"
dotnet build $p -c Release --disable-build-servers
if ($LASTEXITCODE) {throw 'Build failed'}
dotnet run --project $p -c Release --no-build
if ($LASTEXITCODE) {throw 'Offline checks failed'}
