# Wyniki — referencje do hero assetów etapów 2–3 (`agy-hero-research-s25`)

Gałąź `agy-hero-research-s25`. Research dla trzech obiektów priorytetowych wskazanych w `artifacts/codex-landmarks-etap23-s25/WYNIKI.md` (etap 2 DW678 i etap 3 DK65): **mostu DW678 na Narwi**, **przeprawy DK65 przez Biebrzę (+ most kolejowy w Osowcu)** oraz **kościoła Trójcy Przenajświętszej i placu w Grajewie**. Wzór zestawienia i propozycji budżetów: `artifacts/codex-hero-raduly-s25/WYNIKI.md`, ADR 0067, ADR 0070 i ADR 0320.

> Wszystkie zdjęcia referencyjne w `ref/` to miniatury `≤ 960 px` z Wikimedia Commons (CC BY-SA / CC BY / Public domain) oraz wycinki ortofotomapy GUGiK (0,25 m). Zakaz Google Maps / Street View / Earth zachowany. Nie uruchamiano Unity ani `build_world`; wartości nieodczytane wprost z danych oznaczono `WORKING_VALUE` lub `UNVERIFIED`.

---

## Zbiorcze porównanie propozycji budżetów trójkątów (wzór: `codex-hero-raduly-s25`)

| Obiekt (kafel) | Wariant bazowy / regułowy | Hero LOD0 (High) | Hero LOD1 (Low / śr. dyst.) | Hero LOD2 (daleki) | Materiały / podsiatki |
|---|---:|---:|---:|---:|---|
| **Most DW678 na Narwi** (`dw678-09`, `208–213 m`) | ~5 000–7 000 tris samego osprzętu pomostu (`parapet` + `soffit` + filary co 30 m, szacunek z ADR 0067 `WORKING_VALUE`) | **≤ 14 000** (cel `9 500–12 500`) | **≤ 5 000** (cel `3 200–4 200`) | **≤ 1 500** (cel `900–1 200`) | `3–4` współdzielone (`bridge_concrete`, `truss_steel`, `viaduct_steel` alpha, `asphalt`/`sidewalk_paving` z pasa) |
| **Przeprawa DK65 + mosty kolejowe na Biebrzy** (`dk65-grajewo-09`) | drogowy: ~2 000–3 000 tris osprzętu; kolej: brak (`rail` wyłączony / bez kraty, ADR 0217) | **≤ 19 500** łącznie: drogowy `≤ 6 500` + 2× kolej `≤ 13 000` (cel `14 000–17 000`) | **≤ 5 400** (`≤ 2 200` drogowy + `≤ 3 200` kolej) | **≤ 1 400** (`≤ 600` + `≤ 800`) | `4–5` współdzielonych (`bridge_concrete`, `truss_steel`, `truss_rail_blue`, `facade_green`/malowany gzyms, rdzawa stal); dla porównania most w Tykocinie ADR 0320: `26 154` / `5 302` |
| **Kościół Trójcy Przenajświętszej + dzwonnica + Plac Niepodległości w Grajewie** (`dk65-grajewo-23`) | kościół regułowy BDOT: ~2 000–3 500 tris (płaski dach/bryła 14,5 m bez wieży 35 m i bez łuków); plac: brak pomnika | **≤ 11 500** łącznie: kościół `≤ 4 500`, dzwonnica `≤ 900`, ogrodzenie `≤ 1 800`, pomnik + mała arch. `≤ 4 100`, płyta `≤ 600` (cel `8 500–10 500`) | **≤ 2 600** (kościół `≤ 1 200`, dzwonnica `≤ 250`, ogrodzenie `≤ 400`, pomnik+plac `≤ 750`) | **≤ 350** (bryła kościoła z iglicą wieży dla dalekiej dominanty) | `5–6` współdzielonych zestawów PBR (`plaster_*`, `roof_metal_graphite`, `facade_trim`, `monument_granite`, `fence_anthracite`), `0` własnych map 2K (wzorzec: Radule `1 001` / `725` tris, Rynek Tykocin `35 872` / `3 334` tris) |

Wszystkie trzy obiekty mieszczą się z dużym zapasem w budżecie klatki `≤ 2 000 000` tris High (`docs/06 §6`, ADR 0221/0327) oraz w relacji do analogicznych wdrożeń (`viaduct_biezenstwa`, `truss_bridge` Tykocin `26 154` tris, `radule_church` `1 001` tris).

