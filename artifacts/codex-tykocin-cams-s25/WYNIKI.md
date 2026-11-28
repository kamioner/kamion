# Odbiór kamer builda #11

- Gałąź `codex-tykocin-cams-s25`. Zmiana skryptów w commicie `16238c82a`.
- Fala 15 renderowała w Tykocinie trzy ujęcia pomnika i pomijała `knyszyn-w` oraz `dk65-07`. Fala 16 wybrała na `dk65-07` dwie inne kamery i pominęła pozostałe dwa kafle. Pokrycie wskazanych kamer w każdej z tych macierzy wynosiło **0/6**. Macierz odbioru builda #11 ma **6/6**, czyli planowo **12 PNG na fazę** w High PC clear i overcast.
- `build_world.py` pobiera pozycje i opisy kadrów z `control_cameras_place.authored.json` (autorskie nadpisania poza sekcją YAML). Zapisuje je do `generated/control_cameras.json`. `RegionImporter` i `WorldSceneBuilder` wypiekają kamery do scen, a `visual-qa.ps1 -Cameras` przekazuje wybór do `VisualQaRunner`. Import zamienia podkreślenia na łączniki, a filtr uznaje obie pisownie. Audyt potwierdził **6/6** definicji w obu warstwach danych.
- Zmieniono `artifacts/build11-s25/README.md` i `measure.ps1`, dodano `vqa-accept.ps1`. Skrypt korzysta z zaimportowanych scen i po każdym renderze sprawdza, czy powstał świeży, niepusty PNG dla każdej kamery. `STATUS.md` dokumentuje kolejne kroki.
- **162 testy GIS przeszły**, w tym `test_ring_0231.py` i cztery wymagane pliki budżetowe. Dowody w [pytest.log](pytest.log) i [camera-audit.log](camera-audit.log). Oba skrypty przeszły kontrolę składni, a etap `VisualQA` przeszedł podgląd faz `before` i `after`.
- Odbiór obrazu pozostaje **UNVERIFIED**. W tym zadaniu pominięto uruchomienie Unity, regenerację, import i przegląd nowych PNG. Istniejące definicje kamer wystarczyły do przygotowania macierzy.

Po integracji uruchom na zaimportowanych scenach High. Użyj wersji bazowej dla `before` i wersji buildu #11 dla `after`. Obejrzyj pary PNG według kryteriów w README.

```powershell
pwsh artifacts/build11-s25/measure.ps1 -Steps VisualQA -VisualPhase before
pwsh artifacts/build11-s25/measure.ps1 -Steps VisualQA -VisualPhase after
```
