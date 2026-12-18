# B-6012 · codex-g84-b6012-s25
SHA kodu i testów 804dcadb305afdf835a49ad4bb77dab09e2e733b. Przed 64c81ca48dd53cebe6499b38e6489cba8b44a4dd brak modelu i przypadków B6012, brak pomiaru bazowego.
Po zmianie Gameplay/BilliardClubHandover.cs i Tests/EditMode/B6012Tests.cs pod game/Assets/_Project, oba z unikalnymi .meta.
Game.Tests.EditMode.B6012Tests — 5 przypadków. Kopia bez atrybutów NUnit z Check zamiast Assert, 33/33 asercje offline, SDK 10.0.404 C# 9, 0 błędów i ostrzeżeń (log.txt).
WORKING_VALUE przed odbiorem Z wymaga z,B,a,A i ma A,B uszkodzone, a ma A całe, A czeka na A. Po odbiorze wydano 1/3 (a), Z ma braki z,a i reklamacje B,A, stół A ma brak A.
WORKING_VALUE skany B,A,B i szkody B,B dają 1 reklamację i 0 wydań również po powtórzeniu. Bez szkód 1 wydanie. Unknown i Incompatible dają 0 wyników.
ID skrzyni lokalne dla stołu, uszkodzenie wymaga dostawy. Obce ID to błąd danych. Bez sumowania wielkości liczbowych i bez zapisu stanu.
Komendy z katalogu worktree
~~~powershell
$p='artifacts/codex-g84-b6012-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/BilliardClubHandover.cs,game/Assets/_Project/Gameplay/CargoFit.cs $p
dotnet build $p -c Release
dotnet "$p/bin/Release/net10.0/proba.dll"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
GIS 77/77 w 115,92 s (gis.txt). BACKLOG-S79 brak w bazie. Bez build_world i visual-qa.
Unity UNVERIFIED. Lider przy odbiorze fali po zajęciu slotu uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 5 przypadków w XML.
