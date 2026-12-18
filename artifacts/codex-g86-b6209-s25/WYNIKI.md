# B-6209 · GelatoExposure

Gałąź codex-g86-b6209-s25. SHA kodu z NUnit e3f39d34f997a190309e13fa8889986c5240504b.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak modelu i 0 przypadków B6209Tests, bez wyniku odniesienia.
Po zmianie 1 model i 6 przypadków Game.Tests.EditMode.B6209Tests. Próba konsolowa .NET SDK 10.0.404 na kopiach CargoFit i GelatoExposure, z kontrolą przepełnień. Cases.cs zachowuje ciała testów, zastępuje NUnit własnym licznikiem porównań Probe.Equal. PASS 6/6, 112/112 asercji ([log](offline.log)). GIS 77/77 w 165,87 s ([log](gis.log)).

## Dane i wyniki WORKING_VALUE

Minuty symulacji [od, do), temperatury w dziesiątych °C. Pomiary [1430,1440) −179, [1440,1443) −180, [1443,1450) −170.

| ID | Przewóz | Próg | Budżet | Znane minuty ponad próg | Brakujące minuty | Kontrola |
|---|---|---:|---:|---:|---:|---|
| B | [1440,1445) | −170 | 0 | 0 | 0 | nie |
| Z | [1438,1446) | −180 | 4 | 5 | 0 | tak |
| a | [1438,1446) | −180 | 5 | 5 | 0 | nie |

Dla [10,20) i progu −180 pomiary [11,14) −179 i [15,19) −181 dają minimum 3 min i 3 min bez danych. Przy budżecie 2 minimum wystarcza do kontroli, przy 3 pozostaje brak danych bez potwierdzonego przekroczenia. Bez pomiarów minimum 0, brak 10 min. Pusta lista oznacza brak pomiarów, null to błędne dane. Incompatible oznacza niewykonalny kurs, Unknown brak rozstrzygnięcia. Oba blokują ocenę przed walidacją.

## Odtworzenie z katalogu worktree

~~~powershell
dotnet run --project artifacts/codex-g86-b6209-s25/proba/Probe.csproj -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Pliki gry pod game/Assets/_Project to Gameplay/GelatoExposure.cs i Tests/EditMode/B6209Tests.cs oraz ich .meta. Dwa nowe GUID zweryfikowano przez git grep. Pozostałe zmiany obejmują STATUS.md i katalog tej próby z raportem i logami.
Unity UNVERIFIED. Bez build_world, integracji i zmian wizualnych. Lider po zebraniu fali uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 6 przypadków w XML zgodnie z D107.
