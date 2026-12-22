# Zagrody w danych Podlasia — rozkłady BDOT10k / LoD / OSM i reguły dla generatora wsi (q10)

> **Data pomiaru:** 2026-12-21 · **Gałąź:** `helium-wsie-podlasie-s25`  
> **Zakres:** tylko analiza danych (bez zmian w generatorze, `World/Runtime/Procedural`, `Streaming/Ktl*`, `ProjectSettings`).  
> **Źródła:** lokalne archiwa w repo (`Data/raw/gugik/bdot10k-2001..2014`, `lod2-2017-{2001,2002,2004,2007,2008,2011,2013,2014}`, `lod1-2024-{...}`, `Data/raw/osm/podlaskie-261108.osm.pbf`).  
> **Dowody i skrypty:** `artifacts/helium-wsie-podlasie-s25/` (skrypty Python, CSV, JSON, PNG `01_wymiary_i_orientacja.png` i `02_dachy_uklad_wjazdy.png`).

---

## 1. Próba badawcza (42 wsie, 14/14 powiatów ziemskich Podlasia)

- **Populacja tła (BDOT10k `OT_ADMS_A`, `RODZAJ == 'wieś'`):** 3 294 dopasowane wsie; **3 060 wsi rolniczych** (`n_res ≥ 5`, `n_farm / n_res ≥ 0,8`, udział domów letniskowych `< 20 %`). Mediana w całym Podlasiu: **31 domów**, **74 budynki gospodarcze**, stosunek **2,41** gosp./dom.
- **Próba szczegółowa:** **42 wsie** — deterministycznie po 3 z każdego z 14 powiatów ziemskich (`2001`–`2014`), warstwowane po wielkości (`small` p25, `medium` p50, `large` p80 liczby domów) z różnych gmin. Kryteria: `n_res ∈ [18, 220]`, `n_farm ≥ 20`, `n_farm/n_res ≥ 1,0`, `letn_share < 0,20`, `n_multi ≤ 2`.
- **Zasoby zmierzone:**
  - BDOT10k (EPSG:2180): **6 138 budynków** (1 818 domów, 4 156 gospodarczych, 6 garaży, 34 letniskowe, 124 inne), **1 818 zagród** (w tym 1 276 przydrożnych ≤ 40 m i 542 rozproszone > 40 m), **688 poligonów `OT_PTZB_A`**, **1 946 dróg wewnętrznych (`droga wewnętrzna`)**, **1 270 punktów drzew (`OT_OIPR_P`) przy domach**, **845 linii zadrzewień/żywopłotów (`OT_OIPR_L`)**, **60 sadów (`OT_PTUT_A`)**, **983 pary odstępów między domami**.
  - LoD2 2017 (8 powiatów, 24 wsie; łączenie po `buildingId` + fallback przestrzenny `≤ 2,5 m` dla odświeżonych UUID w `2004`, `2013`, `2014`): **2 448 budynków** (807 domów, 1 584 gospodarcze, 1 garaż).
  - LoD1 2024 (8 powiatów, 24 wsie): **3 047 budynków** (924 domy, 2 050 gospodarczych, 1 garaż).
  - OSM (`podlaskie-261108.osm.pbf`, 74,3 MB): **40 barier** (w tym 29 `fence`), **29 bram**, **394 wjazdy (`service=driveway`)**, **142 poligony `farmyard`/`orchard`**, **102 obiekty drzewne** w granicach 42 wsi (+ statystyki globalne dla całego Podlasia).

### Lista 42 wsi

| Powiat | Mała (p25) | Średnia (p50) | Duża (p80) | LoD1/LoD2 |
|---|---|---|---|---|
| 2001 augustowski | Lipszczany (28/101) | Tajenko (45/153) | Bryzgiel (72/75) | TAK |
| 2002 białostocki | Olszanka (29/45) | Kolonia Koplany (46/63) | Obrubniki (81/116) | TAK |
| 2003 bielski | Brześcianka (28/65) | Szeszyły (46/76) | Gregorowce (84/159) | nie |
| 2004 grajewski | Rydzewo-Pieniążek (23/63) | Brzeźno (32/116) | Białogrądy (46/102) | TAK |
| 2005 hajnowski | Chrabostówka (32/76) | Osówka (47/98) | Suchowolce (88/172) | nie |
| 2006 kolneński | Rogale (25/77) | Cwaliny Duże (32/98) | Zimna (59/116) | nie |
| 2007 łomżyński | Andrzejki (23/55) | Brzostowo (33/100) | Dębowo (62/153) | TAK |
| 2008 moniecki | Kuczyn (31/115) | Zajki (47/89) | Peńskie (94/294) | TAK |
| 2009 sejneński | Nowiniki (24/79) | Linówek (32/92) | Budwieć (48/60) | nie |
| 2010 siemiatycki | Drochlin (28/86) | Boratyniec Lacki (41/89) | Dziadkowice (76/140) | nie |
| 2011 sokólski | Szczęsnowicze (27/76) | Kudrawka (39/95) | Wołkusze (60/113) | TAK |
| 2012 suwalski | Żubrynek (23/47) | Białorogi (30/46) | Czarne (47/156) | nie |
| 2013 wysokomazowiecki | Dworaki-Pikaty (23/52) | Czaje-Wólka (30/115) | Jabłonka Kościelna (50/58) | TAK |
| 2014 zambrowski | Wybrany (23/64) | Chorzele (30/97) | Głębocz Wielki (54/114) | TAK |