---

## 1. Most DW678 na Narwi (`dw678-09`, rejon Baciuty–Bokiny)

### Wymiary z OSM, BDOT10k i GUGiK
- **Położenie i ID**: kafel `dw678-09` (km `16,83`, na trasie DW678), kotwica `(763948, 583494)` EPSG:2180. OSM: droga `w87573970` (`bridge=yes`, `highway=secondary`, `ref=678`, `lanes=2`, `maxspeed=90`, `maxspeed:hgv=70`), ciąg pieszo-rowerowy `w578730394` (`highway=cycleway`, `bridge=yes`, `surface=asphalt`), obrys mostu `w1040531674` (`man_made=bridge`), punkt widokowy `n4799310526` („Widok na Narew”, przy zachodnim końcu), słupek `n4680836102` (`distance=20`). BDOT10k (`2002`): `OT_BUIN_L` `2C9A9AB4-F0E4-0F0D-E053-CA2BA8C04DCD` (`RODZAJ=most`, `KONSTRUKCJA=stała`).
- **Długość**:
  - BDOT10k `OT_BUIN_L` / `OT_SKJZ_L`: **`208,0 m`** (`(763842,84; 583512,20)` → `(764047,75; 583476,50)`).
  - OSM `w87573970` / `w578730394` / `w1040531674`: **`213,23 m`** (`(764053,33; 583476,15)` → `(763843,16; 583512,20)`).
- **Szerokość i przekrój poprzeczny**:
  - BDOT10k `OT_BUIN_L`: `SZEROKOSC = 11,1 m`, nośność `30,0 t`, jezdnia `OT_SKJZ_L`: `SZEROKOSCNAWIERZCHNI = 6,6 m` (asfalt, 2 pasy).
  - OSM `w1040531674`: prostokąt zorientowany **`213,23 × 11,63 m`** (`2 479,68 m²`).
  - Na zdjęciu `ref/narew_01_most_dw678_poklad.jpg` i `ref/ortho_narew_zoom.jpg`: jezdnia dwupasmowa z dylatacją stalową, po obu stronach jezdni stalowe bariery energochłonne W-beam na słupkach dwuteowych; po **południowej** stronie (lewa na zdjęciu `narew_01`) wydzielony ciąg pieszo-rowerowy ~`1,5–1,8 m` (`WORKING_VALUE`, osobne way `w578730394`) z zewnętrzną stalową balustradą prętową; po **północnej** stronie wąska kapa serwisowa ~`0,6–0,8 m` (`WORKING_VALUE`) z balustradą.
- **Liczba przęseł i wysokość**:
  - **Liczba przęseł i rozpiętości**: `UNVERIFIED` — brak zdjęcia bocznego z poziomu gruntu w Wikimedia Commons; na ortofoto `ref/ortho_narew_zoom.jpg` widoczny prosty pomost belkowy bez kratownicy nad głównym korytem Narwi (~`35–40 m` szerokości po zachodniej stronie mostu) oraz nad rozległą doliną zalewową (~`150 m` na wschód). Szacunek roboczy na bazie rozpiętości sąsiednich obiektów belkowych: `6–7` przęseł po `~30–35 m` (`WORKING_VALUE`).
  - **NMT 1 m (GUGiK 2025)**: nasypy dojazdowe na obu przyczółkach **`122,82–122,89 m`** n.p.m., koryto rzeki i dolina **`114,19–116,01 m`** n.p.m. → prześwit pomostu nad doliną/wodą wynosi **`~7–8,5 m`** (`WORKING_VALUE`).
  - **GUGiK LoD1/LoD2**: `0` obiektów (mosty nie występują w LoD1/LoD2).

### Charakterystyczne cechy do odwzorowania (ze zdjęć `narew_01..05` i `ortho_narew_zoom`)
1. **Długa, prosta perspektywa pomostu nad otwartą doliną Narwi** (`~213 m`): z kabiny kierowca widzi długi korytarz barier W-beam i zewnętrznych balustrad o wyraźnym rytmie słupków, stalowe dylatacje poprzeczne na asfalcie oraz szerokie otwarcie na lustro rzeki po lewej/prawej i pasy trzcin (`narew_02`, `narew_04`, `narew_05`).
2. **Asymetryczny przekrój użytkowy**: wydzielony pas pieszo-rowerowy po południowej stronie (oddzielony od jezdni barierą W-beam) i węższa kapa techniczna po północnej, oba z szarymi balustradami z rdzawą patyną na górnym pochwycie (`narew_01`).
3. **Wyraźne przyczółki z betonowymi skrzydełkami i stożkami skarpowymi** na obu końcach nasypów (~`7 m` wyższych niż łąki zalewowe) oraz linia energetyczna niskiego/średniego napięcia krzyżująca dolinę w sąsiedztwie mostu (`narew_02`, `narew_03`).
4. **Sąsiedztwo**: na zachodnim końcu zatoczka/punkt `n4799310526` („Widok na Narew”) i droga gruntowa schodząca w dół nasypu (`ortho_narew_zoom.jpg`); brak ekranów akustycznych.

