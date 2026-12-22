# Etap 3 Podlasia — plan KTL · codex-etap3-plan-s25

Gałąź `codex-etap3-plan-s25`, commity `8aa98dc579` i `733f04305c`. Plan i uruchomienie kolejki, bez Unity (D107) i bez `build_world`. Jakość KTL względem scen etapu 1–2 pozostaje otwarta: jakosc3 zakończyła się warunkowo.

## Liczby kafli (zmierzone)

Siatka ADR 0203, komórka 2048 m, województwo z `Data/Admin/powiaty_prg_podlasie.geojson` (tylko TERYT `20*`). Powierzchnia woj. 19721,4 km². [inventory.json](inventory.json)

| Zbiór | Liczba |
|---|---:|
| Komórki siatki przecinające województwo | 4927 |
| Etap 1–2 `Data/Regions/podlaskie-*` | 573 |
| Siatka minus 573 | 4354 |
| Sceny nazwane na tej samej komórce (np. `knyszyn-w` = `podlaskie-091-108`) | 218 |
| **Etap 3 do eksportu KTL** (minus 573 i sceny nazwane) | **4136** |
| Lokalnie gotowe (NMT + BDOT + OSM) | 29 |
| Zablokowane brakiem danych | 4107 |
| Brak NMT / brak BDOT (kafel może mieć obie przyczyny) | 4107 / 2187 |

ADR 0546 podaje 5065 kafli jako hipotezę; pomiar siatki to 4927. Lista: [etap3-tiles.txt](etap3-tiles.txt). Eksport pomija 218 komórek ze sceną, żeby nie kłaść KTL na istniejący kafel-scenę. Gdyby brać wyłącznie „siatka minus 573”, zostałoby 4354.

NMT lokalnie: 370 arkuszy `.asc`. BDOT lokalnie: powiaty 2001, 2002, 2004, 2007, 2008, 2011, 2013, 2014, 2061. [ready-summary.json](ready-summary.json), [ready-tiles.txt](ready-tiles.txt).

Szwy: 956 par krawędzi etap 3 ↔ `podlaskie-*` etapu 1–2; 318 par etap 3 ↔ scena nazwana. Jedyny sąsiad etapu 3 przy `knyszyn-w` to `podlaskie-090-108` (dziś BLOCKED, brak NMT). [seams.json](seams.json)

## Próba eksportu 3 kafli

Katalog lokalny `probe/`, nie F:. Czas partii 43,264 s (w tym parse OSM unii ~35,963 s WORKING_VALUE). Żaden plik nie przekroczył 2 MB. [manifest.json](probe/manifest.json), [last-run.json](probe/last-run.json), kontrola `tools/worldgen/ktl/check_offline.py`.

| Kafel | Bajty | SHA-256 | Czas po preload OSM |
|---|---:|---|---:|
| podlaskie-074-094 | 1 346 207 | `1a8abb65dd8d1cbb1ff0153df69b049259275c51f299eb25bb134c101f3cb13c` | 2,328 s |
| podlaskie-075-094 | 1 268 572 | `e05fdbde656978f79c82be1286c5aa63e6a13758cf18e4a6ed750bc0861053ed` | 2,414 s |
| podlaskie-077-093 | 1 195 364 | `bc4ebcf24e48c848fc0cedcb693bab443289903522a79f6c6768bced5ed7512b` | 2,559 s |

Średnia 1 270 047,67 B. Sekcje: 1 GRF1, 2 obrysy, 3 działki, 4 NMT, 5 punkty, 7 IDX1. Bez koloru. Graf v1 to uproszczony GRF1 z OSM, nie pełny NET1 (kafle etapu 3 nie mają wpisu w `REGIONS`).

Szacunek WORKING_VALUE przy średniej z trzech kafli wiejskich (miasta już są scenami):

