# Obiekty charakterystyczne etapów 4–6 i referencje (`agy-landmarks-etap456-s25`)

Gałąź `agy-landmarks-etap456-s25`. Inwentaryzacja i pakiet referencji dla **8 wybranych obiektów charakterystycznych** w korytarzach planów etapów 4–6 (`Data/Plans/d67-etap4`, `d67-etap5`, `d67-etap6`): **DW676 Wygoda–Supraśl**, **DK8 N Katrynka–Korycin–Kumiałka** oraz **DW670 Mońki–Goniądz–Suchowola**.

> Wszystkie 32 zdjęcia referencyjne w `ref/` to miniatury `≤ 960 px` na dłuższym boku z Wikimedia Commons (CC0 / CC BY / CC BY-SA) oraz 14 wycinków ortofotomapy GUGiK (0,25 m). Zakaz Google Maps / Street View / Earth zachowany. Nie uruchamiano Unity ani `build_world` (kafle nowych etapów mają status `definition_only`). Wartości nieodczytane wprost z danych oznaczono `WORKING_VALUE`, a widoczność z kabiny w silniku i brakujące detale jako `UNVERIFIED`.

---

## Jak czytać pomiar i założenia budżetowe

- **Położenie i osie**: współrzędne **E, N w EPSG:2180** z lokalnego `Data/raw/osm/podlaskie-261108.osm.pbf` (migawka 2026-11-08, © OpenStreetMap contributors, ODbL 1.0) oraz BDOT10k (powiaty `2002`, `2008`, `2011`). Odległości i kilometraż liczone od osi planistycznych:
  - Etap 4 DW676: `676_suprasl` (`11,32 km`, `artifacts/codex-road-dw-local-s25/korytarze-pomiar.json`).
  - Etap 5 DK8 N: `route_2180` przycięte do końca w `dk8-korycin-18` (`28,11 km` od `dk8-korycin-01`, `artifacts/codex-road-dk8-north-s25/pomiar.json`; wg `PLAN.md` `27,103 km`).
  - Etap 6 DW670: `DW670` z syntezy (`47,80 km` od Moniek przez Osowiec i Goniądz do DK8 przy Suchowoli, `artifacts/codex-road-synthesis-s25/pomiary.json`).
- **Wysokości i wymiary**: z **BDOT10k**, **GUGiK LoD1 2024**, **GUGiK LoD2 2017** (CC BY 4.0), **NMT 1 m 2024/2025** i (dla etapu 6) **NMPT 1 m 2025** PL-EVRF2007-NH. Tam, gdzie GUGiK LoD2 uciął iglice wież (Korycin) lub NMPT 1 m uśrednił ażur kratownicy (Suchowola), podano proporcję z prostowanych zdjęć jako `WORKING_VALUE`.
- **Budżety trójkątów (wzorce z repo)**: porównanie do istniejących wdrożeń i zaakceptowanych propozycji: `radule_church` (`1 001 / 725` tris, ADR 0070), `fire_station_jrg2` (`8 864 / 2 720 / 164` tris, ADR 0070), `truss_bridge` Tykocin (`26 154 / 5 302` tris, ADR 0320), `tykocin_rynek_0320` (`2 870 / 1 562` tris), kościół w Tykocinie `lod2_shell` (`82 / 82` tris, ADR 0320) oraz propozycji `agy-hero-research-s25` dla Grajewa (`≤ 11 500` tris) i limitu klatki `≤ 2 000 000` High / `≤ 600 000` Low (`docs/06 §6`, ADR 0221).

---

## Zestawienie zbiorcze obiektów i propozycji budżetów

