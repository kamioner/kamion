# B-6215 · Raport zmiany chłodni

Gałąź codex-g86-b6215-s25. SHA kodu a91bd52d022f5a60528668b6925a8ca27204b1a5.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak GelatoMidnight i B6215Tests, 0 przypadków, brak wyniku dobowego.
Po zmianie Game.Tests.EditMode.B6215Tests ma 6 przypadków. Próba .NET SDK 10.0.404 na kopiach GelatoMidnight i CargoFit z kontrolą przepełnień przeszła 29/29 asercji. Cases.cs zachowuje ciała testów bez importu NUnit i atrybutów Test, z Probe.Equal zamiast Assert.AreEqual. Logi offline.log, guid.log i gis.log. GIS 77/77 w 163,53 s. Każdy nowy GUID znaleziony raz.

Dane WORKING_VALUE obejmują odcinki [0,12), [1430,1460), [1460,1470) i wpłaty 1439 → 125 gr, 1440 → 300 i 25 gr, 2880 → 99 gr.
Doba 0 dała 22 min i 125 gr, doba 1 dała 30 min i 325 gr. Wpłata z 2880 nie weszła do żadnej z nich. Odcinek obejmujący pełną dobę dał 1440 min.
Przyjęto doby od zera, dodatnie wpłaty i unikalne ID osobno dla obu zbiorów. Walidacja obejmuje historię, sumowanie tylko wybraną dobę. Brak zgodności blokuje raport przed walidacją.

Pliki gry to game/Assets/_Project/Gameplay/GelatoMidnight.cs oraz game/Assets/_Project/Tests/EditMode/B6215Tests.cs i ich dwa pliki .meta. Poza nimi STATUS.md i dowody.

## Polecenia z katalogu worktree
~~~powershell
dotnet run --project artifacts/codex-g86-b6215-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
git diff --check e578c46a a91bd52d
~~~

Unity UNVERIFIED. Lider po zajęciu slotu uruchamia zbiorczo pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 6 przypadków w XML. Bez build_world, zmian wizualnych, zapisu salda i integracji z grą.