---

## 2. Wymiary i proporcje budynków (ZMIERZONE — BDOT10k `OT_BUBD_A`)

W 42 wsiach **wolnostojące garaże prawie nie występują jako klasa `garaż` (`n=6`, 0,1 %)** — w BDOT10k trafiają do klasy `budynek gospodarczy` (`<50 m²`).

| Klasa budynku | n | Udział w gosp. | Pow. p10 / **p50** / p90 (m²) | p25–p75 (m²) | Dł. L p25 / **p50** / p75 (m) | Szer. W p25 / **p50** / p75 (m) | L/W p25 / **p50** / p75 | Prostokątność p50 | Kondygnacje |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| **Dom** (`bud. jednorodzinny`) | 1 818 | — | 60,4 / **98,7** / 146,4 | 76,3–122,3 | 10,3 / **11,6** / 13,1 | 7,6 / **9,3** / 10,7 | 1,12 / **1,24** / 1,45 | 0,97 | 1k: 62,6 %, 2k: 35,9 %, 3k: 1,5 % |
| — Dom 1-kond. | 1 138 | — | 55,8 / **91,7** / 135,4 | 71,3–115,5 | 10,1 / **11,4** / 12,8 | 7,2 / **9,0** / 10,3 | 1,13 / **1,26** / 1,48 | — | 1 |
| — Dom 2-kond. | 653 | — | 69,6 / **109,0** / 154,0 | 87,5–132,1 | 10,8 / **12,1** / 13,8 | 8,6 / **9,8** / 11,1 | 1,12 / **1,21** / 1,40 | — | 2 |
| **Gospodarczy — wszystkie** | 4 156 | 100 % | 43,4 / **108,5** / 261,4 | 65,1–175,9 | 11,8 / **16,2** / 21,4 | 5,3 / **6,9** / 9,1 | 1,70 / **2,23** / 2,95 | 0,99 | 1k: 99,9 % |
| — Mały `<50 m²` (garaż/szopa) | 612 | 14,7 % | 16,9 / **39,9** / 47,9 | 22,7–44,6 | 6,0 / **7,8** / 9,3 | 3,6 / **4,4** / 5,2 | 1,33 / **1,68** / 2,18 | 0,99 | 1k: 100 % |
| — Średni `50–150 m²` | 2 184 | 52,6 % | 58,0 / **92,2** / 134,9 | 69,9–117,3 | 12,1 / **14,8** / 17,7 | 5,2 / **6,3** / 7,5 | 1,73 / **2,29** / 3,08 | 1,00 | 1k: 99,9 % |
| — Duży `150–350 m²` (stodoła/obora) | 1 159 | 27,9 % | 157,9 / **200,5** / 294,3 | 172,8–242,2 | 20,0 / **22,6** / 26,7 | 8,2 / **9,4** / 10,8 | 1,94 / **2,40** / 3,01 | 0,99 | 1k: 99,9 % |
| — Bardzo duży `≥350 m²` (nowa obora) | 201 | 4,8 % | 358,3 / **427,3** / 759,8 | 371,2–526,1 | 30,7 / **35,2** / 40,5 | 12,0 / **13,1** / 17,8 | 1,88 / **2,56** / 3,17 | 0,99 | 1k: 100 % |
| **Garaż** (`klasa garaż`) | 6 | — | 51,1 / **78,4** / 107,6 | 73,3–92,8 | 9,9 / **13,1** / 16,0 | 6,3 / **7,0** / 7,2 | 1,57 / **1,95** / 2,31 | 0,99 | 1k: 100 % |
| **Dom letniskowy** | 34 | — | 28,5 / **36,5** / 74,3 | 31,2–52,4 | 6,3 / **7,3** / 8,4 | 5,1 / **5,5** / 6,9 | 1,18 / **1,27** / 1,48 | 1,00 | 1k: 94,1 % |