| Etap · Kafel | Obiekt (kotwica EPSG:2180) | Odległość od osi / km | Widoczność z drogi | Propozycja | Budżet LOD0 (High) | LOD1 (Low) | LOD2 |
|---|---|---|---|---|---:|---:|---:|
| **4 · DW676** `dw676-suprasl-08` | **1. Zespół Monasteru (Ławry) Zwiastowania NMP w Supraślu** `(789485, 602746)` | `25,8–83,8 m` / km `10,65–10,73` | **Bezpośrednia** przy rondzie DW676; z drogi widoczna brama-dzwonnica, skrzydło południowe i kopuły cerkwi | **Hero** (`hero_building` zespół + `lod2_shell` skrzydeł bocznych) | **≤ 14 500** (cel `10–13 k`) | **≤ 3 600** | **≤ 450** |
| **4 · DW676** `dw676-suprasl-08` | **2. Most łukowy DW676 na rzece Supraśl** `(789494, 603201)` | `0 m` (**na trasie**) / km `11,20–11,27` | **Na trasie** (koniec etapu 4); dwa stalowe łuki ze stężeniami X nad jezdnią | **Hero** (`truss_bridge` wariant łukowy Langera) | **≤ 12 000** (cel `8–10,5 k`) | **≤ 3 200** | **≤ 700** |
| **4 · DW676** `dw676-suprasl-08` | **3. Kościoły św. Trójcy, NMP Królowej Polski i Pałac Buchholtza (Supraśl)** `(789549, 602140)` / `(789488, 602295)` | `339–559 m` / km `10,59` | **Daleka / częściowo przysłonięta** zabudową; ponad dachami widoczne wieże `31,9 m` i `42,9 m` | **Typowy kontekst** + `lod2_shell` dla obu kościołów (bez ręcznych detali) | **≤ 1 200** (razem oba kościoły + pałac regułowy) | **≤ 450** | **≤ 160** |
| **5 · DK8 N** `dk8-korycin-17` | **4. Kościół Znalezienia i Podwyższenia Krzyża Świętego + dzwonnica w Korycinie** `(771948, 627350)` | `12,6–31,1 m` / km `25,27–25,31` | **Bezpośrednia** bez przesłon drzew od zachodu; wieże i kamienna dzwonnica stoją przy samej DK8 | **Hero** (`hero_building` kościół + dzwonnica + kamienny mur) | **≤ 9 500** (cel `7–8,5 k`) | **≤ 2 400** | **≤ 350** |
| **5 · DK8 N** `dk8-korycin-17` | **5. Rynek w Korycinie (plac, pomniki, Urząd Gminy)** `(771570, 627725)` | `151–230 m` / km `25,80–25,85` | **Ukośna / przesłonięta** pasem zabudowy i drzew od E; prześwit przez łąkę od NE | **Typowy kontekst** (`paved_area` + `monument_kit` + regułowy UG) | **≤ 2 800** (plac + obelisk + mała arch.) | **≤ 900** | **≤ 150** |
| **6 · DW670** `dw670-02` | **6. Kościół pw. św. Agnieszki w Goniądzu** `(747739, 631109)` | `433,6 m` / km `16,69` | **Panorama ze skarpy**: obiekt stoi `+17,5..25 m` nad DW670; biała bryła i hełmy dominują nad miastem | **Hero warunkowo** / `lod2_shell` wieżowy (priorytet dla sylwetki na skarpie) | **≤ 4 800** (cel `3–4,2 k` lub `lod2_shell ≤ 400`) | **≤ 1 300** | **≤ 250** |
| **6 · DW670** `dw670-20` | **7. Suchowola — Środek Europy i Łuk Papieski** `(771758, 642615)` | `1000–1024 m` / km `47,80` | **Daleka / nisko w kotlinie**: DK8 biegnie grzbietem `+14,1 m` wyżej niż plac, widać z daleka górę kratowego łuku | **Typowy kontekst** / `monument_kit` (Hero tylko przy dodaniu wjazdu w ul. Augustowską) | **≤ 3 800** (kratowy łuk `44 m` + głaz + plac) | **≤ 1 100** | **≤ 200** |
| **6 · DW670** `dw670-20` | **8. Kościół pw. św. Piotra i Pawła w Suchowoli** `(771751, 642693)` | `1014 m` / km `47,80` | **Daleka panoramowa**: dwie białe wieże `30,2–30,6 m` czytane z wyższego grzbietu DK8 ponad zielenią parku | **Typowy z `lod2_shell`** (Hero tylko przy odnodze miejskiej) | **≤ 1 800** (`lod2_shell` + hełmy lub prosty hero `≤ 3 500`) | **≤ 550** | **≤ 180** |

*Uwaga dodatkowa dla Etapu 4 (`dw676-suprasl-05`, km `7,14`, `0 m` na osi):* **Estakada / wiadukt DW676 nad doliną Pilnicy** (`w542977574` `621,23 m`, ścieżka `w815051542` `627,34 m`, BDOT `3b1d746d-...` `RODZAJ=estakada`, `SZEROKOSC=12,0 m`, `NOSNOSC=45,0 t`) jest ważnym obiektem inżynierskim **na samej trasie** (`ortho_suprasl_wiadukt.jpg`), jednak w Wikimedia Commons nie odnaleziono zdjęć tego obiektu — pozostaje kandydatem na wariant **typowy z korektą podpór/niwelety** po wykonaniu własnej referencji terenowej.

---

## Etap 4 · DW676 Wygoda → Supraśl

Inwentaryzacja PBF w pasie etapu 4 i rejonie Supraśla wykazała **163 rekordy** kandydatów (`osm-kandydaci-etap456.csv`). Głównymi punktami rozpoznawczymi końca trasy są zespół Monasteru przy wjeździe oraz łukowy most na rzece Supraśl zamykający etap.

### 1. Zespół Monasteru (Ławry) Zwiastowania Przenajświętszej Bogurodzicy w Supraślu
- **Położenie i ID**: kafel `dw676-suprasl-08`, km `10,65–10,73`, **`25,8–83,8 m`** na wschód od osi DW676 (bezpośrednio przy Rondzie Aleksandra Chodkiewicza i wjeździe ul. Piłsudskiego / Klasztornej 1).
  - Cerkiew Zwiastowania NMP: OSM `w162949009` `(789485, 602746)`, BDOT `2C9A9AB4-047E-0F0D-E053-CA2BA8C04DCD`.
  - Brama-dzwonnica: OSM `w162949127` `(789417, 602741)`, BDOT `2C9A9AB3-D3E0-0F0D-E053-CA2BA8C04DCD` (`30,86 m` od osi!).
  - Skrzydło klasztorne południowo-zachodnie: OSM `w421661945` `(789491, 602707)`, BDOT `2C9A9AB4-B948-0F0D-E053-CA2BA8C04DCD` (`25,82 m` od osi!).
  - Pałac Archimandrytów (Muzeum Ikon, skrzydło wschodnie): BDOT `2C9A9AB3-C3A8-0F0D-E053-CA2BA8C04DCD`, `n1747326748`.
  - Cerkiew św. Jana Teologa (północno-zachodnia): OSM `w499893068` `(789440, 602787)`, BDOT `2C9A9AB4-047D-0F0D-E053-CA2BA8C04DCD` (`61,21 m` od osi).
