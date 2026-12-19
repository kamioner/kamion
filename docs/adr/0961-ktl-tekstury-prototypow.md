# ADR 0961 — Tekstury prototypów laboratorium KTL

19.12.2026, zlecenie `codex-ktl-q4-01-s25`. Luka D104 / ADR 0546 po rundzie jakości 3: 50 prototypów z `props.txt` miało barwy WORKING_VALUE bez albedo.

## Decyzja

Laboratorium KTL (`tools/tilelab/quality`) i `PointRenderer.ValidateLibrary` wymagają dla każdego prototypu map albedo, normalnej i roughness. Mapy składa `pack_props.py` do `artifacts/<zadanie>/library/`, poza budżetem kafla. Format KTL1/KTLR zostaje bez zmian, więc wersja generatora w manifeście kafla nie rośnie i nie ma ponownego eksportu kafli.

Kolejność źródeł albedo: mapa osadzona w lokalnym GLB, potem istniejąca tekstura projektu, potem skan CC0 Poly Haven już wpisany w `docs/LICENSES.md`. Brakujące normalne i roughness powstają z luminancji albedo (siła 2,4 WORKING_VALUE). Mapy Fab zostają wyłącznie w `artifacts/`.

Oświetlenie laboratorium jest gamma. Atlasy `furniture_*` przycinają się przy jasności bliskiej 255, więc pigmenty z `streetscape/materials.py` są WORKING_VALUE i nakładane po wczytaniu albedo. `MAX_SIZE` map biblioteki = 512 WORKING_VALUE.

## Pomiar knyszyn-w

Kafel `detail.ktl` 1 940 119 B, SHA256 `ba695506e2936302048a7ff149915997f3f1e8cd751c2fb4124fb859d0e8d27a`. Biblioteka: 50 prototypów, 56 materiałów, `missing=0`, `library_sha256=e855036802a14db030188fcbddc6ee772f9a85280440fd73af4809440b510aad`. Źródła materiałów: GLB 28, lokalne 13, CC0 14, wygenerowane 1. High 1920×1080, GPU `NVIDIA GeForce GTX 1070`. Przed: `load_ms=284.848`. Po pigmencie: `load_ms=308.568`. 12 345 instancji, pominięte 0.

Na kamerach `dk65_polna`, `dk65_fields_nw` i `goniadzka_above` słupy, pylon, latarnie, słupki i bele mają czytelniejszą barwę materiału niż przed. 15 pojazdów kafla leży przy E 942,9–986,3 i N −675,1–−509,4; najbliższy do `dk65_polna` jest 1 155,7 m i żaden nie wpada w stożek 40° tych trzech kamer. Ziarno bel na `dk65_fields_nw` (najbliższa 439,7 m) nie jest czytelne; czytelna jest barwa słomy. Laboratorium nadal nie ma przewodów, cieni i pobocza sceny etapu 1–2.