### Propozycja wdrożenia i budżetu trójkątów
- **Ścieżka techniczna**: `hero_bridge` (ADR 0067) lub dedykowany wariant belkowy w `streetscape/` podążający za wygenerowaną niweletą jezdni DW678 i ciągiem `w578730394` (jezdnia, krawężniki, kapy i W-beam z `roads.meshing`, a spód dźwigarów skrzynkowych/belkowych, skrzydełka przyczółków, filary, dylatacje i zewnętrzna balustrada z `hero_bridge`).
- **Propozycja budżetu**:
  - **LOD0**: `≤ 14 000` tris (cel `9 500–12 500`: ustrój belkowy/skrzynkowy 213 m `~3 200`, 5–6 filarów z oczepami `~1 400`, 2 przyczółki ze stożkami `~600`, balustrady zewnętrzne obustronne pełne/alpha `~4 500` lub alpha-test `~1 200`, odwodnienie i dylatacje `~800`).
  - **LOD1**: `≤ 5 000` tris (cel `3 200–4 200`: uproszczony spód bez odwodnienia i dylatacji, balustrady jako ciągła wstęga alpha-test).
  - **LOD2**: `≤ 1 500` tris (cel `900–1 200`: pryzma pomostu + filary).
- **Braki (`UNVERIFIED`)**: brak bocznego zdjęcia spod mostu (kształt przekroju dźwigara, dokładna liczba filarów i obecność/brak izbic pozostają `WORKING_VALUE` do potwierdzenia zdjęciem terenowym).

### Referencje Wikimedia Commons (`ref/narew_*.jpg`)
1. `narew_01_most_dw678_poklad.jpg` (960×720) — `File:Podlaskie - Łapy - Baciuty;Bokiny - DW678 20110827 02.JPG`, autor: **Krzysztof Kundzicz**, **CC BY-SA 3.0**.
2. `narew_02_rzeka_z_mostu.jpg` (960×720) — `File:Podlaskie - Łapy - Most DW678 - Narew 20110827 01.JPG`, autor: **Krzysztof Kundzicz**, **CC BY-SA 3.0**.
3. `narew_03_dojazd_baciuty_dw678.jpg` (720×960) — `File:Podlaskie - Turośń Kościelna - Baciuty - DW678 20110827 01.JPG`, autor: **Krzysztof Kundzicz**, **CC BY-SA 3.0**.
4. `narew_04_brzeg_bokiny.jpg` (960×720) — `File:Narew w Bokinach.jpg`, autor: **Krzysztof Dudzik-Górnicki (User:ToSter)**, **CC BY-SA 3.0**.
5. `narew_05_rozlewiska_npn.jpg` (960×720) — `File:Łódki w NPN.jpg`, autor: **Carminecapricorn**, **CC BY 3.0**.

---

## 2. Przeprawa DK65 przez Biebrzę (+ most kolejowy w Osowcu, `dk65-grajewo-09`)