- **Wymiary (OSM, BDOT10k, LoD1/LoD2, NMT)**:
  - **NMT 1 m (2025)**: dziedziniec cerkwi `133,21 m`, jezdnia DW676 przy wjeździe `132,33 m`, rondo na SW `129,81 m` n.p.m.
  - **Cerkiew Zwiastowania**: rzut `35,08 × 20,63 m` (`536,25 m²` OSM / `536,19 m²` LoD2), **LoD1 `25,10 m`**, **LoD2 `51,00 m`** (`z=131,57..182,57`, połacie szczytów/korpusu `36,8 m`, centralna latarnia/wieża `51,0 m`).
  - **Brama-dzwonnica**: rzut `15,90 × 7,96 m` (`125,37 m²`), **LoD1 `17,30 m`**, **LoD2 `33,43 m`** (korpus `20,39 m`, cebulasta kopuła i hełm `33,43 m`).
  - **Klasztor (skrzydło SW)**: rzut `110,48 × 31,39 m` (`1 619,06 m²`, `3` kond.), **LoD1 `11,62 m`**, **LoD2 `14,49 m`**.
  - **Pałac Archimandrytów**: rzut `77,36 × 27,56 m` (`1 547,12 m²`, `4` kond.), **LoD1 `16,05 m`**, **LoD2 `22,17 m`**.
  - **Cerkiew św. Jana Teologa**: rzut `21,47 × 13,69 m` (`261,98 m²`), **LoD1 `8,90 m`**, **LoD2 `10,96 m`**.
- **Widoczność z drogi**: **bezpośrednia i dominująca** (`monaster_01_widok_dw676_rondo.jpg`, `ortho_suprasl_monaster.jpg`). Z ronda DW676 wzdłuż osi ul. Piłsudskiego pomiędzy zielonym płotem a wjazdem widać całą białą barokową bramę-dzwonnicę z czarnym hełmem, dwukondygnacyjne białe skrzydła klasztorne pod czerwoną dachówką oraz ceglaną obronną bryłę cerkwi z czterema narożnymi basztami i centralną latarnią. Widoczność w silniku `UNVERIFIED`.
- **Cechy wizualne ze zdjęć (`monaster_01..05`)**: kontrast **białego tynku** skrzydeł i barokowej bramy-dzwonnicy (czarne hełmy blaszane, naczółek z krzyżem `IC XC NI KA`), **czerwonej ceramicznej dachówki** z lukarnami oraz **czerwonej cegły gotyckiej** cerkwi obronnej z białymi blendami szczytów i okrągłymi okulusami.
- **Propozycja i budżet**: **Hero** (`hero_building` dla cerkwi, bramy-dzwonnicy, głównego skrzydła przy DW676 i ogrodzenia + `lod2_shell` dla tylnych skrzydeł). Budżet zespołu: **LOD0 `≤ 14 500`** tris (cerkiew `≤ 5 800`, brama-dzwonnica `≤ 2 400`, skrzydła klasztorne `≤ 4 300`, ogrodzenie/detale `≤ 2 000`), **LOD1 `≤ 3 600`**, **LOD2 `≤ 450`**; `4–5` współdzielonych zestawów PBR (`brick_*`, `plaster_white`, `roof_tile_red`, `roof_metal_graphite`).
- **Referencje (`ref/monaster_*.jpg`)**:
  1. `monaster_01_widok_dw676_rondo.jpg` (960×575) — BogTar200917, CC BY-SA 4.0.
  2. `monaster_02_lot_cala_lawra.jpg` (960×640) — Szymon Staniec, CC BY 4.0.
  3. `monaster_03_brama_dzwonnica.jpg` (640×960) — Szymon Staniec, CC BY 4.0.
  4. `monaster_04_cerkiew_zwiastowania.jpg` (960×640) — Szymon Staniec, CC BY 4.0.
  5. `monaster_05_palac_opatow_rzeka.jpg` (960×640) — Szymon Staniec, CC BY 4.0.

