# Parametry zagród i audyt `Village.cs` dla karty `q10-04`

> **Data:** 2026-12-22 · **Gałąź:** `helium-wsie-parametry-s25` · **Karta docelowa:** [`docs/ktl-q10/04.md`](../ktl-q10/04.md)  
> **Źródło danych:** [`zagrody-podlasie-dane.md`](zagrody-podlasie-dane.md) (`artifacts/helium-wsie-podlasie-s25`: 42 wsie, 14 powiatów BDOT10k, 8 powiatów LoD2 2017 / LoD1 2024; 6 138 budynków, 1 818 zagród, 2 448 LoD2, 3 047 LoD1).  
> **Pliki maszynowe (CSV/JSON/skrypt):** `artifacts/helium-wsie-parametry-s25/` (`parametry_zagrod_q10_04.json`, `parametry_zagrod_rozklady.csv`, `parametry_regionalne_powiaty.csv`, `porownanie_village_cs.csv`, `build_tables.py`, `WYNIKI.md`).  
> **Zakres:** bez zmian generatora, `Village.cs`, `ProjectSettings/` i `HANDOVER.md`; bez Unity i `build_world`.

## Tabela audytu `Village.cs` i `export_batch.py`

| Stała / reguła | Obecna wartość | Dane (`ZMIERZONE`) | Proponowana wartość | Waga | Dowód |
|---|---|---|---|---|---|
| `Village.cs:130` `pitched` | `"" \|\| "1030" \|\| "gabled"` | **46,0 %** domów (`371/807`: `345× 1130`, `25× 1040`, `1× 1010`) i **37,3 %** gosp. (`591/1 584`: `505× 1130`, `1× 1040`, `85× 1010`) dostaje fałszywie płaski dach | Spadzisty dla `1030`, `1130`, `1040`, `1010`; płaski tylko dla `1000` | WYSOKA | `lod2_2017_buildings.csv` (n=2 448) |
| `Village.cs:131` `slope` (House, 25 %) | `0.12f` (13,5°) | Tylko **1,2 %** domów LoD2 ma kąt ≤18°; **81,9 %** >32° | Usunąć `0.12f` dla domów; **`0.33f–0.43f`** (p50 **`0.39f`**) | WYSOKA | `lod2_2017_buildings.csv` (n=807) |
| `Village.cs:131` `slope` (House 75 % / Barn) | `0.28f` (29,2°) | `½tanθ`: dom p50 **0,386** (37,7°), gosp. 50–150 m² **0,375**, 150–350 m² **0,362**, ≥350 m² **0,320** | House **`0.38f–0.40f`**, Barn **`0.36f`**, obora ≥350 m² **`0.32f`** | WYSOKA | `lod2_2017_buildings.csv` (n=2 391) |
| `Village.cs:131,142–143` `slope` (Utility) | `0.16f`, v1 `0.12f`, v3 `0.27f` | `<50 m²`: 39,2 % płaski/jednosp., ale non-flat p50 **32,2°** (`0.315`); `50–150 m²` (52,6 % gosp.): p50 **36,9°** (`0.375`) | Rozdzielić `<50 m²` (`0.15–0.31f` / płaski-jednosp.) od `50–150 m²` (**`0.35–0.38f`**) | WYSOKA | `lod2_2017_buildings.csv` |
| `Village.cs:132` limit `rise` | `peak * 0.38f` | Realne `rise/peak > 0,38`: **88,6 %** domów (p50 **0,495**), **81,7 %** gosp. (p50 **0,500**); cap ucina **14,0 %** domów 1k `1030`, **21,6 %** gosp. 150–350 m², **55,8 %** ≥350 m² | Podnieść limit do **`0.55f`** | WYSOKA | `lod2_2017_buildings.csv` (n=2 448) |
| `Village.cs:135` min okap non-House (`eave<=0`) | `Mathf.Max(3.1f, wall)` | **53,3 %** gosp. ma okap <3,1 m (`<50 m²`: **84,5 %**, p50 2,51 m; `50–150 m²`: **63,8 %**, p50 2,86 m) | Wg klasy: `<50 m²` **2,1–2,5**, `50–150` **2,4–2,9**, `150–350` **2,9–3,4**, `≥350` **3,4–4,1 m** | WYSOKA | `lod2_2017_buildings.csv` (n=1 584) |
| `Village.cs:134` `wall<2.5f → flat` | `2.5f` | **47,4 %** gosp. `<50 m²` i **29,2 %** `50–150 m²` ma okap <2,5 m | Obniżyć do **`2.0f`** lub płaski tylko dla `1000` | ŚREDNIA | `lod2_2017_buildings.csv` |
| `Village.cs:140` min okap House (`eave<=0`) | `2.65f * floors` | 1k p50 okap **3,50 m** (błąd −0,85 m); 2k p50 okap **4,10 m** (błąd +1,42 m) | 1k: **`3.50 m`**, 2k: **`4.10 m`** | WYSOKA | `lod2_2017_buildings.csv` (1k: 476, 2k: 322) |
| `Village.cs:145` clamp pięter | `FloorToInt(wall / 2.5f)` | **68,3 %** (220/322) domów 2k ma okap <5,0 m — spłaszczane do 1 piętra (3k: 6/9) | Nie obcinać `floors` po okapie `<5,0 m`; oprzeć na `ridge` lub tagu poddasza | WYSOKA | `lod2_2017_buildings.csv` |
| `Village.cs:137–138` `floors` bez flagi | `1` gdy `!fromStoreys` | 35,9 % domów to 2k, 1,5 % to 3k | Przekazywać `LICZBAKONDYGNACJI` niezależnie od `height_source` lub próg kalenicy ~7,8 m | ŚREDNIA | `bdot_buildings.csv` + LoD2 |
| `export_batch.py:259` fallback `height_m` | `storeys*3+1.5` / `6.0` | Błąd vs LoD2 p50: dom 1k **−2,70 m**, 2k **−0,96 m**, gosp. 50–150 **−1,27 m**, 150–350 **−2,84 m**, ≥350 **−4,04 m** | Dom 1k **7,2 m**, 2k **8,5 m**; gosp. **4,4 / 5,8 / 7,3 / 8,5 m** (nie surowy LoD1!) | WYSOKA | LoD2 + LoD1 |
| `Village.cs:81` `Classify` | `L>=12 && L>=W*1.6` | Barn = **66,5 %** gosp. (w `50–150 m²`: **70,5 %**; `150–350`: 88,4 %; `≥350`: 83,1 %) | 4 klasy powierzchniowe lub próg Barn ~`area≥150 m²` / `L≥18 m` | ŚREDNIA | `bdot_buildings.csv` (n=4 156) |
| `Village.cs:121–122` filtr `rural` | `min>=2`, House `h<=10.5, L<=25, W<=20` | L/W odrzuca **0,11 %** (2/1 818) domów; `h<=10.5` odrzuca **7,81 %** (63/807) domów LoD2 | Rozważyć max wys. domu **`11.5–12.0 m`** | NISKA | `bdot_buildings.csv` + LoD2 |
| `Village.cs:96–102` `front = longest` | Najdłuższa ściana | Orientacja przydrożna bimodalna: **42,2 %** kalenicowa, **40,7 %** szczytowa (`bielski` 66,4 %!) | Rozróżnić front drogowy od wejścia (drzwi w szczytowym: **`UNVERIFIED`**) | NISKA | `supplement_stats.json` |
| `Village.cs:146–160` + `VillageModules.cs` | Cokół/fundament/materiały/otwory | Brak pomiarów w BDOT10k/LoD2 | Zachować `WORKING_VALUE`, zweryfikować zdjęciami | NISKA | **`UNVERIFIED`** |

