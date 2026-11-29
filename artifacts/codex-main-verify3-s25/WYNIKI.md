# codex-main-verify3-s25 — weryfikacja Win64

Punkt wejścia `aaa76d0c4` zawiera scalenia startup-robust, ui-texts-pl, physics-val, monument-notice i review29-fix. Unity 6000.3.28f1, D3D11. Gałąź `codex-main-verify3-s25`, ostatni commit pomiarów `eb9f32f96`.
Wynik: obie pełne domyślne serie testów, smoke, build i GIS zielone. Statyczny kadr zestawu ma otwartą usterkę opisaną niżej.

| Próba | PASS | FAIL | SKIP |
|---|---:|---:|---:|
| EditMode, target Win64 | 1676 | 0 | 105 |
| PlayMode, target Win64 | 234 | 0 | 17 |
| Cztery wskazane pliki pytest GIS | 62 | 0 | 0 |

- Pominięcia: EditMode — 105 przypadków wymagających importu regionów. PlayMode — 9 przypadków brakujących scen świata i 8 ujęć uruchamianych na żądanie.
- Smoke wliczony w PlayMode: Boot → „Plac testowy” → Boot, PASS (1,741 s), 0 wyjątków. Runtime potwierdził TRAKT i naczepę; Unity ostrzegło o dużych trójkątach siatki `HillRamp`. Dowód w `logs/smoke-boot-drivinglab.log`.
- Generacja Win64: `TRUCK_RESULT: OK` i `TRAILER_RESULT: OK`. Przed → po: brak prefabu → TRAKT 378 890 B. Zasoby wygenerowane pozostały lokalne, pod `game/Assets/_Generated/`.
- Build `BuildWindowsPlayer -noWorld`: 0 błędów C#, 0 błędów shaderów, 107 shaderów i 1835 wariantów w raporcie; 6 ostrzeżeń (5 shaderów oraz brak `WorldC_High`). Boot i DrivingLab; 307 170 715 B, 138 s. Zapisano migawkę ODbL (108 zasobów nawigacji i 7 tekstowych). Build z bezpośredniego wejścia batch odnotował `gitDirty=true` w trakcie pracy edytora; śledzone efekty uboczne Unity przywrócono.
- Visual QA High PC, clear i overcast: 4 PNG przed i 4 po, wszystkie obejrzane. W kabinie wróciły deska i lusterka; estymata trójkątów w kadrze 4 564 → 173 151 w obu pogodach. Statyczny `lab-combo-34` nadal pokazuje samą naczepę (89 012 → 89 039 trójkątów).
- Przyczyna kadru zestawu: scena zapisuje pozycję ciągnika (z = -180 m) dla lokalnego `fileID 5454062954503512620`; świeży prefab z poprawnym GUID ma root `fileID 2564560256292841170`. W PlayMode `DrivingLabBootstrap` odnajduje pojazd i ustawia go przy starcie. Testy sprawdzające GUID nie wykrywają utraconego override'u. Zapisano diagnozę bez edycji wspólnej sceny.
- Dowody: `tests/*.xml`, `logs/*.log`, `before/`, `after/`, `before-after-{clear,overcast}.png` oraz raporty playera. Śledzone pliki zmienione w zadaniu: `STATUS.md` i ten raport. Poza zakresem przebiegu pozostały import regionów, player z regionami i Android.
- Dla lidera: odtworzyć problem na świeżym worktree przez `TruckAssetBuilder.BuildBatch`, potem `pwsh scripts/visual-qa.ps1 -BuildTarget Win64 -Scene DrivingLab -Tier High -Pc -Lighting clear -Cameras lab-combo-34` pod slotem heavy. Pokryć testem pozycję instancji w scenie otwartej w EditMode po świeżej generacji.