### Wymiary z OSM, BDOT10k i GUGiK
- **Położenie i ID**: kafel `dk65-grajewo-09` (km `11,35`, na trasie DK65), kotwica `(741318, 630390)`. Most kolejowy leży **`79,11 m`** na południe od osi DK65 (minimalna odległość osi linii `w58806560` i `w97087559`; między środkami `81,06 m`).
- **A) Most drogowy DK65 na Biebrzy**:
  - OSM: `w58806560` (`bridge=yes`, `highway=primary`, `ref=65`, `lanes=2`, `maxaxleload=10`, długość **`82,51 m`**), obrys `w1039136841` (`man_made=bridge`, **`82,52 × 10,91 m`**, `899,62 m²`).
  - BDOT10k (`2008`): `OT_BUIN_L` `2002917F-B1A6-5C99-E053-CC2BA8C01CFC` (`RODZAJ=most`, długość **`75,04 m`**, `SZEROKOSC = 12,3 m`, nośność `30,0 t`), jezdnia `OT_SKJZ_L`: `SZEROKOSCNAWIERZCHNI = 7,0 m` (masa bitumiczna).
  - **Liczba przęseł**: **3 przęsła** potwierdzone bezpośrednio zdjęciem bocznym `ref/biebrza_01_most_drogowy_dk65_bok.jpg` (dwa filary pośrednie w korycie/na brzegu i dwa przyczółki). Szacunek podziału na bazie `ortho_biebrza_zoom.jpg`: `~21 + 33 + 21 m` (`WORKING_VALUE`, łącznie `75,04 m` między przyczółkami).
  - **NMT 1 m (GUGiK 2024/2025)**: nasypy dojazdowe **`112,98–113,02 m`** n.p.m., koryto i łąki **`106,37–106,82 m`** n.p.m. → wysokość pomostu nad wodą/brzegiem **`~6,3–6,6 m`**.
- **B) Sąsiednie mosty kolejowe na Biebrzy (linia nr 38)**:
  - OSM: aktywny tor `w97087559` (`bridge=yes`, `railway=rail`, `ref=38`, `gauge=1435`, `electrified=contact_line`, `voltage=3000`, długość **`64,32 m`**), obrys północnego mostu kratowego `w1039136843` (**`64,33 × 6,62 m`**, `425 m²` — czynny), obrys równoległego południowego mostu kratowego `w1039136842` (**`63,62 × 6,63 m`**, `421,62 m²` — nieużywany/starszy; minimalny prześwit między konstrukcjami **`2,03 m`**, osiowo **`8,70 m`**).
  - BDOT10k (`2008`): `OT_BUIN_L` `2002917F-B1D7-5C99-E053-CC2BA8C01CFC` (`RODZAJ=most`, długość **`63,0 m`**, `SZEROKOSC = 6,0 m`, nośność `40,0 t`), `OT_SKTR_L` linia 38 zelektryfikowana normalnotorowa.
  - **Liczba przęseł i geometria kratownicy**: **1 przęsło** swobodnie podparte na masywnych przyczółkach brzegowych; kratownica o równoległych pasach górnym i dolnym (jazda dołem), **`10` pól głównych** (z dylatacją/podziałem na **`20` półpól** ze słupkami pośrednimi i podwójnymi krzyżulcami kraty wielokrotnej — policzone wprost na `biebrza_02_most_kolejowy_bok.jpg` i `ortho_biebrza_zoom.jpg`), szacunkowa wysokość kraty **`~8,0–9,0 m`** (`WORKING_VALUE`).

### Charakterystyczne cechy do odwzorowania (ze zdjęć `biebrza_01..06` i `ortho_biebrza_zoom`)
1. **Most drogowy DK65 (`biebrza_01`, `ortho_biebrza_zoom`)**:
   - **Zielona deska gzymsowa** (pas krawędziowy pomostu) + **niebieska stalowa balustrada** zewnętrzna na kapach chodnikowych.
   - **Dwa betonowe filary ścianowe z oczepem wspornikowym** (kształt „T”/młotkowy) stojące na **szerszych betonowo-grodzicowych ławach fundamentowych** wystających ponad lustro wody.
   - **Charakterystyczne łukowe stożki przyczółków** wyłożone betonowymi płytami z białymi schodkami inspekcyjnymi po obu brzegach Biebrzy (`ortho_biebrza_zoom.jpg`, `biebrza_01`).
2. **Dwa równoległe mosty kolejowe (`biebrza_02`, `biebrza_03`, `biebrza_04`)**:
   - **Wyraźny kontrast barw**: północny most czynny pomalowany na **jasny srebrnoszary/białawy** kolor, południowy starszy most **rdzawobrązowy** — oba widoczne razem w sylwetce na tle nieba z kabiny ciężarówki jadącej DK65 (`79 m` na południe!).
   - Wielokrotna krata z węzłami nitowanymi, portale krańcowe i górne tężniki wiatrowe w kształcie X (`ortho_biebrza_zoom.jpg`), nasyp kolejowy ze słupami trakcyjnymi 3 kV po obu stronach mostu (`biebrza_04`, `biebrza_06`).