### 2. Most łukowy DW676 na rzece Supraśl
- **Położenie i ID**: kafel `dw676-suprasl-08`, km `11,20–11,27`, **`0 m`** (**na trasie DW676**, końcowy przejazd etapu 4). OSM: `w61216958` (`bridge=yes`, `highway=secondary`, `ref=676`, `maxspeed=90`, `surface=asphalt`, długość **`72,75 m`**), obrys mostu `w658394269` (`man_made=bridge`, **`bridge:structure=arch`**), kładka pieszo-rowerowa `w658394270` (`72,74 m`, `7,14 m` na wschód od osi jezdni) nad rzeką `w542750326` (`Supraśl`). BDOT10k (`2002`): `OT_BUIN_L` `2C9A9AB4-EF60-0F0D-E053-CA2BA8C04DCD` (`RODZAJ=most`, `KONSTRUKCJA=stała`, `NOSNOSC=80,0 t`).
- **Wymiary (OSM, BDOT10k, ortofoto, NMT)**:
  - **Długość i szerokość**: obrys OSM `72,77 × 16,77 m` (`1 219,84 m²`), BDOT `OT_BUIN_L` długość przęsła `55,0 m`, `SZEROKOSC=10,0 m`, jezdnia `6,0 m` asfalt.
  - **Geometria łuków z ortofoto (`ortho_suprasl_most_zoom.jpg`)**: **dwa równoległe stalowe łuki paraboliczne (most typu Langera / z jazdą dołem)** rozpięte na jednym głównym przęśle nad korytem Supraśli, **`8` pól wieszaków** spiętych u góry **`7` kratowymi stężeniami wiatrowymi w kształcie X** oraz dwoma portalami krańcowymi z żółtymi oznaczeniami skrajni; po wschodniej stronie wspornikowy chodnik/ścieżka rowerowa.
  - **NMT 1 m (2025)**: koryto rzeki `121,17 m`, przyczółki/dojazdy `125,32–127,23 m` → prześwit pod pomostem `~4,2–6,0 m` (`WORKING_VALUE`).
- **Widoczność z drogi**: **na trasie**, poprzedzony prostym dojazdem wzdłuż łąk nad rzeką po minięciu Monasteru; łuki i górne stężenia X przechodzą bezpośrednio nad kabiną ciężarówki.
- **Luka referencyjna (`UNVERIFIED`)**: na Wikimedia Commons dostępne są 2 ujęcia lotnicze pokazujące biało-srebrne łuki mostu z oddali nad doliną (`suprasl_most_01_dolina_most_w_tle.jpg`) oraz kontekst doliny i DW676 za Supraślem (`02`, `03`), brak jednak zbliżenia naziemnego na wieszaki, łożyska i przekrój pod pomostem (`UNVERIFIED` szczegółów konstrukcji spodu — do potwierdzenia zdjęciem terenowym).
- **Propozycja i budżet**: **Hero** (`truss_bridge` wariant łukowy ze ściągiem na bazie `ortho_suprasl_most_zoom.jpg`, wzorzec ADR 0320). Budżet: **LOD0 `≤ 12 000`** tris (dwa łuki paraboliczne, 16 wieszaków, 7 stężeń X, portale, wspornikowa kładka i balustrady), **LOD1 `≤ 3 200`**, **LOD2 `≤ 700`**; `3–4` współdzielone materiały (`truss_steel`, `bridge_concrete`, `viaduct_steel`, `hazard_stripes`).
- **Referencje (`ref/suprasl_most_*.jpg`)**:
  1. `suprasl_most_01_dolina_most_w_tle.jpg` (960×640) — Szymon Staniec, CC BY 4.0 (w głębi po prawej widoczne białe łuki mostu DW676).
  2. `suprasl_most_02_dolina_rzeki_kontekst.jpg` (960×640) — Sylwpak, CC BY-SA 4.0 (otwarcie doliny Supraśli).
  3. `suprasl_most_03_dw676_za_supraslem.jpg` (720×960) — Krzysztof Kundzicz, CC BY-SA 3.0 (przekrój i otoczenie leśne DW676).

### 3. Kościoły św. Trójcy, NMP Królowej Polski i Pałac Buchholtza (panorama Supraśla)
- **Położenie i ID**: kafel `dw676-suprasl-08`, km `10,59` (`339–559 m` na wschód od osi DW676):
  - Kościół NMP Królowej Polski: OSM `w300559451` `(789488, 602295)`, `338,9 m` od osi, `415,1 m²`, **LoD1 `12,67 m`**, **LoD2 `42,87 m`** (wysoka neogotycka iglica nad drzewami).
  - Kościół pw. Świętej Trójcy: OSM `w300558776` `(789549, 602140)`, `503,2 m` od osi, `421,7 m²`, **LoD1 `9,73 m`**, **LoD2 `31,91 m`** (biała bryła, czerwony dach, wieża z hełmem).
  - Pałac Buchholtza: OSM `n2788684422` `(789882, 602335)`, `559,4 m` od osi, `634,8 m²` w LoD2, **LoD1 `12,96 m`**, **LoD2 `13,41 m`**.
- **Widoczność z drogi**: obiekty stoją w głębi historycznej zabudowy za parkiem i pierzeją domów; przy zjeździe z DW676 na rondo widoczne mogą być głównie wyższe partie obu wież kościelnych (`42,9 m` i `31,9 m`) ponad koronami drzew (`UNVERIFIED` z wysokości kabiny).
- **Propozycja i budżet**: **Typowy kontekst + `lod2_shell` dla obu kościołów** (bez pełnego modelowania detali jak przy Monasterze). Budżet łączny: **LOD0 `≤ 1 200`** tris (`lod2_shell` obu kościołów po `~150–300` tris + typowy budynek pałacu), **LOD1 `≤ 450`**, **LOD2 `≤ 160`**.
- **Referencje (`ref/suprasl_miasto_*.jpg`)**:
  1. `suprasl_miasto_01_panorama_koscioly.jpg` (960×640) — Szymon Staniec, CC BY 4.0.
  2. `suprasl_miasto_02_widok_ogolny.jpg` (960×640) — Szymon Staniec, CC BY 4.0.
  3. `suprasl_miasto_03_kosciol_trojcy.jpg` (960×720) — Danuta Ruminowicz, CC BY-SA 3.0 pl.
  4. `suprasl_miasto_04_palac_buchholtza.jpg` (960×640) — Szymon Staniec, CC BY 4.0.

