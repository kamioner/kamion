# B-2113 • codex-g45-b2113-s25

W karcie pozostały $p i $q. Według układu sąsiednich klas wybrano game/Assets/_Project/Gameplay/DockTransferShift.cs i Tests/EditMode/B2113Tests.cs pod tym samym _Project, oba z .meta. BACKLOG-S40.md nieobecny.

## Próba WORKING_VALUE

Granica 1440 (północ). CargoFit.Check(Pallets, declared) → Evaluate

| declared | przed | po |
|---|---|---|
| null | Unknown | Unknown |
| None | Incompatible | Incompatible |
| Pallets | Compatible | Ready |

| ID | ekipa | minuty [od, do) | osoby | wynik |
|---|---|---|---|---|
| z | a | 1430–1445 | 3 | trwa, 15 |
| next | A | 1441–1500 | 2 | nierozpoczęta |
| Z | a | 1440–1450 | 2 | trwa, 20 |
| end | A | 1420–1440 | 1 | ukończona |
| b | A | 1439–1442 | 4 | trwa, 8 |

A przekazuje b (8 roboczominut), a przekazuje Z i z (35). ID sortowane Ordinal. Założono stałą obsadę operacji i czasy nieujemne. Każda ekipa występująca na wejściu ma wynik, również przy zerowym obciążeniu. Brak wnioskowania o dostępności pracowników. Błąd danych lub przepełnienie zwraca pusty wynik ze statusem.

## Odtworzenie

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g45-b2113-s25/proba`. SDK 10.0.404, C# 9, kopie CargoFit i DockTransferShift bez atrap. Cases.cs powtarza ciała testów bez atrybutów NUnit, Probe.Equal zastępuje Assert.AreEqual. Log dotnet.log potwierdza 44 asercje, w tym odwrócenie wejścia, bramkę, pustą listę, duplikaty, błędne pola, long.MaxValue i przepełnienia mnożenia oraz sumy.

pytest.log — wgpy.cmd, budget_0221, typology_0238, world_v31 i hero_bridge, 77 zaliczonych w 67,13 s. Unity i NUnit EditMode UNVERIFIED do odbioru fali D107. Bez zmian wizualnych i bez visual-qa. Dowody lokalnie w worktree zgodnie z ograniczeniem zapisu.