> **Wniosek dla `plots.py` / q10:** miejski próg `BIG_BUILDING_M2 = 80.0` (z Białegostoku) nie pasuje do wsi — tutaj **85,3 % budynków gospodarczych ma ≥ 50 m²**, **32,7 % ≥ 150 m²**, a ich rzut jest znacznie bardziej wydłużony (mediana `L/W = 2,23`, często `2,4–3,2`) i niemal idealnie prostokątny (`p50 = 0,99`).

---

## 3. Dachy i wysokości (ZMIERZONE — LoD2 2017 i LoD1 2024, 24 wsie / 8 powiatów)

### Typy dachów (LoD2 2017, kody CityGML/ALKIS)

| Klasa | n | Dwuspadowy `1030` | Złożony `1130` | Czterospadowy `1040` | Płaski `1000` | Jednospadowy `1010` | Liczba połaci p50 (p75) |
|---|---:|---:|---:|---:|---:|---:|---|
| **Dom — ogółem** | 807 | **53,7 %** | **42,8 %** | 3,1 % | 0,4 % | 0,1 % | 2 (4) |
| — Dom 1-kond. | 476 | **61,3 %** | 35,7 % | 2,3 % | 0,4 % | 0,2 % | 2 (3) |
| — Dom 2-kond. | 322 | 42,9 % | **52,5 %** | 4,3 % | 0,3 % | 0,0 % | 3 (4) |
| **Gosp. — ogółem** | 1 584 | **55,4 %** | 31,9 % | 0,1 % | 7,3 % | 5,4 % | 2 (3) |
| — Mały `<50 m²` | 97 | 38,1 % | 22,7 % | 0,0 % | **22,7 %** | **16,5 %** | 2 (2) |
| — Średni `50–150 m²` | 870 | **54,5 %** | 29,8 % | 0,1 % | 8,5 % | 7,1 % | 2 (3) |
| — Duży `150–350 m²` | 521 | **60,5 %** | 35,3 % | 0,0 % | 3,3 % | 1,0 % | 2 (3) |
| — Bardzo duży `≥350 m²` | 96 | **54,2 %** | 41,7 % | 0,0 % | 2,1 % | 2,1 % | 2 (4) |

Uwaga: dla domów `1030` ma **ściśle 2,0 połacie** (min=2, max=2), a `1130` ma medianę **4,0 połaci** (p25–p75: 3–5, p90: 7) — typowo dach dwuspadowy z gankiem, werandą, lukarną albo dobudówką.

### Wysokości i nachylenie połaci (LoD2 2017 vs LoD1 2024)

| Klasa | n (LoD2) | Ściana/okap p25 / **p50** / p75 (m) | Wys. dachu p25 / **p50** / p75 (m) | Kalenica p25 / **p50** / p75 (m) | Kąt połaci p25 / **p50** / p75 (°) | LoD1 2024 `measuredHeight` p50 (m) |
|---|---:|---:|---:|---:|---:|---:|
| **Dom — ogółem** | 807 | 3,04 / **3,70** / 4,62 | 3,24 / **3,76** / 4,45 | 6,74 / **7,56** / 9,02 | 33,3 / **37,7** / 40,8 | **5,77** (n=924) |
| — Dom 1-kond. | 476 | 2,90 / **3,50** / 4,18 | 3,21 / **3,70** / 4,28 | 6,53 / **7,20** / 8,22 | 34,7 / **38,3** / 40,8 | — |
| — Dom 2-kond. | 322 | 3,37 / **4,10** / 5,42 | 3,27 / **3,96** / 4,84 | 7,17 / **8,46** / 9,68 | 32,4 / **36,5** / 40,9 | — |
| **Gosp. `<50 m²`** | 97 | 2,13 / **2,51** / 2,94 | 1,08 / **1,70** / 2,65 | 3,47 / **4,43** / 5,07 | 10,3 / **22,4** / 37,8 | **4,73** (all gosp., n=2 050) |
| **Gosp. `50–150 m²`** | 870 | 2,40 / **2,86** / 3,33 | 2,10 / **2,90** / 3,61 | 5,05 / **5,78** / 6,46 | 28,4 / **36,3** / 40,3 | — |
| **Gosp. `150–350 m²`** | 521 | 2,88 / **3,41** / 4,05 | 3,22 / **3,94** / 4,57 | 6,77 / **7,34** / 7,94 | 31,4 / **35,6** / 39,4 | — |
| **Gosp. `≥350 m²`** | 96 | 3,36 / **4,11** / 4,62 | 3,71 / **4,50** / 4,93 | 7,70 / **8,54** / 9,30 | 28,5 / **32,6** / 36,2 | — |

