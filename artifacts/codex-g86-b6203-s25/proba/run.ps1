$ErrorActionPreference = 'Stop'
$root = "$PSScriptRoot/../../../game/Assets/_Project"
Copy-Item "$root/Gameplay/CargoFit.cs","$root/Gameplay/GelatoStacks.cs" $PSScriptRoot
$lines = Get-Content "$root/Tests/EditMode/B6203Tests.cs"
$argsList = @()
$calls = foreach ($line in $lines) {
    if ($line -match '\[TestCase\((.*)\)\]') { $argsList += $Matches[1] }
    if ($line -match 'public void (\w+)\(') {
        $method = $Matches[1]
        if (!$argsList.Count) { $argsList = @('') }
        foreach ($values in $argsList) { "new B6203Tests().$method($values);" }
        $argsList = @()
    }
}
$body = $lines | Where-Object { $_ -notmatch 'using NUnit|\[Test' }
$body + @"
namespace Game.Tests.EditMode
{
    static class Assert
    {
        static int count;
        public static void AreEqual(object expected, object actual)
        {
            count++;
            if (!object.Equals(expected, actual))
                throw new System.Exception($"Expected {expected}, got {actual}");
        }
        static void Main()
        {
            $($calls -join [Environment]::NewLine)
            System.Console.WriteLine($"PASS cases=$($calls.Count) assertions={count}");
        }
    }
}
"@ | Set-Content "$PSScriptRoot/Program.cs"
dotnet --version
dotnet run --project $PSScriptRoot --disable-build-servers
exit $LASTEXITCODE
