# Fala 21 · PRG, paczki powiatowe i cache CC0

- Gałąź `codex-prg-wave21-s25`. Kontrola PRG i paczek w `Assert-WaveInputs` na wszystkich kaflach: **21/23 → 23/23**. Luki w `dk65-grajewo-22` i `dk65-grajewo-23`: 3 457 873 i 4 426 088 m² → 0. Rdzenie leżą w 2004. Powiat ełcki (2805) pokrywa odpowiednio 3 476 315 i 4 449 588 m² pierścieni. [Przed](prg-przed.txt) · [Po](prg-po.txt) · [Pomiary](pomiary.txt)
- Pobrano BDOT10k GPKG z `OT_ADJA_A`, LoD1 2024 i LoD2 2017 z GUGiK dla 2805. Trzy ZIP-y, **70 136 918 B**, SHA-256 w manifestach i CRC wszystkich wpisów poprawne. Wspólny wycinek PRG WFS dla 2004 i 2805 usuwa szczelinę między wersjami granic w paczkach BDOT10k. [Paczki](paczki.txt) · [WFS](prg-wfs.xml)
- Zmieniono `Data/Admin/powiaty_prg*.geojson` (rozszerzenie i nowy wycinek), cztery manifesty w `Data/SourceManifests`, `tools/worldgen/extend_prg_bdot.py`, plan etapu 3 i tabelę paczek (**78 → 96** wierszy), test etapu 3, ADR 0219, `docs/LICENSES.md` i `STATUS.md`. [Inwentarz](inwentarz.txt)
- Wynik testów: **63/63** budżetowe i **296/296** PRG oraz etap 3. Pełna bramka nadal wymaga integracji etapów 1–2 (pierwszy błąd katalogu dla `dw669-bacieczki`), dwóch arkuszy NMT 2025 (`N-34-94-D-a-3-3`, `N-34-94-D-c-1-1`) i 10 map CC0. Bez Unity, `build_world` i visual QA zgodnie z zakresem. [Budżety](budzety.txt) · [Testy PRG](testy-prg.txt) · [Wejścia](inputs.txt) · [Zależności](kotwice.txt)
- Dla lidera: po integracji commitów przenieść `Data/raw/gugik-wave21` z tego worktree pod tę samą ścieżkę w docelowym checkoucie. Po uzupełnieniu pozostałych wejść uruchomić `pwsh -NoProfile -File artifacts/regen-wave-21-s25/prepare.ps1 -Wave20Accepted`.

## Braki CC0
Brakuje **10/80** plików. Poniżej źródło i licencja z `art-source/world/cc0/cc0_manifest.json`. Żadnego z nich nie pobrano. [Audyt offline](cc0.txt) · [Ścieżki i SHA-256](cc0-braki.csv) · [Licencja Poly Haven](https://polyhaven.com/license)

- `cobblestone_03_diff_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_03/cobblestone_03_diff_2k.jpg)
- `cobblestone_03_nor_gl_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_03/cobblestone_03_nor_gl_2k.jpg)
- `cobblestone_03_rough_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_03/cobblestone_03_rough_2k.jpg)
- `cobblestone_03_ao_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_03/cobblestone_03_ao_2k.jpg)
- `cobblestone_03_disp_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_03/cobblestone_03_disp_2k.jpg)
- `cobblestone_floor_08_diff_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_floor_08/cobblestone_floor_08_diff_2k.jpg)
- `cobblestone_floor_08_nor_gl_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_floor_08/cobblestone_floor_08_nor_gl_2k.jpg)
- `cobblestone_floor_08_rough_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_floor_08/cobblestone_floor_08_rough_2k.jpg)
- `cobblestone_floor_08_ao_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_floor_08/cobblestone_floor_08_ao_2k.jpg)
- `cobblestone_floor_08_disp_2k.jpg` · polyhaven · CC0 1.0 · [URL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cobblestone_floor_08/cobblestone_floor_08_disp_2k.jpg)