> **Krytyczna pułapka dla generatora:** `measuredHeight` z LoD1 2024 (**dom p50 = 5,77 m**, gosp. **4,73 m**) to wysokość uśredniona / środka dachu, **~1,8 m poniżej kalenicy z LoD2** (`7,56 m`). Nie wolno traktować `measuredHeight` z LoD1 jako wysokości kalenicy bez korekty.

Różnice regionalne w LoD2 (domy): **sokólski** najniższy (med. okap `2,75 m`, kalenica `6,61 m`, kąt `40,0°`), **łomżyński** najwyższy okap (`4,35 m`, kalenica `7,97 m`, `60,9 %` dwuspadowe), **grajewski** `65,4 %` dwuspadowe, **augustowski** `37,2 %` dwuspadowe / reszta głównie złożone `1130`.

---

## 4. Układ względem drogi, orientacja i drogi wiejskie (ZMIERZONE — BDOT10k)

W 42 wsiach **72,8 % domów (`n=1 323`) stoi w strefie przydrożnej ≤ 50 m od drogi publicznej** (66,0 % w ≤ 30 m), a **27,2 % to kolonie/rozproszenie (> 50 m)** przy drogach wewnętrznych (`droga wewnętrzna`).

| Parametr | n | p10 | p25 | **p50 (mediana)** | p75 | p90 | Uwagi |
|---|---:|---:|---:|---:|---:|---:|---|
| Odległość **domu przydrożnego (≤50 m)** od osi drogi | 1 323 | 7,1 m | 9,1 m | **12,5 m** | 18,6 m | 29,1 m | `droga główna` p10–p90: 9,7–22,5 m; `lokalna`: 6,8–29,1 m |
| Odległość **domu przydrożnego (≤50 m)** od krawędzi jezdni* | 1 283 | 4,8 m | 6,7 m | **10,0 m** | 16,0 m | 26,5 m | *odjęcie `szer_m / 2` |
| Odległość **bud. gosp. (≤80 m)** od osi drogi | 2 871 | 14,4 m | 26,9 m | **39,5 m** | 54,9 m | 67,6 m | wyraźnie w głębi za domem |
| Odległość **bud. gosp. (≤80 m)** od krawędzi jezdni* | 2 747 | 12,2 m | 24,8 m | **37,1 m** | 52,5 m | 65,1 m | — |
| Rozstaw sąsiednich domów wzdłuż tej samej strony drogi | 983 | 12,0 m | 17,8 m | **26,2 m** | 41,6 m | 70,5 m | środek–środek (rzut na drogę) |
| Szerokość drogi publicznej we wsi (`OT_SKJZ_L`) | 926 | 3,5 m | 4,0 m | **5,0 m** | 5,5 m | 6,0 m | asfalt med. 5,0 m; żwir med. 4,0 m; bruk med. 3,5 m |
| Dwustronność zabudowy (udział mniejszej strony) | 42 wsi | 0,30 | 0,35 | **0,43** | 0,46 | 0,48 | 0,50 = idealnie dwustronna |
| Gęstość domów na 100 m drogi publicznej | 42 wsi | 0,38 | 0,52 | **0,73** | 1,12 | 1,43 | — |

Nawierzchnia dróg publicznych wewnątrz 42 wsi (długość łączna 260,4 km): `masa bitumiczna` **57,7 %** (150,2 km), `grunt naturalny` **20,7 %** (53,8 km), `żwir` **19,7 %** (51,4 km), `bruk` 0,9 %, `tłuczeń` 0,9 %, `kostka prefabrykowana` 0,1 %.

### Orientacja osi długiej budynku względem drogi (ZMIERZONE — silnie bimodalna!)

| Zbiór | n | Kalenicowa (`0–15°`) | Skośna (`15–75°`) | Szczytowa (`75–90°`) |
|---|---:|---:|---:|---:|
| **Domy przydrożne (≤50 m)** | 1 323 | **42,2 %** | 17,2 % | **40,6 %** |
| Domy wszystkie | 1 818 | 37,7 % | 26,0 % | 36,3 % |
| Domy rozproszone (>50 m, kolonie) | 495 | 25,7 % | **49,5 %** | 24,8 % |
| Budynki gospodarcze (wszystkie) | 4 156 | 29,1 % | 33,1 % | **37,9 %** |

**Wyraźny podział regionalny (domy):**
- **Przewaga szczytowej (ulicówki wschód/południe):** `bielski` (**59,5 %** szczyt. vs 23,4 % kalen.), `białostocki` (**47,4 %** vs 34,6 %), `hajnowski` (**46,7 %** vs 28,1 %).
- **Przewaga kalenicowej (zachód/północ):** `łomżyński` (**56,8 %** kalen. vs 29,7 % szczyt.), `suwalski` (**51,0 %** vs 25,0 %), `wysokomazowiecki` (**43,7 %** vs 20,4 %), `augustowski` (**45,5 %** vs 40,7 %).

