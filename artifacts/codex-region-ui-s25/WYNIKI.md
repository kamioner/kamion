# Regiony w menu Boot

Gałąź `codex-region-ui-s25`. Kod i testy kończy commit `42de3b1be`.

| Pomiar | Przed | Po |
|---|---:|---:|
| Polskie pary nazwa i opis w danych menu | 0 | 96 |
| Korytarze z etykietą etapu w danych menu | 0 | 7 |
| Wpisy w bieżącym katalogu gry | 54 | 54 |

Etapy 1–6 zawierają kolejno **14, 13, 23, 8, 17 i 21** kafli. Maksymalna długość nazwy to 34 znaki, a opisu 37 znaków. Dane tras oznaczają **5 odcinków przejazdowych** i **91 kandydatów do startu**. Odbiór startów po imporcie pozostaje **UNVERIFIED**. Teksty oparto na planach etapów i lokalnych pomiarach dróg oraz migawce OSM z 8.11.2026 (© OpenStreetMap contributors, ODbL 1.0).

- `Data/Plans/region_menu.authored.csv` zawiera teksty dla wszystkich kafli. Przykład to „DW669 — Bacieczki” z opisem „Ul. Narodowych Sił Zbrojnych”.
- `scripts/export-region-catalog.py` i `artifacts/regen-wave-{19..24}-s25/catalog.py` wczytują teksty zgodnie z kolejkami. Zapis wymaga scen Low i Tile, trasy i grafu. `region_catalog.json` opisuje tę procedurę w nocie.
- `RegionCatalog.cs`, `GameBootstrap.cs` i `BootMenu.cs` pokazują opis oraz grupę etap/korytarz. Górne strzałki zmieniają korytarz, dolne przewijają jego odcinki. Boot osobno oznacza odcinki przejazdowe i regiony pominięte w buildzie. Kontrakt opisano w ADR 0229.
- `test_region_catalog_0267.py`, `RegionSelectTests.cs` i `StartMenuFlowTests.cs` sprawdzają rejestrację, odczyt danych i nawigację. Python **67/67 PASS**, w tym **63/63** testy budżetowe. Sześć rejestratorów odmówiło zapisu przed importem. Dowody w [pytest.txt](pytest.txt), [katalog.txt](katalog.txt) i [fale.txt](fale.txt).
- Kompilacja Unity, EditMode, PlayMode i wygląd Boot mają status **UNVERIFIED**. Bez Unity i `build_world` nie było zrzutów High clear ani High overcast przed i po. W tym worktree nie było scen ani tras startowych dla nowych kafli.

Lider może przejrzeć zmiany poleceniem `git diff 3eba42d45..codex-region-ui-s25`. Po integracji i imporcie fali wykonać jej `final.ps1`, który uruchamia rejestrację i korzysta z kolejki slotów przy operacjach Unity. Przed odbiorem uruchomić testy Unity w slocie heavy i obejrzeć Boot w buildzie z zaimportowanym etapem.
