# Spójność tras etapów 2–6
Na gałęzi `codex-route-conn-26-s25` sprawdzono 82 kafle na PBF 2026-11-08 zgodnym z SHA-256 manifestu. Dla każdej kolejnej pary punktów audyt sprawdza osiągalność na skierowanym grafie po przycięciu, filtrach i korektach generatora.

| Etap | Trasy przed | Po rozszerzeniu okna | Trasy po | Odcinki przed | Odcinki po |
|---|---:|---:|---:|---:|---:|
| 2 · DW678 | 9/13 | 11/13 | 13/13 | 22/26 | 25/25 |
| 3 · DK65 | 12/23 | 23/23 | 23/23 | 12/23 | 23/23 |
| 4 · DW676 | 4/8 | 6/8 | 8/8 | 23/32 | 32/32 |
| 5 · DK8 | 17/17 | 17/17 | 17/17 | 68/68 | 68/68 |
| 6 · DW670 | 6/21 | 21/21 | 21/21 | 15/42 | 42/42 |
| **Razem** | **48/82** | **78/82** | **82/82** | **140/191** | **190/190** |

W tools/worldgen/osm_extract.py rozszerzono okno WGS84 z [22.60, 53.05, 23.32, 53.50] do [22.44, 53.02, 23.37, 53.66], zaokrąglając zmierzone skrajne współrzędne kafli na zewnątrz. Przywróciło to 30 pełnych tras. Cztery korekty w Data/Regions/<kafel>/route_endpoints.json:
- dw678-01 — początek przesunięto o 14,5 m na tym samym brzegu kafla z way 525178667 na jezdnię DW678 o właściwym kierunku, way 234945475. Uaktualniono oczekiwany wjazd w tests/gis/test_d67_etap2.py.
- dw678-04 — usunięto via n5893213420. Oba końce leżą na tej samej skierowanej krawędzi DW678 (way 556063115). Przejazd start → koniec jest możliwy.
- dw676-suprasl-02 — via[2] n12786316250 → n5693593656 na DW676, przesunięcie 261,8 m. Oba sąsiednie odcinki mają ścieżkę.
- dw676-suprasl-05 — via[1] n9788288978 → n322526586 na DW676, przesunięcie 284,4 m. Oba sąsiednie odcinki mają ścieżkę.

Dowody: before.json, coverage.json, after.json (węzły i wyniki odcinków), audit.py, tests.log. Cztery zestawy budżetowe i testy etapów 2–6: 117 passed, 76,28 s. Postęp w STATUS.md. Przejazd zestawem, zakazy skrętów i obraz High clear/overcast pozostają UNVERIFIED. Bez Unity, build_world i ingest.
Lider po integracji: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-route-conn-26-s25/audit.py verify.json`. Oczekiwany kod 0.
