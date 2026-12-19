# B-6715 · Kaucja za stojaki

Gałąź codex-g91-b6715-s25. SHA kodu wraz z testami d3f13e3b28220c6071aabc6f5db86f2d2af64c80.
Przed zmianą (06b961b86f41112ee12bac9a09bed89ba794c942) brak modelu i przypadków B6715. Po zmianie 7 przypadków Game.Tests.EditMode.B6715Tests i 50 asercji. Pliki gry w game/Assets/_Project to Gameplay/BowlingRackDeposit.cs i Tests/EditMode/B6715Tests.cs oraz ich .meta. Oba GUID sprawdzone pod kątem kolizji.

## Próba WORKING_VALUE w groszach PLN

Otwarcie Z 1200, A 500, saldo 1700, zwroty 0. Zwrot Z przy stawce 1800 oddaje 1200. Ponowne wydanie Z za 1800, zwroty A i Z, wydanie A za 700. Po operacjach zwroty w kolejności 1200 + 500 + 1800 = 3500, saldo 700 (tylko A).
Przyjęto stawki nieujemne, w tym zero. Zwrot bez otwartego ID i ponowne wydanie otwartego ID odrzucają całą sekwencję bez wyniku. Niepoprawne dane powodują wyjątek argumentu, przepełnienie OverflowException. CargoFit ma pierwszeństwo. Wynik Open można podać jako otwarcie kolejnego kursu.

## Odtworzenie z katalogu worktree

~~~powershell
$a = 'artifacts/codex-g91-b6715-s25'
pwsh -NoProfile -File "$a/proba/run.ps1" 2>&1 | Tee-Object "$a/offline.log"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py 2>&1 | Tee-Object "$a/gis.log"
git diff --check 06b961b HEAD
~~~

.NET SDK 10.0.404, C# 9. Wstępny dotnet build artifacts/codex-g91-b6715-s25/proba dla samego modelu i CargoFit przed dodaniem programu konsolowego dał 0 błędów i 0 ostrzeżeń (build.log). run.ps1 kopiuje oba źródła i tworzy Cases.cs z testów bez importu NUnit i atrybutów Test. Program.cs wykonuje te same asercje własnymi metodami. offline.log potwierdza 7/7, 50/50. gis.log potwierdza 77/77 w 75,63 s. git diff --check bez uwag.

Unity UNVERIFIED. Bez Unity, build_world i visual-qa. Brak zmian wizualnych. Lider uruchamia EditMode w odbiorze fali i weryfikuje 7 przypadków klasy Game.Tests.EditMode.B6715Tests w XML.