3. **Krajobraz doliny (`biebrza_05`, `biebrza_06`)**: szerokie szuwary trzcinowe i łozowiska, rozlewiska wodne po obu stronach nasypów, las na horyzoncie oraz linia WN w tle.

### Propozycja wdrożenia i budżetu trójkątów
- **Ścieżka techniczna**:
  - Most drogowy DK65: rozszerzenie `bridge_style` (zielona `fascia`, niebieska balustrada) + `hero_bridge` dla 2 filarów z oczepami i grodzicami oraz betonowych stożków przyczółków.
  - Dwa mosty kolejowe: generyczny moduł kratowy w `streetscape/truss_bridge.py` lub dedykowany lekki generator `rail_truss` wpięty pod etap `rail` / `authored_overrides` w `dk65-grajewo-09` (ponieważ stoją `79 m` od drogi, nie wymagają pełnego przewiązywania prętów płaskownikami — wystarczą pręty pudełkowe 8-trisowe i warianty LOD1 z uproszczoną kratą).
- **Propozycja budżetu**:
  - **Most drogowy DK65**: **LOD0 `≤ 6 500`** tris (cel `4 500–5 800`), **LOD1 `≤ 2 200`** (cel `1 400–1 900`), **LOD2 `≤ 600`**.
  - **Mosty kolejowe (oba razem)**: **LOD0 `≤ 13 000`** tris (`≤ 7 500` północny czynny + `≤ 5 500` południowy starszy; cel `9 000–11 500`), **LOD1 `≤ 3 200`**, **LOD2 `≤ 800`**.
  - **Łącznie cała przeprawa w Osowcu**: **LOD0 `≤ 19 500`** tris, **LOD1 `≤ 5 400`** tris (`~73 %` kosztu samego mostu w Tykocinie ADR 0320 przy trzech obiektach inżynierskich).

### Referencje Wikimedia Commons (`ref/biebrza_*.jpg`)
1. `biebrza_01_most_drogowy_dk65_bok.jpg` (960×720) — `File:Biebrza.JPG`, autor: **Janusz Jurzyk (User:J23-007)**, **CC BY-SA 3.0**.
2. `biebrza_02_most_kolejowy_bok.jpg` (960×720) — `File:Most kolejowy na rzece Biebrzy - panoramio.jpg`, autor: **geo573**, **CC BY 3.0**.
3. `biebrza_03_oba_mosty_kolejowe.jpg` (960×720) — `File:Osowiec-Twierdza, most kolejowy nad Biebrzą (geo573).jpg`, autor: **geo573**, **CC BY 3.0**.
4. `biebrza_04_przyczolek_nasyp_kolej.jpg` (960×720) — `File:Most kolejowy na Biebrzy - panoramio.jpg`, autor: **geo573**, **CC BY 3.0**.
5. `biebrza_05_rzeka_z_mostu.jpg` (960×720) — `File:Rzeka Biebrza - panoramio.jpg`, autor: **geo573**, **CC BY 3.0**.
6. `biebrza_06_nasyp_bagna_trakcja.jpg` (960×720) — `File:Tędy przez bagna pędzi pociąg do Grajewa - panoramio.jpg`, autor: **geo573**, **CC BY 3.0**.

---

## 3. Kościół Trójcy Przenajświętszej i Plac Niepodległości w Grajewie (`dk65-grajewo-23`)

### Wymiary z OSM, BDOT10k i GUGiK LoD1/LoD2
- **Położenie i ID**: kafel `dk65-grajewo-23` (km `34,51`, `34 m` na wschód od osi DK65 / ul. Ełckiej–Wojska Polskiego), kotwica `(728338, 648090)`.
  - **Kościół**: OSM `w245258079` (`building=church`, `amenity=place_of_worship`, `start_date=1879..1882`), BDOT10k `2004:OT_BUBD_A` `77bbad02-5b0f-11ef-bd37-b8ca3aa2e5c2`, GUGiK LoD1/LoD2 `1DD1103B-0A13-0E8E-E053-CA2BA8C0D9D2`.
  - **Wolnostojąca dzwonnica**: BDOT10k `2004:OT_BUBD_A` `77ccc400-5b0f-11ef-b0e4-b8ca3aa2e5c2` (dystans `9,5 m` od granicy placu, przy NW narożu ogrodzenia), GUGiK LoD1/LoD2 `1DD1103B-0A14-0E8E-E053-CA2BA8C0D9D2`.
  - **Plac Niepodległości i Pomnik Niepodległości**: OSM `w259815362` (`leisure=park`), pomnik `n2524858632` (`historic=monument`, `~20 m` na zachód od osi DK65, `(728259,68; 648076,78)`), ulica `w174011379`.