## Najważniejsze skróty rozkładów dla `q10-04`
- **Liczba gosp.:** przydrożne `0` 27,2 % · `1` 27,0 % · `2` 18,9 % · `3` 10,6 % · `4` 7,8 % · `5+` 8,5 % (śr. 1,78; kolonie 2,21; wsie ogółem mediana gosp./dom = **2,41**).
- **Odległości (p50 / p25–p75):** dom ≤50 m od krawędzi jezdni **10,0 m** (`6,7–16,0`), od osi **12,5 m** (`9,1–18,6`); gosp. ≤80 m od krawędzi **37,1 m** (`24,8–52,5`); dom↔gosp. **12,5 m** (`7,9–19,0`); gosp.↔gosp. **0,0 m** (`0,0–8,4`); `OT_PTZB_A` zagrody **2 626 m²** (`2 024–3 726`); wjazd ≤60 m dł. **31,6 m**, szer. **3,75 m** (BDOT: 82,4 % grunt, 7,6 % żwir, 6,0 % asfalt, 2,0 % kostka).
- **Różnice regionalne (14 powiatów w CSV):** szczytowa dominuje (`bielski` 66,4 %, `białostocki` 50,4 %, `sokólski` 48,6 %, `hajnowski` 46,3 %); kalenicowa dominuje (`łomżyński` 66,7 %, `suwalski` 62,1 %, `kolneński` 53,0 %, `wysokomazowiecki` 48,7 %, `zambrowski` 48,7 %). W LoD2: `sokólski` okap **2,75 m** / kalenica **6,61 m** vs `łomżyński` **4,35 m** / **7,97 m** vs `augustowski` **61,6 %** dachów `1130` / **8,07 m**.
- **`UNVERIFIED`:** materiały i kolory elewacji/dachów, wymiary otworów, strona drzwi i geometria progu/dojścia (`q10-04`), wysokość cokołu i fundamentu, płoty, LoD2 dla 6 powiatów (`2003, 2005, 2006, 2009, 2010, 2012`).