---

## 5. Struktura zagrody, odległości i podwórka (ZMIERZONE — BDOT10k + OSM)

### Liczba budynków gosp. w zagrodzie (przypisanie do najbliższego domu ≤ 45 m, `n=1 818`)
- `0` gosp.: **25,1 %** · `1` gosp.: **25,5 %** · `2` gosp.: **19,4 %** · `3` gosp.: **11,8 %** · `4` gosp.: **8,7 %** · `5+` gosp.: **9,5 %** (średnia **1,91**, przydrożne **1,78**, kolonie **2,21**).

### Typologia układu zagrody przydrożnej (`n=1 276`, domy ≤ 40 m od drogi)
- `sam_dom` (brak gosp. w ≤45 m): **27,2 %**
- `U_podworko` (≥2 gosp. z obu boków i w głębi wokół podwórka): **19,4 %**
- `L_wielobud` (≥2 gosp., układ prostopadły/mieszany): **15,9 %**
- `L_ksztalt` (1 gosp. prostopadle do domu): **11,8 %**
- `rozproszony_wielobud`: **7,7 %**
- `za_domem` (1 gosp. za domem, równolegle): **7,5 %**
- `rownolegly_inny`: **5,3 %**
- `linia_za_domem`: **2,8 %**
- `przed_domem`: **1,3 %** (w koloniach >40 m: 8,3 %)
- `obok_domu`: **1,1 %**

### Odległości i wymiary podwórka

| Parametr | Źródło / n | p10 | p25 | **p50 (mediana)** | p75 | p90 |
|---|---|---:|---:|---:|---:|---:|
| Dom ↔ najbliższy bud. gosp. (krawędź–krawędź) | BDOT10k przydrożne, n=929 | 4,6 m | 7,9 m | **12,5 m** | 19,0 m | 27,2 m |
| Gosp. ↔ najbliższy drugi gosp. (krawędź–krawędź) | BDOT10k, n=898 | 0,0 m | 0,0 m | **0,0 m** | 8,4 m | 18,3 m |
| Głębokość gosp. za domem (wzdłuż normalnej od drogi) | BDOT10k przydrożne, n=929 | +7,0 m | +18,1 m | **+27,4 m** | +35,3 m | +42,1 m |
| Dom ↔ najbliższy sąsiedni dom (krawędź–krawędź) | BDOT10k przydrożne, n=1 276 | 4,3 m | 8,0 m | **14,7 m** | 26,8 m | 64,2 m |
| Rozpiętość zagrody **wzdłuż drogi** (front) | BDOT10k przydrożne, n=1 276 | 9,8 m | 12,2 m | **23,9 m** | 39,8 m | 57,1 m |
| Rozpiętość zagrody **w głąb** (głębokość) | BDOT10k przydrożne, n=1 276 | 9,6 m | 14,1 m | **41,5 m** | 56,9 m | 66,9 m |
| Suma pow. zabudowy w zagrodzie | BDOT10k, n=1 818 | 78,9 m² | 129,5 m² | **254,3 m²** | 483,8 m² | 761,5 m² |
| Powierzchnia `OT_PTZB_A` (**1 dom + ≥1 gosp.**) | BDOT10k, n=336 | 1 554 m² | 2 024 m² | **2 626 m²** | 3 726 m² | 5 080 m² |
| Powierzchnia `OT_PTZB_A` (**sam dom**) | BDOT10k, n=76 | 1 006 m² | 1 126 m² | **1 506 m²** | 1 914 m² | 2 908 m² |
| Powierzchnia OSM `landuse=farmyard` | OSM we wsiach, n=132 | 2 185 m² | 3 074 m² | **5 584 m²** | 7 357 m² | 13 425 m² |

- **Kluczowe spostrzeżenie:** w ponad **50 %** zagród wielobudynkowych (`p25–p50 = 0,0 m`) budynki gospodarcze **stykają się ze sobą** w ciągłe skrzydło (obora + stodoła + garaż).
- **`OT_PTZB_A` (`n=688`):** `CHARAKTER`: `luźna` **76,2 %**, `gęsta` **23,8 %**. `ROSLINNOSC`: `brak` 96,9 %, `trawa` 2,0 %, `drzewa` 1,0 %.
- **`OT_PTPL_A` (place we wsiach):** 16 obiektów (0,38/wieś), med. 2 734 m²; nawierzchnie: `grunt naturalny` (6), `kostka` (4), `asfalt` (2), `żwir` (2), `beton` (1), `inny` (1).
- **`OT_OIOR_A` (wiaty/szklarnie):** tylko 2 obiekty w 42 wsiach (słabe pokrycie BDOT10k dla małej architektury).