| Miara | Wartość |
|---|---|
| 4136 × średnia | 5,253 GB |
| 4136 × 2 MB (sufit celu) | 8,272 GB |
| 4354 × średnia (gdyby bez wyłączenia scen nazwanych) | 5,530 GB |
| Czas pełnej listy, 42 partie × parse + 2,434 s/kafel | 3,22 h |
| 29 gotowych kafli | ~107 s |
| Wolne F: | 3,4 TB |

Czas pełnej partii 100 kafli na kompletnych danych: UNVERIFIED. F:\kamion-archiwum\ktl-podlasie nie było zapisywane w tym zleceniu.

## Luki jakości do scen etapu 1–2

Źródła: jakosc3 (warunkowo, kafel 1 940 119 B, generowanie <3 ms po inicjalizacji biblioteki) i swiat-runtime. Karty `codex-ktl-q4-01`…`09-s25`, jedna luka na kartę, kamery `dk65_polna`, `dk65_fields_nw`, `goniadzka_above`, High clear i overcast.

1. Tekstury nowych prototypów (barwy WORKING_VALUE).
2. Pełne znaki drogowe.
3. Roślinność (płaskie korony, brak tree_floor, puste pobocze).
4. Pola i działki (pasy, faliste granice).
5. Szwy KTL–scena (`knyszyn-w` \| `podlaskie-090-108`) i KTL–kafel etapu 1–2 (`podlaskie-056-111` \| `podlaskie-057-111`).
6. Cienie i osadzenie drzew.
7. Przewody linii.
8. Pobocze i rów.
9. Wloty skrzyżowań.

## Kolejka

`C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\queue.txt`: po istniejących wpisach dopisano q4-01…09, eksport 001–010, `codex-ktl-auto-s25`. Reszta 32 kart (011–042, ostatnia 36 kafli) w `later-ktl.txt`. Auto dopisuje 10 i odtwarza siebie przez `artifacts/codex-etap3-plan-s25/dispatch.py`.

Pierwsze 10 partii eksportu: tylko 6 z 1000 kafli ma dziś lokalne dane (partie 001–005: 0 gotowych). Karty zapiszą BLOCKED bez pustego `.ktl`. Masowy eksport wymaga najpierw NMT i brakujących paczek BDOT.

C# `KtlReader` ma katalog `<HHIIIII>`; writer `schema.py` ma `<7I`. Kontrola kart idzie przez `schema.decode` / `check_offline.py`. Uzgodnienie czytnika zostaje dla lidera przed runtime.

Jeśli karta q4 zmieni format, podnosi wersję generatora w manifeście; ponowny eksport tylko zmienionych kafli.

## Testy

- `tests/gis/test_ktl_export_batch.py`: 2 passed in 56,12 s. [pytest-export.log](pytest-export.log)
- Budżet GIS (0221, 0238, world_v31, hero_bridge): 77 passed in 70,07 s. [pytest-budget.log](pytest-budget.log)

## Pliki w gałęzi

- `tools/worldgen/ktl/grid.py`, `export_batch.py`, `check_offline.py`
- `tools/worldgen/ktl/schema.py` (`decode`)
- `tests/gis/test_ktl_export_batch.py`
- `STATUS.md`

## Czego nie zrobiono

Unity, visual-qa, build_world, zapis KTL na F:, pozyskanie NMT/BDOT, karty 17/18/20 (lider kolejkuje osobno), uzgodnienie KtlReader z writerem, pełny NET1.

## Następny krok lidera

1. Scalić `codex-etap3-plan-s25`, żeby worktree kart miały `export_batch.py` i `check_offline.py`.
2. Pozyskać NMT i BDOT brakujących powiatów, potem `--check`.
3. Uruchomić karty q4 przed eksportem.
4. Nie startować masowego eksportu 001–005, dopóki `--check` nie pokaże ready; inaczej partie skończą się samym BLOCKED.

```
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ktl/export_batch.py --check --ready 3
```