---

## Etap 5 · DK8 N Katrynka → Korycin → Kumiałka

Skan etapu 5 dał **77 rekordów** kandydatów (`osm-kandydaci-etap456.csv`). Najbardziej charakterystycznym miejscem przejazdu jest odcinek przez Korycin (`dk8-korycin-17`), gdzie DK8 mija wprost zespół neogotyckiego kościoła i przechodzi obrzeżem Rynku.

### 4. Kościół Znalezienia i Podwyższenia Krzyża Świętego i dzwonnica w Korycinie
- **Położenie i ID**: kafel `dk8-korycin-17`, km `25,27–25,31` (na trasie DK8):
  - Kościół: OSM `w250614678` `(771948, 627350)`, **`31,12 m`** na wschód od osi DK8; BDOT10k `2011:OT_BUBD_A` `2ED380A8-3E12-5AC4-E053-CA2BA8C0AB34`.
  - Dzwonnica z kamienia polnego: OSM `w495563770` `(771900, 627363)`, **`12,64 m`** od osi DK8 (tuż przy poboczu na NW od fasady); BDOT10k `2ED380A8-51FE-5AC4-E053-CA2BA8C0AB34`.
- **Wymiary (OSM, BDOT10k, LoD1/LoD2, NMT + kalibracja `ShiftN`)**:
  - **Kościół w planie**: OSM `53,43 × 34,91 m` (`1 453,02 m²`), BDOT `54,89 × 34,33 m` (`1 393,62 m²`).
  - **Dzwonnica w planie**: OSM `7,94 × 7,93 m` (`62,89 m²`), BDOT `8,23 × 7,34 m` (`59,97 m²`).
  - **NMT 1 m (2025)**: teren pod kościołem `140,06 m`, przy dzwonnicy `139,70 m`, jezdnia DK8 `137,55 m` (`+2,5 m` wyniesienia działki kościelnej nad drogę).
  - **Wysokości**: dzwonnica **LoD1 `10,53 m`**; korpus kościoła **LoD1 `17,03 m`**, **LoD2 `22,83 m`** (okap nawy `13,16 m`, kalenica nawy/transeptu `17,98–18,13 m`, murowana nasada wież `22,83 m`). GUGiK LoD2 2017 uciął dwie stalowe **ażurowe iglice wież** oraz sygnaturkę. Kalibracja pionowa na prostowanym zdjęciu `korycin_kosciol_02_bok_s_shiftn.jpg` (`960×644`, względem okapu nawy `13,16 m`) daje całkowitą wysokość wież z krzyżami **`~36–38,5 m`** (`WORKING_VALUE`).
- **Widoczność z drogi**: **znakomita, bez przesłon** (`ortho_korycin_kosciol.jpg`). Fasada z dwiema wysokimi wieżami jest zwrócona wprost na zachód ku jezdni DK8, a przed nią stoi jedynie niski kamienny mur i wolnostojąca kamienna dzwonnica `12,6 m` od osi drogi. W nocy fasada jest podświetlona (`korycin_kosciol_01`).
- **Cechy wizualne ze zdjęć (`korycin_kosciol_01..05`)**: **żółtawo-ochrowa cegła** (ważna korekta wobec domysłu czerwonej cegły!), **białe tynkowane blendy** ostrołukowe i rozeta nad portalem, dekoracyjny fryz ceglany pod okapem, **jasnosrebrzysto-szary dach z blachy** na rąbek, **dwa wysokie ażurowe hełmy wież** oraz strzelista sygnaturka nad skrzyżowaniem naw; dzwonnica z **łupanego kamienia polnego** z białymi obramieniami i ciemnym dachem namiotowym.
- **Propozycja i budżet**: **Hero** (`hero_building` zespół: kościół z oboma hełmami + kamienna dzwonnica + kamienne ogrodzenie wzdłuż DK8). Budżet: **LOD0 `≤ 9 500`** tris (kościół z przyporami i hełmami `≤ 6 800`, dzwonnica `≤ 900`, ogrodzenie/schody `≤ 1 800`), **LOD1 `≤ 2 400`** (hełmy jako pełne ostrosłupy z iglicą), **LOD2 `≤ 350`**; `4–5` współdzielonych zestawów (`brick_yellow` / `plaster_white` / `roof_metal_grey` / `fieldstone` / `truss_steel`).
- **Referencje (`ref/korycin_kosciol_*.jpg`)**:
  1. `korycin_kosciol_01_sylwetka_dk8_noc.jpg` (960×657) — Andrzej Miecznik, CC BY-SA 4.0.
  2. `korycin_kosciol_02_bok_s_shiftn.jpg` (960×644) — Andrzej Miecznik, CC BY-SA 4.0.
  3. `korycin_kosciol_03_fasada_dzien.jpg` (960×720) — Krzysztof Kundzicz, CC BY-SA 3.0.
  4. `korycin_kosciol_04_bok_n_wieze.jpg` (720×960) — Krzysztof Kundzicz, CC BY-SA 3.0.
  5. `korycin_kosciol_05_dzwonnica.jpg` (720×960) — Krzysztof Kundzicz, CC BY-SA 3.0.