- **Obrys i wymiary w planie**:
  - **Kościół**: BDOT10k **`651,82 m²`**, MRR **`42,27 × 20,07 m`**; OSM `650,54 m²`, MRR `41,90 × 18,45 m`.
  - **Dzwonnica**: BDOT10k **`41,70 m²`**, MRR **`6,63 × 6,30 m`** (rzut niemal kwadratowy).
  - **Plac Niepodległości (`w259815362`)**: **`2 272,97 m²`**, MRR **`66,05 × 49,39 m`** (trójkątny skwer między jezdnią DK65 a pierzeją kamienic od zachodu). Dodatkowo w pasie po wschodniej stronie DK65 (przed ogrodzeniem kościoła) owalna wysepka/zadrzewiony klomb z chodnikiem z kostki czerwonej/szarej oraz parking przed dzwonnicą (`w245258078`, `885,84 m²`).
- **Wysokości (GUGiK LoD1/LoD2 + pomiar fotogrametryczny ze zdjęć)**:
  - **NMT 1 m**: poziom terenu przy kościele **`123,59 m`**, przy dzwonnicy **`122,72 m`**, na ul. Ełckiej i Placu Niepodległości **`122,94–122,95 m`** n.p.m. (spadek ~`0,7–0,9 m` w stronę placu).
  - **Dzwonnica (`LoD2`)**: `zmin = 122,52 m`, `zmax = 135,10 m` → wysokość całkowita **`12,58 m`** (`10,78–10,84 m` do okapu dachu namiotowego, `12,58 m` kalenica; `LoD1`: `11,30 m`), plus kuty krzyż żelazny ok. `~1,8 m` (`WORKING_VALUE`).
  - **Kościół — korpus (`LoD2`)**: `zmin = 123,19 m`, nawy boczne okap/kalenica **`7,04–9,89 m`**, kalenica nawy głównej i prezbiterium **`16,61 m`** (`zabs = 139,80 m`); fronton pod wieżą **`18,18–18,50 m`** (`LoD1`: `14,49 m`).
  - **Kościół — wieża główna z hełmem iglicowym**: GUGiK LoD2 2017 uciął wieżę na poziomie frontu (`18,50 m`) i **nie zawiera górnej kondygnacji zegarowej ani hełmu iglicowego**. Kalibracja fotogrametryczna na czołowym zdjęciu `grajewo_01_fasada_dzwonnica_plac.jpg` względem zmierzonej w LoD2 kalenicy nawy (`16,61 m` = `233 px` → `0,0713 m/px` w płaszczyźnie fasady; przy zachowaniu proporcji dzwonnicy `10,78 m` / `12,58 m`) daje:
    - gzyms zegarowy / podstawa hełmu wieży: **`~23,7 m`** (`WORKING_VALUE`),
    - szczyciki tarcz zegarowych: **`~26,2 m`** (`WORKING_VALUE`),
    - czubek iglicy hełmu (bez krzyża): **`~34,7 m`** (`WORKING_VALUE`),
    - wierzchołek krzyża na wieży: **`~37,4 m`** (`WORKING_VALUE`).
  - **Sąsiednia zabudowa przy placu (`LoD1`/`LoD2`)**: pierzeja kamienic po zachodniej i południowej stronie placu ma w `LoD1` **`10,3–14,3 m`** (`LoD2`: **`12,9–16,5 m`** do kalenic dwuspadowych dachów, `2–3` kondygnacje), co potwierdza, że **`~35–37 m` wieża kościoła zdecydowanie dominuje nad placem i osią ul. Piłsudskiego / Wojska Polskiego (`grajewo_06`)**.

