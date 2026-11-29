# R-P1-1 — źródła mapy nawigacji KNAV

**Wynik.** KNAV v2 zapisuje pochodzenie dróg, obrysów i trasy startowej. Gra czyta również v1. Eksport zachowuje drogi i trasę wraz z danymi mieszanymi oraz obrysy OSM. Pomija samodzielne obrysy BDOT10k. Manifest podaje źródła, liczbę pominiętych obrysów, hashe wejścia i wyjścia oraz pełną atrybucję GUGiK.

**Warunki.** Art. 40a ust. 2 pkt 1 lit. h Pgik przewiduje bezpłatne udostępnianie BDOT10k, a art. 40c ust. 3 i 5 wymagają podania źródła w publikowanych opracowaniach i wyłączają wydawanie indywidualnej licencji dla tych danych. GUGiK opisuje BDOT10k jako dostępne do dowolnego wykorzystania. §4.4(d) ODbL wyklucza treści o niezgodnych warunkach. W sprawdzonych warunkach nie znaleziono nakazu wydzielenia szerokości. §4.6 obejmuje też rekordy mieszane, gdy wchodzą do bazy pochodnej. Wydzielenie samodzielnych obrysów opiera się na §4.5(a). [Pgik](https://eli.gov.pl/api/acts/DU/2026/1389/text/O/D20261389.pdf) · [GUGiK, rozdz. 3.2.2](https://opendata.geoportal.gov.pl/PublikacjeGUGiK/2021/GUGiK_2021_Praktyczne_Aspekty_Infrastruktury_Danych_Przestrzennych_w_Polsce_cz2_6MB.pdf) · [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/)

| Region próbny | Rekordy obrysów w grze → ZIP | Drogi mieszane zachowane | Rozmiar KNAV v1 → v2 → ZIP (B, wpis bez kompresji) |
|---|---:|---:|---:|
| Białystok Industrial C | 639 → 50 | 425 z 646 | 102 687 → 103 973 → 40 336 |
| Tykocin | 931 → 87 | 129 z 166 | 85 594 → 86 692 → 25 876 |

**Dowody.** Na tych samych wejściach v1 i v2 mają identyczną zawartość po zdjęciu znaczników. ZIP powtórzony bajt w bajt (619 173 B, 8 plików danych). Śledzone Assets zawierają 54 KNAV v1 i 54 KRTG v2. Próba eksportu tych KNAV v1 poprawnie zakończyła się błędem. Dowody w `compare.log`, `measure.log`, `legacy.log`, `manifest.json` i `proba.zip`. Python 140/140 PASS, w tym cztery bramki GIS (`test-regressions.log`).

**Zmienione pliki.** `tools/ui/build_nav_map.py`, `scripts/export-odbl-derivative.py`, `NavMapData.cs`, `NavMapSourceTests.cs` z `.meta`, `tests/dist/test_export_odbl_derivative.py`, `tests/gis/test_effective_graph_readers.py`, `docs/12_DYSTRYBUCJA_PC.md`, `docs/LICENSES.md`, ADR 0356 i `STATUS.md`.

**Otwarte.** EditMode, Unity, High clear/overcast i oględziny PNG oraz zgodność z wydaniem mają status **UNVERIFIED**. Produkcyjne Assets czekają na generację v2 w fali. KRTG i JSON są kopiowane. Odbiór danych mieszanych, LoD i innych warstw pozostaje **LEGAL_REVIEW_REQUIRED**. Oferta R-P0-2 pozostaje do uruchomienia.

**Następny krok lidera.** Po integracji wygenerować v2 przez `cmd /c <wgpy.cmd> tools/ui/build_nav_map.py --region <id>` dla regionów wydania. Po zdobyciu slotu heavy wykonać `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.NavMapSourceTests` i visual QA High clear/overcast przed i po, z oględzinami PNG. Wyeksportować z kopii Assets tego samego buildu przez `cmd /c <wgpy.cmd> scripts/export-odbl-derivative.py --assets-root <Assets> --output <zip>` i zweryfikować manifest przed publikacją.
