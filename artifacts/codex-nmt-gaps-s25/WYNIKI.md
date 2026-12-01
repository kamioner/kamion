# Wyniki NMT dla fali 19

Gałąź `codex-nmt-gaps-s25`. Prywatny pełny `build_region --region dw669-bacieczki --offline-index` nadal kończy się kodem **1**. Przed zmianą zgłaszał dwie brakujące próbki. Po zmianie wskazuje punkt w jezdni. Nie powstał nowy heightmap ani terrain.json dla tego kafla.

| EPSG:2180 (E, N) | Położenie | Pomiar |
|---|---|---|
| 772862, 594364 | 13 m za zachodnią granicą kafla, w marginesie | al. Jana Pawła II, 2,303 m od osi OSM i 3,377 m od osi BDOT10k przy szerokości nawierzchni 10 m. W obrysie jezdni. |
| 773044, 594269 | wewnątrz kafla | 6,504 m od osi OSM, 6,218 m od osi BDOT10k przy szerokości 5 m. Poza jezdnią. |

Obie komórki są wewnętrznymi NoData z ośmioma poprawnymi sąsiadami w ASC 76753_1291790_N-34-107-C-a-2-3, rocznik 2022. Godło jest w obu tabelach etapu 1. Brak dowodów na szczelinę między arkuszami.

Generator offline sprawdza godło, rozmiar i obrys drogi także w marginesie. Zamknięte składowe 8-spójne do 16 próbek poza jezdnią uzupełnia z pierścienia oryginalnych sąsiadów (IDW). W terrain.json zapisuje liczbę i bbox każdej naprawy. Testy syntetyczne i cztery zestawy budżetowe przeszły (72/72).

Audyt 58 kafli z marginesem 32 m: braki na 6, pełne pokrycie na 52. Etap 1: 1/14, etap 2: 2/13, etap 3: 3/23, etap 4: 0/8. Najwięcej na dk65-grajewo-01: 368 węzłów w 68 składowych, największa 9. Dla etapów 2–4 wybrano najnowszy lokalny wpis manifestu dla godła, ponieważ plany nie mają cache.csv. Audyt mierzy pokrycie, kwalifikację drogową sprawdzono na Bacieczkach.

Zmiany: tools/worldgen/{build_region,terrain}.py, tests/gis/test_wave_offline.py, STATUS.md i dowody obok raportu (audit.csv, audit.py, audit.log, roads.py, roads.log, build.log, tests.log). Bez Unity, visual-qa, build_world i pobierania danych.

Lider: rozstrzygnąć, czy ochrona jezdni obowiązuje w odcinanym marginesie. Przy obecnej regule wznowienie wymaga poprawnej źródłowej wysokości dla pierwszego punktu. Komenda odtworzenia w tej kopii: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/build_region.py --region dw669-bacieczki --offline-index`.