---

## 6. Wjazdy, drzewa, sady, żywopłoty i płoty

### Wjazdy (ZMIERZONE — silna zgodność BDOT10k i OSM)

| Źródło (krótkie odcinki `≤ 60 m`) | n | Długość p25 / **p50** / p75 | Nawierzchnia |
|---|---:|---:|---|
| BDOT10k `droga wewnętrzna` (≤60 m) | 250 | 18,0 / **31,6** / 48,1 m | `grunt naturalny` **82,4 %**, `żwir` **7,6 %**, `masa bitumiczna` 6,0 %, `kostka` **2,0 %**, `płyty` 1,2 %, `beton` 0,4 %, `bruk` 0,4 % |
| OSM `service=driveway` (≤60 m) | 219 (150 tag.) | 23,4 / **32,7** / 41,4 m | Wśród otagowanych: **`unpaved`+`dirt` 96,0 %** (`unpaved` 143, `dirt` 1), **`paved` 4,0 %** (6); brak tagu: 69 |

Szerokość `droga wewnętrzna` w BDOT10k (`n=188` z wartością): **p10 = 3,0 m | p25 = 3,2 m | p50 = 3,75 m | p75 = 4,5 m | p90 = 5,0 m**.  
Globalnie w OSM Podlasia (`service=driveway`, `surface` otagowane, `n=16 635`): `unpaved` 77,1 %, `dirt` 5,8 %, `paved` 5,1 %, `paving_stones` 3,7 %, `ground` 1,8 %, `asphalt` 1,3 %, `compacted` 0,9 %, `gravel` 0,9 %, `sand` 0,6 %, `grass` 0,3 %.  
**Wniosek:** ~90 % wiejskich wjazdów jest **nieutwardzonych (grunt / żwir)**, a nie z kostki brukowej jak w miejskim `plots.py` (`DRIVE_MAT = "yard_paving"`).

### Drzewa, żywopłoty i sady przy domach (ZMIERZONE — BDOT10k)
- **Punkty drzew (`OT_OIPR_P`, `drzewo lub grupa drzew`):** mediana **2,02 pkt/dom** (p25–p75: 1,31–3,10) i **8,23 pkt/ha** `PTZB_A`.
- **Udział domów z punktem drzewa w promieniu:** `≤15 m`: **17,8 %** · `≤25 m`: **39,3 %** · `≤35 m`: **56,1 %** (p50 odległości drzewo→dom = **26,8 m**, p25 = 14,8 m, p10 = 9,0 m).
- **Położenie drzew względem domu i drogi (`n=1 270`):** **55,0 % za domem**, **38,0 % przed domem**, **6,9 % obok domu**.
- **Linie `OT_OIPR_L`:**
  - `rząd drzew`: występuje w **42/42 wsi (100 %)**, mediana **1 208 m/wieś** (dł. odcinka p50 = 83,5 m).
  - `pas krzewów lub żywopłot`: występuje w **29/42 wsi (69 %)**, mediana **185 m/wieś** (dł. odcinka p50 = 79,9 m).
- **Sady (`OT_PTUT_A`, `RODZAJ == 'sad'`):** występują w **22/42 wsi (52 %)**; `n=60` sadów, mediana pow. **2 330 m²** (p25–p75: 1 518–4 246 m²).
- *Ograniczenie danych:* BDOT10k nie kartuje drobnych pojedynczych tui/krzewów ozdobnych na podwórkach — podaje wyłącznie większe drzewa/grupy, szpalery i sady.

### Płoty i bramy (potwierdzony brak w BDOT10k, śladowe w OSM)
- **BDOT10k:** **0 warstw płotów/ogrodzeń** (sprawdzone: `OT_BUIN_L`, `OT_BUZM_L`, `OT_OIOR_L`, `OT_OIPR_L`, `OT_BUUO_L` — wyłącznie mosty, skarpy, pomosty, żywopłoty/rzędy drzew, ściany oporowe).
- **OSM `podlaskie-261108.osm.pbf` — całe Podlasie:** `barrier=fence` **10 723**, `wall` 1 519, `hedge` 1 398, `gate` (węzły) **8 073**. Jednak **92,2 %** płotów (`9 890/10 723`) nie ma `fence_type`, a **97,9 %** (`10 500/10 723`) nie ma `material`. Wśród otagowanych typów: `chain_link` (219), `railing` (168), `metal` (145), `wire` (94), `split_rail` (62), `bars` (39), `wood` (12), `concrete` (11), `paling` (7).
- **OSM wewnątrz 42 wsi:** tylko **29 odcinków `barrier=fence`** (0,69/wieś!), 5 `wall`, 6 `retaining_wall`, 29 węzłów `gate`. **28/29** płotów nie ma `fence_type` (1× `pole`), **29/29** nie ma `material` i `height`.
- **Wniosek:** geometrię i styl płotów wiejskich **generator musi syntetyzować regułami `WORKING_VALUE`** (z poszanowaniem istniejących barier OSM tam, gdzie występują), czerpiąc materiał/wysokość z otwartych zdjęć referencyjnych (np. Mapillary/Wikimedia) — nie z BDOT10k/OSM.