### 5. Rynek w Korycinie (plac, pomniki, Urząd Gminy)
- **Położenie i ID**: kafel `dk8-korycin-17`, km `25,80–25,85`, **`151–230 m`** na zachód od osi DK8. OSM: pomnik `n5966264464` (`Gmina Korycin 1995`, `206 m`), `n6897688125` (`Truskawki`, `191 m`), `n13142995929` (Figura św. Jana Nepomucena, `151 m`), `n6897650411` (`Św. Jan Paweł II`, `230 m`), Urząd Gminy `w250643834` (`519,3 m²`, `29,71 × 26,06 m`, `230 m` od osi), OSP `w250643835` (`258,8 m²`, `268 m`). BDOT10k: place `OT_PTPL_A` (`5 052,49 m²` `97,74 × 62,83 m` + `2 773,06 m²` `63,37 × 54,13 m`).
- **Wysokości i otoczenie (LoD1/LoD2, NMT)**: NMT na Rynku `133,91 m`, na DK8 obok `130,02 m` (`+3,9 m` nad DK8); otaczająca zabudowa przy rynku ma `1–2` kondygnacje (`5,0–11,6 m` w LoD1, kalenice `6,1–13,3 m` w LoD2).
- **Widoczność z drogi**: **ukośna i częściowo przysłonięta** (`ortho_korycin_rynek.jpg`) — między DK8 a płytą Rynku stoi rząd zabudowań i drzewa od wschodu, natomiast od północnego wschodu otwiera się pas łąki, przez który mogą być widoczne dachy kamienic i Urzędu Gminy (`UNVERIFIED` z kabiny).
- **Propozycja i budżet**: **Typowy kontekst** (`paved_area` dla kratowanej płyty granitowej z `ortho_korycin_rynek_zoom.jpg`, `monument_kit` dla białego obelisku z orłem oraz regułowa typologia `biurowiec`/`kamienica` dla Urzędu Gminy bez oddzielnego modelu hero z Blendera). Budżet: **LOD0 `≤ 2 800`** tris (płyta `≤ 500`, obelisk + ławki + mała arch. `≤ 2 300`), **LOD1 `≤ 900`**, **LOD2 `≤ 150`**.
- **Referencje (`ref/korycin_rynek_*.jpg`)**:
  1. `korycin_rynek_01_pano.jpg` (960×296) — Krzysztof Kundzicz, CC BY-SA 3.0.
  2. `korycin_rynek_02_obelisk_plac.jpg` (720×960) — Zala, CC BY-SA 4.0.
  3. `korycin_rynek_03_urzad_gminy.jpg` (960×720) — Krzysztof Kundzicz, CC BY-SA 3.0.
  4. `korycin_rynek_04_zielen_plac.jpg` (960×549) — Przykuta, CC BY-SA 4.0.

---

## Etap 6 · DW670 Mońki → Goniądz → Suchowola

Skan etapu 6 objął **244 rekordy** kandydatów (`osm-kandydaci-etap456.csv`). Z obwodowych odcinków DW670/DK8 kluczowymi dominantami są wyniesiony nad dolinę Biebrzy kościół w Goniądzu oraz centrum Suchowoli u podnóża grzbietu DK8.

### 6. Kościół pw. Świętej Agnieszki w Goniądzu
- **Położenie i ID**: kafel `dw670-02`, km `16,69`, **`433,6 m`** na północ od osi obwodowej DW670 (`(747739, 631109)` EPSG:2180). OSM `w301589039` (`building=church`, `start_date=1922..1924`), BDOT10k `2008:OT_BUBD_A` `2002917F-A879-5C99-E053-CC2BA8C01CFC`.
- **Wymiary (OSM, BDOT10k, LoD1/LoD2, NMT + NMPT 2025)**:
  - **Rzut**: OSM `43,54 × 30,91 m` (`911,40 m²`), BDOT `42,17 × 30,93 m` (`874,26 m²`), `OT_PTPL_A` plac przykościelny `1 728,68 m²`.
  - **NMT 1 m (2024/2025)**: szczyt skarpy pod kościołem **`139,02 m`** n.p.m., wobec **`121,50 m`** na DW670 na południu (`+17,5 m`) i **`113,96 m`** nad Biebrzą na zachodzie (`+25,1 m`).
  - **Wysokości**: **LoD1 `14,90 m`** (`z=138,23..153,13`), **LoD2 `33,26 m`** (`z=138,02..171,28`, kalenica nawy `22,66 m`, szczyty hełmów `33,26 m`), **NMPT 2025 max `174,91 m`** → rzeczywista wysokość całkowita z krzyżami na wieżach wynosi **`~35,9 m`** nad terenem kościoła (czyli **`~53–61 m`** ponad poziomem jazdy na DW670!).
