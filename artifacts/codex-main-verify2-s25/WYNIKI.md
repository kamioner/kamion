# Weryfikacja main po scaleniach 29.11

Gałąź `codex-main-verify2-s25`. Wejściowy SHA lokalnego `main` i worktree to `0fa41282fbab94c56cef7836e1fc003899007c01`. Unity 6000.3.28f1, cel Win64. Prefab TRAKT wygenerowano przez `Game.Editor.Setup.TruckAssetBuilder.BuildBatch`.

## Wynik przed poprawkami i w stanie końcowym

| Zestaw | PASS | FAIL | SKIP | Inconclusive | Razem |
|---|---:|---:|---:|---:|---:|
| EditMode Win64 | 1662 | 0 | 105 | 0 | 1767 |
| PlayMode Win64 | 217 | 0 | 17 | 0 | 234 |
| Cztery bramki GIS | 62 | 0 | 0 | 0 | 62 |

Pełne przebiegi Unity bez filtrów zakończyły się kodem 0. Lista poprawek jest pusta. Jedyny pomiar testów dotyczy kodu wejściowego, który jest także kodem końcowym. EditMode pominął 105 przypadków wymagających zasobów świata spoza Git. PlayMode pominął 9 przypadków wymagających scen świata i 8 przechwyceń uruchamianych na żądanie. Wszystkie 4 testy `NavMapSourceTests` przeszły. Rozpiska pominięć znajduje się w [podsumowaniu NUnit](before/nunit-summary.txt).

Skan logów wykazał 0 błędów kompilacji C# i shaderów gry. Trzy ostrzeżenia o kompilacji wygenerował `FenceShaderFallbackTests`, który celowo importuje niepoprawny shader. Smart App Control blokował ładowanie części DLL z pamięci podręcznej Burst JIT. Unity ukończyło oba przebiegi. [Skan logów](compile-scan.txt) · [Raporty XML](before/tests/) · [Logi Unity](before/logs/) · [Bramki GIS](before/pytest-gis.log)

## Visual QA High PC

Import `WorldC_High` użył 64 istniejących GLB High dla `bialystok-industrial-c`. Wszystkie 64 SHA-256 odpowiadały manifestowi. PBR Medium miał 233/233 plików generowanych z dostępnych wejść. [Log importu](before/logs/import-world.log) · [SHA-256 wejścia](before/world-input-sha256.csv) · [Kontrola PBR](before/materials-check.log)

Obejrzano 24 PNG 2340 × 1080, po 6 kamer clear i overcast w każdym z dwóch przebiegów. Maksymalny znormalizowany RMSE między odpowiadającymi sobie kadrami wyniósł 0,0000737786. Nie było dostrzegalnej różnicy między powtórzeniami ani różowych materiałów. Wiadukt i układ wlotów Putry odniesiono do ortofotomapy GUGiK. W porównaniu ze zdjęciem CC0 7197 (Rakoon, Wikimedia Commons, ADR 0070) elewacja JRG2 wyszła bardziej niebieska, a tuje tworzą regularniejszy rytm. To obserwacja wyglądu dla wybranego kadru i pogody. [Pierwsze kadry](before/visual/) · [Powtórzenie](after/visual/) · [Podglądy](previews/) · [Porównanie RMSE](visual-compare.csv) · [Referencje](references/)

## Zakres i dalszy krok

Poza pomiarem pozostają testy scen wymagających pełnego importu świata oraz build standalone Win64 i jego warianty shaderów. Lider może domknąć testy świata po imporcie scen wydaniowych, uruchamiając po zajęciu slotu heavy `pwsh scripts/test.ps1 -Platform All -BuildTarget Win64`.

Zmienione pliki w Git to `STATUS.md` i niniejszy raport. Dowody są w `artifacts/codex-main-verify2-s25/` w worktree oraz w głównym katalogu artefaktów.
