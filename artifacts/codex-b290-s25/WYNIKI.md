# B-290 · odbiór offline

Gałąź `codex-b290-s25`, baza `f6acd79f1`, poprawka walidatorów `8f185dc65`. Na podstawie ADR 0083 i wiersza B-290 z rundy 13 oba walidatory inwentaryzują siatki po imporcie FBX. Do limitu LOD wchodzi również każda niezadeklarowana siatka. Bryły z sekcji `collision` mają osobną kontrolę obecności, typu i liczby trójkątów. Wspólny test dopuszcza korzenie i kotwice typu `EMPTY`. Poprawny TRAKT LOD2 przeszedł także z dwiema pustymi zwrotnicami w `objects`.

| Próba w Blenderze 4.2.16 LTS | TRAKT LOD0 przed → po | Naczepa LOD0 przed → po |
|---|---|---|
| Eksport repozytorium | 107 193 → 107 193, PASS → PASS | 88 984 → 88 984, PASS → PASS |
| Kopia FBX z `COL_B290_EXTRA` | 107 193 → 107 194, PASS → FAIL | 88 984 → 88 985, PASS → FAIL |
| Wpis usunięty tylko z manifestu | 68 478 → 107 193, PASS → FAIL, `CAB_Body_LOD0` 38 715 tris | 60 580 → 88 984, PASS → FAIL, `CHASSIS_LOD0` 28 404 tris |

W obu kopiach dodatkowa siatka jest wskazana z nazwy i ma 1 trójkąt. Kody wyjścia zmieniły się z 0 na 1 w próbach negatywnych. Poprawne LOD1/LOD2 zachowały sumy. TRAKT 43 000 / 17 787, naczepa 24 498 / 7 909. Cztery bramki GIS przez `wgpy.cmd` dały 77/77. Pełne logi Blendera są w plikach `{exterior,trailer}-{before,after}-{clean,extra,omitted}.log`. [Wynik testów GIS](pytest-gis.log)

![Wyniki Blendera przed poprawką](walidacja-before.png) ![Wyniki Blendera po poprawce](walidacja-after.png)

Obejrzane klatki referencyjne `truck-side` i `trailer-side` pochodzą z archiwum `codex-redo-runner-s25/runs/build12-redo2/vqa/before/monki-e`. To materiały High sprzed zadania. Nowe klatki Unity, import i testy w Unity pozostają do odbioru przez lidera.

![Archiwum High clear](archiwum-high-clear.png) ![Archiwum High overcast](archiwum-high-overcast.png)

Zmienione pliki to `tools/blender/truck/exterior/check_export.py`, `tools/blender/truck/trailer/check_export.py`, `STATUS.md` oraz raport i dowody w tym katalogu. Kopie testowe można odtworzyć przez `blender -b --factory-startup --python-exit-code 1 --python artifacts/codex-b290-s25/fixture.py -- artifacts/codex-b290-s25/fixtures`. Unity i generator świata pozostały wyłączone, a eksporty i manifesty źródłowe zachowano. Kafle do odświeżenia — brak.

Po publikacji #12 lider sprawdza `git log --first-parent --oneline f6acd79f1..codex-b290-s25` i integruje gałąź. Kontrola Unity po zajęciu slotu heavy obejmuje `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter TraktManifestTests` oraz PlayMode z filtrami `TraktTruckRigTests` i `TrailerCargoSwapTests`. Dla porównania kadrów wykonać `pwsh scripts/visual-qa.ps1 -Scene World_monki-e_High -BuildTarget Win64 -Pc -Width 1920 -Height 1080 -Tier High -Lighting clear -OutputDir artifacts/codex-b290-s25/unity-after-clear` i powtórzyć dla `overcast` w oddzielnym katalogu. Obejrzeć `truck-side` i `trailer-side` i zwolnić slot.

Propozycja wiersza dla lidera

`| B-290 | P1* | ODBIÓR OFFLINE PASS | TRAKT i naczepa wykrywają siatkę spoza manifestu po nazwie i liczbie tris. Poprawne FBX i kotwice PASS. Kontrola Unity po #12. | `