- **Widoczność z drogi**: **bardzo dobra dominanta sylwetkowa** (`goniadz_01_panorama_skarpa.jpg`). Mimo dystansu `434 m` i drzew przy samym kościele, wysoka skarpa `+17,5..25 m` wynosi białe wieże i ciemną sygnaturkę wysoko ponad linię zabudowy i dolinę Biebrzy. Z bliskiej odległości przy skręcie w ul. Mickiewicza dodatkową cechą jest mur z kamienia polnego (`goniadz_02`).
- **Cechy wizualne (`goniadz_01..04`)**: **jasnobiały tynk** z pilastrami i ciągłym rzędem **okrągłych okien (okulusów)** w nawie głównej, bocznych oraz w ośmiobocznej kaplicy wschodniej; **ciemnografitowy dach z blachy na rąbek**, dwie symetryczne wieże frontowe o neobarokowych stopniowanych hełmach, smukła sygnaturka nad prezbiterium oraz **ogrodzenie z kamienia polnego**.
- **Propozycja i budżet**: **Hero warunkowo / `lod2_shell` wieżowy** — dla samej obwodnicy DW670 (`434 m`) wystarczy wierna bryła z obiema wieżami, sygnaturką i okulusami w palecie białej/grafitowej (zdecydowanie lepiej niż generyczne LoD1 `14,9 m` bez wież!), a w przypadku odnogi przez miasto — pełny `hero_building` z murem kamiennym. Budżet: **LOD0 `≤ 4 800`** tris (cel `3 000–4 200` w wariancie `hero_building` lub `≤ 400` jako wzbogacony `lod2_shell`), **LOD1 `≤ 1 300`**, **LOD2 `≤ 250`**; `3` współdzielone materiały (`plaster_white`, `roof_metal_graphite`, `fieldstone`).
- **Referencje (`ref/goniadz_*.jpg`)**:
  1. `goniadz_01_panorama_skarpa.jpg` (640×480) — Dixi, CC BY-SA 3.0 (widok sylwetki nad skarpą od strony doliny Biebrzy).
  2. `goniadz_02_bok_wieze_mur.jpg` (960×720) — 7alaskan, CC BY-SA 3.0.
  3. `goniadz_03_fasada_zachod.jpg` (960×720) — geo573, CC BY 3.0.
  4. `goniadz_04_prezbiterium_kaplica.jpg` (960×720) — Danuta Rauminowicz, CC BY-SA 3.0 pl.

### 7. Suchowola — Środek Europy i Łuk z Krzyżem Papieskim (Plac Kościuszki)
- **Położenie i ID**: kafel `dw670-20`, km `47,80`, **`1 000–1 024 m`** na zachód od osi końcowego odcinka DK8 (`(772773, 642498)`). OSM: **Łuk z Krzyżem Papieskim** `w443353530` `(771758, 642615)`, **Geograficzny Środek Europy** `n4404638489` `(771758, 642629)` (głaz z 1775 r.), pomnik ks. Jerzego Popiełuszki `n3254425958` `(771756, 642602)`, fontanna `w443353528` (`165,7 m²`). BDOT10k: płyty placów `OT_PTPL_A` (`3 696 m²` + `2 873 m²`).
- **Wymiary (OSM, NMT + NMPT 2025, zdjęcia)**:
  - **Łuk Papieski (`w443353530`)**: rozpiętość pozioma w OSM `mrr = [44,00, 1,69] m` (`74,26 m²`), podstawa w Parku Miejskim przy owalnej fontannie; w **NMPT 2025** max `160,95 m` przy NMT `142,58 m` (`18,37 m` na siatce 1 m LiDAR, która uśrednia cienki szczyt kratownicy); z proporcji na zdjęciu czołowym `suchowola_centrum_01_luk_papieski.jpg` względem rozpiętości `44,0 m` szacowana wysokość łuku wynosi **`~22–26 m`** (`WORKING_VALUE`).
  - **Różnica terenu względem DK8**: NMT na placu `142,58 m`, na osi DK8 na wschodzie `156,72 m` (**DK8 biegnie grzbietem `+14,1 m` wyżej niż Plac Kościuszki**).
- **Widoczność z drogi**: z osi etapu 6 po obwodowej DK8 obiekt znajduje się w odległości `~1,0 km` w dolinie, częściowo osłonięty zabudową wschodniej pierzei i drzewami parku — górna część białego łuku może pojawiać się ponad dachami jako daleki znak orientacyjny (`UNVERIFIED` z kabiny). W pełni czytelny dopiero po wjeździe w miasto ul. Augustowską.
- **Cechy wizualne (`suchowola_centrum_01..04`)**: szeroki **biały stalowy łuk kratowy** o przekroju prostokątnym z zawieszonym w kluczu **złoto-żółtym krzyżem stalowym**, u stóp owalna fontanna, pomnik z brązu i **granitowy głaz Środka Europy** na brukowanej róży kompasu.
- **Propozycja i budżet**: **Typowy kontekst / `monument_kit`** dla samego przejazdu DK8 (lub **Hero** w razie dodania zjazdu/zlecenia do centrum Suchowoli). Kratownica przestrzenna o rozpiętości `44 m` jako uproszczona prętowa/alpha-testowa bryła: **LOD0 `≤ 3 800`** tris (kratownica łuku `≤ 2 400`, głaz + fontanna + plac `≤ 1 400`), **LOD1 `≤ 1 100`**, **LOD2 `≤ 200`**.
- **Referencje (`ref/suchowola_centrum_*.jpg`)**:
  1. `suchowola_centrum_01_luk_papieski.jpg` (960×720) — Gadacz, CC BY-SA 4.0.
  2. `suchowola_centrum_02_kamien_europy.jpg` (960×720) — Krzysztof Kundzicz, CC BY-SA 3.0.
  3. `suchowola_centrum_03_luk_krata.jpg` (720×960) — Krzysztof Kundzicz, CC BY-SA 3.0.
  4. `suchowola_centrum_04_plac_kosciuszki.jpg` (960×540) — Rakoon, CC0.