---

## 7. Krótkie reguły dla generatora wsi (q10)

| # | Reguła dla generatora q10 | Wartości docelowe | Status | Dowód |
|---|---|---|---|---|
| R1 | **Skala i skład zagrody** | Na 1 dom losować `0..5` bud. gosp. wg rozkładu: 0 (25 %), 1 (25 %), 2 (19 %), 3 (12 %), 4 (9 %), 5+ (10 %); łączny cel we wsi: `farm/house ≈ 2,0–2,4`. Brak osobnej klasy „garaż miejski” — małe garaże/szopy to `gosp <50 m²` (15 %). | **ZMIERZONE** | `bdot_zagrody.csv`, `podlasie_village_universe.json` |
| R2 | **Wymiary domów** | 1-kond. (63 %): `L = 10,1–12,8 m`, `W = 7,2–10,3 m`, `L/W = 1,13–1,48`, pow. `71–116 m²`; 2-kond. (36 %): `L = 10,8–13,8 m`, `W = 8,6–11,1 m`, `L/W = 1,12–1,40`, pow. `88–132 m²`. Prostokątność ~`0,97` (większość proste, ~25–30 % z werandą/wykuszem). | **ZMIERZONE** (udział werand **WORKING_VALUE**) | `bdot_buildings.csv` (n=1 818) |
| R3 | **Wymiary budynków gospodarczych** | 4 klasy: `<50 m²` (15 %, `7,8×4,4 m`, `L/W 1,7`), `50–150 m²` (53 %, `14,8×6,3 m`, `L/W 2,3`), `150–350 m²` (28 %, `22,6×9,4 m`, `L/W 2,4`), `≥350 m²` (5 %, `35,2×13,1 m`, `L/W 2,6`). Prawie zawsze 1-kond. (99,9 %) i prostokątne (`p50 = 0,99`). Nie używać miejskiego progu `80 m²`! | **ZMIERZONE** | `bdot_buildings.csv` (n=4 156) |
| R4 | **Dachy i wysokości (bez pułapki LoD1)** | Domy: dwuspadowy `54 %` (1-k `61 %`), złożony `43 %` (2-k `53 %`), czterospadowy `3 %`, płaski `<0,5 %`; okap `3,0–4,6 m` (med. `3,7`), kalenica `6,7–9,0 m` (med. `7,6`), kąt **`33–41°`**. Gosp.: `55 %` dwuspadowy, `32 %` złożony, `7 %` płaski, `5 %` jednospadowy (płaski/jednos. głównie `<50 m²` = `39 %`); kąt `28–40°` (małe `22°`). Przy braku LoD2 **nie brać LoD1 `measuredHeight` jako kalenicy** — dodać korektę lub korzystać z tabeli LoD2. | **ZMIERZONE** | `lod2_2017_buildings.csv` (n=2 448), `lod1_2024_buildings.csv` (n=3 047) |
| R5 | **Odsunięcie i rozstaw przy drodze** | Domy przydrożne: `4,8–16,0 m` od krawędzi jezdni (p50 = `10,0 m`, od osi `12,5 m`); przy drogach głównych `≥ 9,7 m` od osi. Bud. gosp. w głębi: `25–53 m` od krawędzi (p50 = `37,1 m`). Rozstaw domów wzdłuż drogi: `18–42 m` (p50 = `26,2 m`), zabudowa zwykle dwustronna (udział mniejszej strony p50 = `0,43`). | **ZMIERZONE** | `supplement_stats.json`, `bdot_house_spacing.csv` |
| R6 | **Orientacja bimodalna (kalenicowa vs szczytowa)** | Dla domów przy drodze losować **~42 % równolegle (`0–15°`)**, **~41 % prostopadle (`75–90°`)**, tylko ~17 % skośnie. Wagować regionalnie: pow. wsch./płd. (`bielski`, `białostocki`, `hajnowski`) → **47–60 % szczytowa**; pow. zach./płn. (`łomżyński`, `suwalski`, `wysokomazowiecki`) → **44–57 % kalenicowa**. | **ZMIERZONE** | `summary_stats.json` (`dom_by_county`), `supplement_stats.json` |
| R7 | **Układ zagrody i styk budynków gosp.** | Priorytet układów (zagrody przydrożne): `U_podworko` (19 %), `L_wielobud` (16 %), `L_ksztalt` (12 %), `za_domem` (8 %), `rozproszony` (8 %), `sam_dom` (27 %); `<2 %` bud. gosp. przed domem. Odległość dom↔gosp.: `8–19 m` (med. `12,5 m`), głębokość za domem `18–35 m` (med. `27,4 m`). W **~50 %** zagród wielobud. stawiać gosp. **na styk** (`0 m`) w ciągłe skrzydło. | **ZMIERZONE** | `bdot_zagrody.csv` (n=1 818), `supplement_stats.json` |
| R8 | **Wielkość podwórka / działki** | Zastąpić miejskie działki `400–700 m²` działkami zagrodowymi: front `24–40 m` (do `57 m` p90), głębokość `42–57 m` (p90 `67 m`), łączny teren `OT_PTZB_A` **`2 000–3 700 m²`** (med. **`2 626 m²`**; sam dom `1 506 m²`). | **ZMIERZONE** | `bdot_ptzb_yards.csv` (n=412), `supplement_stats.json` |
| R9 | **Nawierzchnia wjazdów i podwórek** | Nie dawać 100 % kostki brukowej! Wjazdy (`droga wewnętrzna`, szer. `3,2–4,5 m`, med. `3,75 m`, dł. `18–48 m`): **~82 % grunt naturalny / ziemia**, **~8 % żwir**, **~6 % asfalt**, **~2–4 % kostka/płyty/beton** (kostka częstsza tylko przy nowych domach). | **ZMIERZONE** (udział przy nowych domach **WORKING_VALUE**) | `bdot_driveways.csv` (n=250 ≤60 m), `osm_village_driveways.csv` (n=219) |
| R10 | **Zieleń przydomowa, szpalery i sady** | Szpalery drzew przy drogach/granicach w ~100 % wsi (med. `1,2 km/wieś`), żywopłoty/krzewy w ~69 % wsi, sady w ~52 % wsi (med. `2 330 m²`). Drzewa głównie **za domem (55 %)** i **przed domem (38 %)** — min. 2 duże grupy/drzewa na zagrodę; drobne drzewka owocowe/tuje jako **WORKING_VALUE**. | **ZMIERZONE** (drobna zieleń **WORKING_VALUE**) | `bdot_trees_to_houses.csv`, `bdot_oipr_lines.csv`, `bdot_orchards.csv` |
| R11 | **Płoty i ogrodzenia** | Zachowywać realne bariery OSM (rzadkie: <1/wieś); pozostałe syntetyzować regułą: front działki często otwarty od podwórka gospodarczego lub siatka / sztachety drewniane / beton prefabrykowany, wysokość `1,2–1,6 m`, brama `3,5–4,5 m` dla sprzętu rolniczego. | **WORKING_VALUE / UNVERIFIED** (brak w BDOT10k, 98 % bez tagu `material` w OSM) | `osm_summary.json`, `osm_village_barriers.csv` |

