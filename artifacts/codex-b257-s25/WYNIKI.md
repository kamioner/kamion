# B-257 · obrysy autorskie w masce CHM

**Status: gotowe offline.** Gałąź `codex-b257-s25`, baza `18edbd96a`, zmiana generatora `1b71602b4`. W raporcie rundy 12 i w historii repozytorium pozycja była otwarta.

Maska obejmuje sumę obrysów `OT_PTLZ_A` i autorskich `tree_stand` z buforem 40 m. Generator przelicza lokalne `polygons_en` na EPSG:2180 przez dodanie kotwicy regionu i sprawdza środki komórek 4 m. Nakładanie obrysów daje jeden wpis w masce binarnej. Bez pliku BDOT obowiązuje maska autorska, jeśli są wpisy `tree_stand`. Bez obu wejść zachowany jest tryb bez maski, a obecny plik z pustą listą BDOT i bez wpisów autorskich daje maskę zerową. `forest_stand` nadal służy do parametryzacji obrysu BDOT.

## Liczby przed i po

| Wejście | Przed | Po | Różnica |
|---|---:|---:|---:|
| Próba syntetyczna, BDOT z obrysem i oddalony `tree_stand` | 541 | 1 082 | +541 |
| Próba syntetyczna, pusta lista BDOT i `tree_stand` | 0 | 541 | +541 |
| Próba syntetyczna, brak pliku BDOT i `tree_stand` | 1 680 | 541 | −1 139 |
| Dojlidy, zasięg maski z lokalnego źródła BDOT i autorskich obrysów | 114 540 | 140 625 | +26 085 |

Próba syntetyczna uruchomiła pełną ścieżkę zapisu CHM w katalogu tymczasowym na płaskim NMT 100 m i NMPT 112 m. Zliczono komórki z zachowaną wysokością 12 m i pełnym pokryciem. W Dojlidach pomiar dotyczył samej geometrii maski. Zachowano wszystkie komórki objęte bazową maską. W autorskich obrysach bez bufora liczby wynoszą 187 → 18 133 dla `allotment-gardens-north-of-krywlany`, 1 531 → 1 670 dla `wood-north-west-of-the-meadow` oraz 248 → 732 dla `wood-north-of-krywlany-skatepark`.

Obejrzano oba obrazy. Są to mapy offline zasięgu próbkowania. [Przed](maska-przed.png) · [Po](maska-po.png) · [Pomiary i SHA-256 źródła BDOT](pomiary.json) · [Generator dowodów](make-evidence.py) · [Log pytest](pytest.log).

**Pytest przez `wgpy.cmd`** — 109 zaliczonych, w tym ADR 0339 i ADR 0187 oraz wszystkie testy w `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py` i `test_hero_bridge.py`. Pomiar budżetu nowego HLOD Dojlid wymaga przygotowania CHM i odbioru Unity.

## Pliki i przekazanie liderowi

- `tools/worldgen/streetscape/forest_chm.py` łączy obrysy i opisuje regułę maskowania w metadanych. `tests/gis/test_forest_chm_0339.py` sprawdza bufor, nakładanie, translację pierścieni, pusty i brakujący BDOT oraz zachowanie kanałów CHM.
- `docs/adr/0339-las-wysokosc-i-struktura-z-nmpt.md` dokumentuje kontrakt. `STATUS.md` zapisuje kolejne kroki. Źródła obrysów i parametrów pozostają w ADR 0187, ADR 0339 i `Data/Regions/bialystok-dojlidy/overrides.yaml`.
- Unity, przebudowa świata i import pozostają do odbioru po publikacji #12. Brak wersjonowanego CHM dla Dojlid i brak lokalnego cache NMPT WCS dla tego kafla. Kafle do odświeżenia po przygotowaniu CHM obejmują wyłącznie `bialystok-dojlidy`. Żaden z 24 kafli ze śledzonym CHM nie ma wpisu `tree_stand`.
- Po publikacji #12 lider może przygotować w Dojlidach dwa CHM z tego samego lokalnego BDOT, NMT i zapisu NMPT, używając starej oraz nowej maski. Dla każdej wersji po zajęciu slotu `heavy` wykonać `build_world.py --region bialystok-dojlidy` i `pwsh scripts/import-region.ps1 -Region bialystok-dojlidy -BuildTarget Win64`. Wywołać `pwsh scripts/visual-qa.ps1 -Scene World_bialystok-dojlidy -BuildTarget Win64 -Tier High -Lighting clear -Cameras photo_P11-056 -OutputDir <katalog-wersji-clear>` oraz odpowiednik dla `overcast`. Obejrzeć sylwetę koron i ciągłość HLOD na podejściu od Dywizjonu 303, porównać trójkąty oraz draw calle i zwolnić slot. Odbiór Unity pozostaje `UNVERIFIED`.

**Proponowany wiersz backlogu:** `| B-257 | roślinność / maska drzewostanu | Zrobione offline. Maska CHM wykorzystuje BDOT i tree_stand. Dojlidy: +26 085 komórek maski. Po #12 przygotować CHM i sprawdzić HLOD w High clear/overcast. | artifacts/codex-b257-s25/WYNIKI.md | P2* | S |`
