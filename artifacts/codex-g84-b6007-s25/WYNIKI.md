# B-6007 · Masa palet płyt

Gałąź codex-g84-b6007-s25. SHA kodu z testami 3b198c003eaa415a9862be41ecf1419fa91f9ff8.
Przed zmianą (64c81ca48dd53cebe6499b38e6489cba8b44a4dd) brak modelu i klasy testowej. Po zmianie 1 model i 6 przypadków Game.Tests.EditMode.B6007Tests.
W game/Assets/_Project dodano Gameplay/BilliardSlatePallet.cs i Tests/EditMode/B6007Tests.cs oraz oba .meta. Każdy GUID występuje raz. Uzupełniono STATUS.md.

## Próba WORKING_VALUE

Kolejność Z 40 000 g, A 49 000 g. Limit brutto 100 000 g, tara 10 000 g na paletę.
Przed zwiększeniem przekładki (1000 g) jedna paleta [Z,A] 100 000 g.
Po zwiększeniu (1001 g) dwie palety [Z] 50 000 g i [A] 59 000 g. Pojedyncze płyty nie wymagają przekładki.
Założenia modelu obejmują niepustą listę, unikalne ID ordinal, dodatnie masy płyt i limit oraz nieujemną tarę i masę przekładki. Sztuka ponad limit z tarą unieważnia cały plan.

## Odtworzenie z katalogu worktree

~~~powershell
pwsh -File artifacts/codex-g84-b6007-s25/proba/run.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

SDK 10.0.404, dotnet run --project artifacts/codex-g84-b6007-s25/proba -c Release --disable-build-servers.
Skrypt kopiuje model i CargoFit, przenosi ciała przypadków do konsoli i zastępuje AreEqual porównaniem Equals. offline.log zawiera 71/71 asercji w 6 próbach, w tym 3 werdykty CargoFit. gis.log zawiera 77/77 testów GIS (102,39 s).
Unity EditMode UNVERIFIED do zbiorczego odbioru D107. Bez build_world i visual-qa. Lider po zajęciu slotu uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 6 przypadków w XML.
