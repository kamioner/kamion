$ErrorActionPreference='Stop'
$g='game/Assets/_Project/Gameplay'
$t='game/Assets/_Project/Tests/EditMode/B6706Tests.cs'
Copy-Item "$g/CargoFit.cs","$g/BowlingReturnUnit.cs" $PSScriptRoot
$src=Get-Content $t -Raw
$calls=[regex]::Matches($src,'public void (\w+)\(') | ForEach-Object { "cases.$($_.Groups[1].Value)();" }
$src.Replace('using NUnit.Framework;', '').Replace('[Test]', '').Replace('Assert.', 'Check.') | Set-Content "$PSScriptRoot/Cases.cs"
@"
var cases = new Game.Tests.EditMode.B6706Tests();
$calls
System.Console.WriteLine($"PASS cases=$($calls.Count) assertions={Check.Count}");
static class Check {
    public static int Count;
    public static void AreEqual(object a, object b) => Verify(object.Equals(a,b));
    public static void AreSame(object a, object b) => Verify(object.ReferenceEquals(a,b));
    public static void IsNull(object a) => Verify(a == null);
    static void Verify(bool ok) {
        if (!ok) throw new System.Exception($"Failed assertion {Count+1}");
        Count++;
    }
}
"@ | Set-Content "$PSScriptRoot/Program.cs"
dotnet run --project "$PSScriptRoot/proba.csproj" --disable-build-servers
exit $LASTEXITCODE