### Charakterystyczne cechy do odwzorowania (ze zdjęć `grajewo_01..06` i `ortho_grajewo_zoom`)
1. **Kościół Trójcy Przenajświętszej (`grajewo_01`, `02`, `04`)**:
   - **Kolorystyka**: ciepły **ochrowo-żółty tynk** z białymi/kremowymi gzymsami, opaskami i fryzami arkadkowymi; **grafitowo-ciemnoszary dach z blachy na rąbek** (wbrew pozorom z samego ortofoto — to NIE jest czerwona cegła).
   - **Fasada zachodnia (frontowa)**: trójosiowa, z wysuniętą centralną wieżą przechodzącą u góry w wyższą kondygnację z podwójnymi żaluzjowymi oknami dzwonnymi, czterema trójkątnymi szczytami z **okrągłymi tarczami zegara**, wysokim **ośmiobocznym hełmem iglicowym** i krzyżem. Po bokach fasady niższe ryzality wejść bocznych z krzyżami oraz mała boczna wieżyczka schodowa z lewej strony.
   - **Boki naw (`grajewo_04`)**: charakterystyczne **odsłonięte łuki przyporowe (szkarpy)** spinające ściany nawy bocznej ze ścianą nawy głównej nad dachami pulpitowymi, **okrągłe okna (okulusy)** w nawach bocznych oraz wysmukła **sygnaturka** nad prezbiterium.
2. **Dzwonnica (`grajewo_03`)**:
   - Wolnostojąca, dwukondygnacyjna na rzucie kwadratu `6,6 × 6,3 m` (`12,58 m` do szczytu), żółty tynk z białym gzymsem i okrągłymi blendami, po dwa otwarte półkoliście zamknięte okna dzwonne na każdym boku, niski grafitowy dach namiotowy z krzyżem.
3. **Ogrodzenie kościelne (`grajewo_01`, `04`)**:
   - Murowany cokół z kamienia polnego / tynku, rytm murowanych słupków w żółtym tynku z dwuspadowymi daszkami i kute czarne przęsła stalowe wzdłuż wlotu DK65 (`ul. Kopernika` i wschodniej strony `Placu Niepodległości`).
4. **Plac Niepodległości i Pomnik (`grajewo_05`, `06`)**:
   - **Pomnik Niepodległości (`n2524858632`)**: 4-stopniowy podest z płyt granitowych, dwustopniowy szary granitowy obelisk z metalowym orłem na szczycie i tablicami (`1939 / PW / 1945 / 1990` — w grze geometria bez chronionych detali/napisów jeśli wymagane, lub uproszczone tablice jak w Tykocinie ADR 0320).
   - **Otoczenie komunikacyjne (`grajewo_06`)**: ciąg czarnych słupków połączonych łańcuchami wzdłuż krawędzi chodników przy DK65, chodniki z szarej i czerwonawej kostki betonowej, dwuramienne latarnie z mlecznymi kulami na skwerze, szpaler drzew przy ogrodzeniu i pierzeje kamienic wokół trójkątnego placu.

### Propozycja wdrożenia i budżetu trójkątów
- **Ścieżka techniczna**: `hero_building` (`terrain_independent: true`, wzorzec `codex-hero-raduly-s25` + ADR 0070) dla pary obiektów kościół + dzwonnica (albo osobny `landmark_grajewo_church` zastępujący `77bbad02...` i `77ccc400...` oraz emitujący ogrodzenie posesji wzdłuż siatki `zground`), sprzężony z `paved_area` dla Placu Niepodległości i prostym wpisem pomnika w `streetscape/` (wzorzec `monument_kit` z ADR 0320, bez potrzeby rzeźbienia wielopoligonowej figury człowieka za `26 k` tris).
- **Propozycja budżetu**:
  - **Kościół**: **LOD0 `≤ 4 500`** tris (cel `3 200–4 200`: korpus + nawy + apsyda `~1 000`, łuki przyporowe `~800`, wieża główna + iglica + tarcze zegara `~1 100`, sygnaturka + wieżyczka schodowa + ościeża `~700`), **LOD1 `≤ 1 200`**, **LOD2 `≤ 350`** (zachowuje iglicę wieży w dalekiej panoramie ul. Piłsudskiego / Ełckiej).
  - **Dzwonnica**: **LOD0 `≤ 900`** tris (cel `550–750`), **LOD1 `≤ 250`**.
  - **Ogrodzenie posesji (`~180 m`)**: **LOD0 `≤ 1 800`** tris (słupki z daszkami + płaskie przęsła z teksturą alpha-test), **LOD1 `≤ 400`**.
  - **Pomnik Niepodległości + mała architektura placu** (stopnie, obelisk, uproszczony orzeł, 2–3 latarnie kulowe, słupki z łańcuchami): **LOD0 `≤ 4 100`** tris (pomnik `≤ 2 500`, słupki/latarnie `≤ 1 600`), **LOD1 `≤ 750`**, plus nawierzchnia placu `≤ 600` tris.
  - **Razem cały zespół Grajewo**: **LOD0 `≤ 11 500`** tris, **LOD1 `≤ 2 600`** tris.
