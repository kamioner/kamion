$ErrorActionPreference = 'Stop'
$d = "$PSScriptRoot/proba"
Copy-Item game/Assets/_Project/Gameplay/CinemaRain.cs,game/Assets/_Project/Gameplay/CargoFit.cs $d
$source = Get-Content game/Assets/_Project/Tests/EditMode/B6511Tests.cs -Raw
$source.Replace('using NUnit.Framework;', '').Replace('        [Test]', '') | Set-Content "$d/Cases.cs" -Encoding ascii -NoNewline
dotnet run --project $d -c Release -p:Nullable=disable -p:UseSharedCompilation=false 2>&1 | Tee-Object "$PSScriptRoot/offline.log"
exit $LASTEXITCODE