### 8. Kościół pw. Świętych Apostołów Piotra i Pawła w Suchowoli
- **Położenie i ID**: kafel `dw670-20`, km `47,80`, **`1 014,4 m`** na zachód od osi DK8 (`(771751, 642693)` EPSG:2180, północna część Placu Kościuszki). OSM `w250863145` (`building=church`, `heritage=2`), BDOT10k `2011:OT_BUBD_A` `2ED380A8-4129-5AC4-E053-CA2BA8C0AB34`.
- **Wymiary (OSM, BDOT10k, LoD1/LoD2, NMT + NMPT 2025)**:
  - **Rzut**: OSM `52,82 × 22,81 m` (`1 060,04 m²`), BDOT `52,75 × 22,72 m` (`1 053,61 m²`).
  - **NMT 1 m**: podstawa `143,10 m` n.p.m. (`−13,6 m` poniżej osi DK8 na wschodzie).
  - **Wysokości**: **LoD1 `15,58 m`**, **LoD2 `30,57 m`** (`z=142,24..172,81`, kalenica nawy `19,14 m`, dwie wieże frontowe `30,43–30,57 m`), **NMPT 2025 max `173,27 m`** → wysokość całkowita **`30,17–30,57 m`**.
- **Widoczność z drogi**: z wyżej położonej obwodnicy DK8 (`~1,0 km`) obie białe wieże z ciemnymi ostrosłupowymi hełmami stanowią główny punkt orientacyjny Suchowoli ponad zabudową i drzewami parku (`UNVERIFIED` z kabiny).
- **Cechy wizualne (`suchowola_kosciol_01..03`)**: klasycystyczna **jasnoszaro-biała fasada** z trójkątnym naczółkiem, czterema niszami figuralnymi i dwiema kwadratowymi wieżami o **ciemnografitowych hełmach ostrosłupowych**; **ciemnoszary dach** z blachy, wokół działki **mur z kamienia polnego**.
- **Propozycja i budżet**: **Typowy z `lod2_shell`** dla obecnego przebiegu etapu 6 (zachowanie pełnych wież `30,6 m` w dalekim widoku przy minimalnym koszcie **LOD0 `≤ 1 800`** tris, **LOD1 `≤ 550`**, **LOD2 `≤ 180`**, bez rzeźbienia detali fasady dopóki trasa nie wchodzi na Plac Kościuszki).
- **Referencje (`ref/suchowola_kosciol_*.jpg`)**:
  1. `suchowola_kosciol_01_fasada.jpg` (820×960) — Yarl, CC BY-SA 3.0.
  2. `suchowola_kosciol_02_ukos_mur.jpg` (960×720) — Krzysztof Kundzicz, CC BY-SA 3.0.
  3. `suchowola_kosciol_03_bok_park.jpg` (960×720) — Krzysztof Kundzicz, CC BY-SA 3.0.

---

## Dowody, testy i stan końcowy

- **Katalog dowodów (`artifacts/agy-landmarks-etap456-s25/` w worktree i repo głównym)**:
  - `WYNIKI.md` — niniejszy raport.
  - `ref/` — **32** zweryfikowane miniatury Wikimedia Commons (`≤ 960 px`), **14** wycinków ortofoto GUGiK 0,25 m (`ortho_*.jpg`), rejestr licencji/autorów/SHA-256 [`ref/REFERENCJE.md`](ref/REFERENCJE.md) i `ref/manifest.jsonl`.
  - Inwentarz i skrypty odtworzeniowe: `osm-kandydaci-etap456.csv` (`484` rekordy kandydatów z `podlaskie-261108.osm.pbf`), `gis_summary.txt`, `osm_*.json`, `bdot_*.json`, `lod_*.json`, `commons_*.json` oraz `scan_osm.py`, `inspect_osm_456.py`, `inspect_gugik_456.py`, `summarize_gis_456.py`, `measure_heights_and_los.py`, `measure_extra.py`, `fetch_commons_456.py`, `curate_refs_456.py`.
- **Zmiany w kodzie generatora, scenach, `ProjectSettings/`, `Packages/`, `.asmdef`**: **0 → 0**.
- **Testy budżetowe**: `tests/gis/test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py` przez `wgpy.cmd` — **63 passed in 79.87s** (log [`testy.txt`](testy.txt)).
- **Czego nie zrobiono**: zgodnie z poleceniem nie uruchamiano Unity ani `build_world`, nie generowano scen ani renderów `High clear/overcast`; widoczność obiektów z wysokości kabiny na nowych kaflach (`definition_only`) pozostaje `UNVERIFIED`, a brakujące zbliżenia konstrukcyjne mostu łukowego DW676 i estakady nad Pilnicą (`w542977574`) wymagają zdjęć terenowych przed modelowaniem.

**Następny krok dla lidera:**
```powershell
Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\agy-landmarks-etap456-s25\ref\REFERENCJE.md
```
