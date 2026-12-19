$game = "game/Assets/_Project"
Copy-Item "$game/Gameplay/CargoFit.cs","$game/Gameplay/BowlingSetterReceipt.cs" $PSScriptRoot
Get-Content "$game/Tests/EditMode/B6711Tests.cs" | Where-Object { $_.Trim() -notin "using NUnit.Framework;", "[Test]" } | Set-Content "$PSScriptRoot/Checks.cs"
dotnet build $PSScriptRoot -c Release
if ($LASTEXITCODE) { exit $LASTEXITCODE }
dotnet "$PSScriptRoot/bin/Release/net10.0/Receipt.dll"
exit $LASTEXITCODE