- **Braki (`UNVERIFIED`)**: dokładna wysokość wieży (zmierzona fotogrametrycznie jako `~34,7 m` iglica / `~37,4 m` krzyż `WORKING_VALUE` — do ewentualnego potwierdzenia z NMPT WCS lub pomiaru kątowego), elewacja wschodnia apsydy i zaplecza od strony parkingu (`ortho_grajewo_zoom` pokazuje rzut dachów, brak zdjęcia naziemnego od wschodu).

### Referencje Wikimedia Commons (`ref/grajewo_*.jpg`)
1. `grajewo_01_fasada_dzwonnica_plac.jpg` (960×639) — `File:Church of the Holy Trinity, Copernicus str., Grajewo City, Grajewo County, Podlaskie Voivodeship, Poland 02.JPG`, autor: **Horakvlado**, **CC BY-SA 3.0 pl**.
2. `grajewo_02_fasada_wieza_zblizenie.jpg` (639×960) — `File:Church of the Holy Trinity, Copernicus str., Grajewo City, Grajewo County, Podlaskie Voivodeship, Poland.JPG`, autor: **Horakvlado**, **CC BY-SA 3.0 pl**.
3. `grajewo_03_dzwonnica_zblizenie.jpg` (637×960) — `File:Brick belfry next to the church of the Holy Trinity, Copernicus str., Grajewo City, Grajewo County, Podlaskie Voivodeship, Poland.JPG`, autor: **Horakvlado**, **CC BY-SA 3.0 pl**.
4. `grajewo_04_bok_luki_przyporowe.jpg` (720×960) — `File:Grajewo-trojcyswietej2.jpg`, autor: **Dubelc**, **Public domain**.
5. `grajewo_05_pomnik_niepodleglosci.jpg` (639×960) — `File:Independence Monument, Independence square, Grajewo city, Grajewo County, Podlaskie Voivodeship, Poland 01.JPG`, autor: **Horakvlado**, **CC BY-SA 4.0**.
6. `grajewo_06_dojazd_dk65_centrum.jpg` (960×491) — `File:Grajewo centrum.jpg`, autor: **Dubelc**, **Public domain**.

---

## Dowody i weryfikacja
- **Pliki w katalogu dowodów (`artifacts/agy-hero-research-s25/`)**:
  - `WYNIKI.md` — niniejszy raport.
  - `ref/` — `17` zweryfikowanych miniatur Wikimedia Commons (`≤ 960 px`), `6` wycinków ortofotomapy GUGiK (`ortho_*.jpg`), `REFERENCJE.md` (tabela licencji, autorów i SHA-256) oraz `manifest.jsonl`.
  - Surowe wycinki pomocnicze JSON z OSM (`osm_*.json`), BDOT10k (`bdot_*.json`), LoD1/LoD2 (`lod_*.json`) i skrypty odtworzenia (`inspect_osm.py`, `inspect_gugik.py`, `extract_details.py`, `measure_heroes.py`, `curate_refs.py`, `update_ref_authors.py`).
- **Zmiany w kodzie generatora, scenach, `ProjectSettings/`, `Packages/`, `.asmdef`**: **0 → 0**.
- **Testy budżetowe**: `63 passed` (`test_budget_0221.py`, `test_world_v31.py`, `test_hero_bridge.py`: `36 passed in 3.54s`; `test_typology_0238.py`: `27 passed in 91.44s` przez `wgpy.cmd`; log w `testy.txt`).
- **Czego nie zrobiono**: nie uruchamiano Unity ani `build_world` (zadanie czysto badawcze / referencyjne); widoczność z kabiny w scenach `dw678-09`, `dk65-grajewo-09` i `dk65-grajewo-23` pozostaje `UNVERIFIED` (kafle mają `definition_only: true`), a szczegóły spod mostu DW678 na Narwi oraz tylnej elewacji kościoła w Grajewie wymagają ewentualnych zdjęć terenowych / Mapillary przy etapie modelowania.

**Następny krok dla lidera.** Po scaleniu lub akceptacji referencji przejść do prototypowania obiektów wg priorytetów `codex-landmarks-etap23-s25` (po uruchomieniu fal 20+ i dostarczeniu brakujących arkuszy NMT/PRG dla Grajewa):
`Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\agy-hero-research-s25\ref\REFERENCJE.md`