---

## 8. Braki i ograniczenia (uczciwa lista)

1. **Brak danych katastralnych EGiB** (dokładnych granic działek): obszar działki szacowano z `OT_PTZB_A` (pojedyncze poligony) i otoczki budynków zagrody.
2. **Brak płotów w BDOT10k** i niemal zerowe tagowanie `material`/`fence_type`/`height` na wsi w OSM — dobór typów/kolorów płotów wymaga oparcia o zdjęcia z Mapillary/Wikimedia (`docs/refs/`), **nie** o GIS.
3. **Brak pokryć dachowych, kolorów elewacji, okien i małej architektury** (szklarnie, płoty, skrzynki, stosy drewna) w BDOT10k/LoD — poza zakresem tego pomiaru (**UNVERIFIED**).
4. **LoD2 2017 obejmuje 8/14 powiatów** (24/42 wsi) w repo — brak lokalnych zipów LoD dla powiatów `2003`, `2005`, `2006`, `2009`, `2010`, `2012` (szczególnie specyficzna architektura drewniana `hajnowskiego` i `bielskiego`).
5. **Klasa `1130` w LoD2** oznacza zbiorczo „wiele płaszczyzn” (nie rozróżnia dachu dwuspadowego z werandą od złożonego wielospadowego) — zróżnicowano po `n_roof_planes`.
6. **Garaże** są w BDOT10k na wsi niemal zawsze klasyfikowane jako `budynek gospodarczy` (`n=6` dla klasy `garaż`).
7. **Drobne drzewa podwórkowe i krzewy** nie są w całości kartowane w `OT_OIPR_P` — zmierzone wartości (`2,02 pkt/dom`) to dolne oszacowanie dużych drzew i grup.
