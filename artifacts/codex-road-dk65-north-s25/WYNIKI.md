# DK65 na północ od Moniek i pętla do Tykocina

## Decyzja dla właściciela

**Najpierw DK65 do Biebrzy.** Od obecnego końca w Mońkach do centrum Grajewa jest **34,66 km i 23 nowe kafle**. Pierwsze **12,73 km na 9 kaflach** prowadzi przez Downary-Plac i Osowiec-Twierdzę, przez tory, most na Biebrzy i most nad Kanałem Rudzkim. Ten odcinek ma wyraźny cel jazdy i daje się ocenić przed inwestycją w cały dojazd do Grajewa.

**Jeśli priorytetem jest pętla, wybrałbym wariant B przez Trzcianne i Morusy.** To **55,11 km zamkniętej pętli** bez wjazdu na most w Tykocinie. Do centrum Tykocina można z niej zjechać **5,16 km w jedną stronę** przez most z ograniczeniami dla ciężarówek. Krótsza pętla A ma odcinek kruszywa i bruku. Wariant C rzeczywiście przejeżdża przez miasto i zamyka trasę z drugiej strony Narwi. Ma **84,80 km**, wymaga **34 nowych kafli** i biegnie fragmentem Carskiej Drogi z tagiem **8 t na oś**.

| Wariant | Długość | Nowe kafle | Atrakcyjność jazdy ciężarówką |
|---|---:|---:|---|
| DK65 od szwu w Mońkach do Grajewa | 34,66 km | 23 | **5/5**. Krajówka daje płynną jazdę, a tory, dolina Biebrzy i wjazd do Grajewa zmieniają tempo. |
| A · przez Dziękonie i Boguszewo do Krypna | 21,57 km łącznika, 40,93 km pętli | 10 | **2/5**. Krótka w rozbudowie, z kruszywem, brukiem i słabo opisanym przekrojem. Przydatna jako trasa lokalna dla lżejszego zestawu po sprawdzeniu drogi. |
| B · przez Trzcianne do Morus | 29,93 km łącznika, 55,11 km pętli | 15 | **4/5**. Asfalt z krótkim odcinkiem kostki, wsie i most nad Nareślą. Przed dopuszczeniem naczepy trzeba zmierzyć szerokości i łuki. |
| C · przez Carską Drogę, Strękową Górę i Zawady | 54,91 km łącznika, 84,80 km pętli | 34 | **2/5 dla ciężkiego zestawu**. Krajobraz i druga przeprawa przez Narew są atutem, ale 8 t na oś i skrajnia mostu w Tykocinie ograniczają obsługiwane pojazdy. |

Oceny 1–5 są ocenami projektowymi. Dojazd do centrum Tykocina i powrót tą samą DW671 dodaje ok. **22,0 km** do A i **10,3 km** do B. C dołącza do DW671 w Tykocinie po południowej stronie Narwi. Dalsze **0,45 km** do przyjętego punktu końcowego DW671 jest opcjonalne. Trasy pętli policzono kierunkowo jako Mońki → łącznik → DW671 → Knyszyn → DK65 → Mońki, z odpowiednim łukiem ronda. Wariant C w tej kolejności przejeżdża przez most kratownicowy od południa.

## Przebieg i parametry dróg

Długości zmierzono na osiach dróg z przypiętego pliku `Data/raw/osm/podlaskie-261108.osm.pbf`, w metrach EPSG:2180. SHA-256 `0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d` zgadza się z manifestem. Korytarze mają ciągłość w grafie węzłów OSM, z uwzględnieniem kierunku ruchu i jawnego zakazu `hgv=no/private`. Lista miejsc poniżej obejmuje również miejscowości przy trasie. Stan oznakowania, szerokość i dostępność dla konkretnego zestawu pozostają **UNVERIFIED** tam, gdzie potrzebny jest pomiar. W CSV są pełne tagi, identyfikatory OSM i stacje odcinków. [Odcinki i tagi](odcinki.csv) · [Mapka na podstawie OSM](korytarze.png)

- **DK65 północ, 34,665 km.** Od zachodniego szwu `monki` przy ul. Ełckiej przez Łodzie (km 3,29), Downary-Plac (5,54), Osowiec-Twierdzę (9,84), dolinę Biebrzy, Ciemnoszyje (19,66), Podlasek (22,76), Rudę (27,26) i Koszarówkę (31,14). W Grajewie ulicami Białostocką i Wojska Polskiego do skrzyżowania z DW665 (34,43), koniec na Ełckiej (34,66). Całość `primary`, `ref=65`, `asphalt`. W OSM na całym mierzonym odcinku jest `maxaxleload=10`; stan na drodze do sprawdzenia przed ustawieniem reguł GPS.
- **Istniejąca DK65 Mońki–Knyszyn, 14,50 km.** Ełcka → Białostocka → okolice Dziękoni i Czechowizny → Obozowa → rondo DK65/DW671. Asfalt, `primary`, ref 65, z krótkimi sekcjami przy rondzie i w mieście.
- **Istniejąca DW671 Knyszyn–Tykocin, 15,87 km.** Rondo → Tykocka → Knyszyn-Zamek → Krypno Kościelne i Krypno Wielkie → Zygmunty → okolice Morus i Tatar → most na Narwi → centrum Tykocina. `secondary` przez 15,86 km i 16 m po rondzie oznaczonym `primary/ref=65`.
- **A, drogi lokalne bez numeru w tagu `ref`.** Wylot z Ełckiej przez Mońki, Moniuszeczki (2,89), Kuczyn (4,40), Dziękonie (6,34), Boguszewo (10,16), Peńskie (14,34), okolice Długołęki i Warszawy (17,8–18,0) do DW671 w Krypnie Wielkim (21,57). `tertiary` 12,38 km, `unclassified` 6,62 km, `residential` 2,58 km.
- **B, drogi lokalne bez numeru w tagu `ref`.** Wspólny wylot z Ełckiej → Kołodzież (3,83) → Okrągłe (8,00) → Zucielec (10,26) → Trzcianne (10,88) → Stare Bajki (18,73) → Bajki-Zalesie (19,88) → Rekle (24,89) → Kulesze-Chobotki (27,52) → DW671 przy Morusach (29,93). `tertiary` 16,61 km, `unclassified` 11,85 km, `residential` 1,47 km.
- **C, południowy wjazd do Tykocina.** Do Trzciannego jak zachodnim łącznikiem → Zubole (12,22) → Carska Droga obok Gugen (17,61) i Laskowca (32,39) → Strękowa Góra (34,56) → **DK64 przez 9,72 km** → Zawady (45,56) → Gościniec Łopuchowski → od zachodu przez Holendry i Browarną do DW671 w Tykocinie (54,91). `tertiary` 42,71 km, `primary` 9,72 km, `residential` 2,48 km.

| Odcinek | Nawierzchnia według długości | Liczba pasów z `lanes` | Limity z `maxspeed` |
|---|---|---|---|
| DK65 północ | asfalt 34,66 km | 2 — 18,81 km, 3 — 0,95 km, 1 — 0,61 km, brak — 14,29 km | 90 — 30,88 km, 50 — 3,62 km, brak — 0,16 km |
| DK65 Mońki–Knyszyn | asfalt 14,50 km | 2 — 14,30 km, 3 — 0,14 km, 1 — 0,02 km, brak — 0,04 km | 90 — 11,07 km, 70 — 1,13 km, brak — 2,31 km |
| DW671 do Tykocina | asfalt 14,58 km, kostka `sett` 1,29 km | 2 — 14,60 km, 3 — 0,05 km, 1 — 0,03 km, brak — 1,19 km | 40 — 0,50 km, 60 — 0,24 km, brak — 15,13 km |
| A | asfalt 20,01 km, kruszywo `compacted` 0,84 km, bruk `cobblestone` 0,51 km, kostka 0,21 km | 2 — 2,54 km, brak — 19,03 km | 30 — 0,21 km, brak — 21,37 km |
| B | asfalt 29,73 km, kostka 0,21 km | 2 — 2,18 km, brak — 27,75 km | 30 — 0,21 km, brak — 29,73 km |
| C | asfalt 53,65 km, pozostałe 1,26 km to kilka odmian bruku i kostki | 2 — 2,82 km, brak — 52,09 km | 50 — 13,89 km, 90 — 2,98 km, 30 — 0,42 km, brak — 37,63 km |

Wpis `lanes=1` może dotyczyć jednokierunkowego ramienia. Brak tagu oznacza brak wartości w lokalnym OSM. Klasy `highway` w tabeli opisują hierarchię OSM. Dokładne klasy techniczne dróg lokalnych i szerokości sprawdzić w BDOT10k `OT_SKDR_L` oraz na ortofoto przed przygotowaniem przekroju.

## Obiekty i miejsca do sprawdzenia w świecie

| Gdzie | Co wskazuje OSM |
|---|---|
| DK65 km 3,17 i 4,51 | Przęsła przy Łodziach i Owieczkach, `w272699573` 18,0 m oraz `w407798961` 35,6 m, oba `bridge=yes, layer=1`. |
| DK65 km 8,62 | Wlot DW670 i Carskiej Drogi, `n1134812140`, drogi `w623425352` (`ref=670`) i `w623425351` (`name=Carska Droga`). |
| DK65 km 9,05 oraz 10,56 | `railway=level_crossing` w `n3466269513` przy torze `w339429573` i w `n1124808606` na linii 38, `crossing:barrier=full, crossing:light=yes`. Trzeci tag `level_crossing` w `n1134826743` (km 10,53, `barrier=full`) pozostaje **UNVERIFIED**. Oś aktywnego toru z wyciągu przecina drogę w km 10,56. |
| DK65 km 11,35 i 12,25 | Most **Biebrza**, `w58806560` 82,5 m, i most nad **Kanałem Rudzkim**, `w440562862` 25,1 m. Oba `bridge=yes, layer=1`. Nasyp na północ od mostu ma m.in. `layer=1` na `w98071030`. |
| DK65 km 13,30; km 27,41; km 34,39–34,44 | Wlot DW668 (`n504662421`); przeprawa przy Rudzie, `w631865670` 23,9 m, Binduga w OSM ma `tunnel=culvert`; w Grajewie sygnalizacja `n13061825221` i rozdzielone wloty DW665 przy Ełckiej (`n13061825218`, `n13061825215`). Na mierzonym DK65 północ nie wystąpił tag ronda. |
| Istniejąca DK65 / DW671 | Przejazd w Mońkach `n1778182520`, światła i rogatki; most na Nareśli `w286989045` 15,4 m; rondo w Knyszynie `w1426801304` (`junction=roundabout`); przejazd kolejowy na DW671 `n1778182481`, km 2,72 od ronda. |
| DW671, Tykocin | Most na Narwi `w96942026` 194,8 m, `bridge=yes, layer=1, maxheight=3.7, maxweight:hgv=12 ton`. ADR 0307 potwierdza **3,7 m** na użytych w nim zdjęciach. **12 t** to `WORKING_VALUE` z OSM, aktualny znak **UNVERIFIED**. Drugi most w ul. Złotej `w274454650`, 8,6 m. Rynek, kościół i kratownica są opisane w ADR 0320. |
| Łączniki A i B | Mosty na Nareśli `w440554539` 20,1 m (A, km 11,91) i `w268902664` 20,9 m (B, km 18,96), oba `bridge=yes, layer=1`. Przepusty Rumiejki `w514601190` i `w514603876`. |
| Łącznik C | Carska Droga `w737959166`, km 17,37–19,82, `maxaxleload=8`; pięć krótkich mostów na Carskiej Drodze, cztery z tagiem `surface=sett`; most na Narwi koło Strękowej Góry `w59398061` 188,8 m; `bridge=viaduct` na DK64 `w479366486` 15,5 m oraz `w809625391` 15,3 m z `bridge=yes`; most nad Śliną `w155077661` 28,5 m. Browarna w Tykocinie ma most `w274454638` 9,4 m. |

Z lokalnego PBF da się rozpoznać główne punkty orientacyjne, m.in. otoczenie Osowca-Twierdzy i historyczne centrum Grajewa. Szczegóły Twierdzy Osowiec, znaków, obiektów w dolinie i form zabudowy traktować jako zadanie referencyjne po wyborze wariantu. Eksport JSON wyróżnia przecięcia geometrii, węzły przy skrzyżowaniach, obiekty i tagi. [Pomiary geometrii i obiektów](pomiary.json)

## Styk z kaflami

Siatka z ADR 0203 i 0231 ma bok **2048 m**. Indeks `(i,j)` daje zachodnią i południową krawędź `E=776971+2048*i, N=595199+2048*j`. Zmierzono wszystkie przecięcia osi z rzeczywistymi prostokątami 54 definicji `region.yaml`.

| Wariant | Styk na zewnętrznej granicy istniejących kafli w EPSG:2180 |
|---|---|
| DK65 północ | `monki` **W** → `(-14,13)` przy **750347,00 / 623683,95**, `w98072434`. Do tego punktu od przyjętego węzła DK65 w Mońkach w osi jest 1,92 km. Dalej nie ma istniejących kafli na osi aż do Grajewa. |
| A | Wspólny wylot z `monki` **S**, **751516,20 / 621823,00**, `w98072250`. Trasa wchodzi w `dk65-monki-06` od **W** (**752395,00 / 618348,50**, `w232388938`), wychodzi **S** (**753539,55 / 617727,00**, `w98072550`), potem wchodzi w `dw671-tykocin-03` od **W** (**756491,00 / 608420,55**, `w268902663`). Włączenie na DW671 `n1849116229`. |
| B | Wspólny szew `monki` **S**. Wjazd do `dw671-tykocin-07` od **W**, **752395,00 / 605088,67**, `w1368751369`. Włączenie na DW671 `n9572806821`. |
| C | Wspólny szew `monki` **S**. Wjazd do `tykocin` od **W**, **750347,00 / 599431,35**, `w1575529201`. Włączenie na DW671 `n2294599892`. |

To szwy osi OSM. Zamknięcie szwu w grze jest **UNVERIFIED** do sprawdzenia wysokości NMT i jezdni, przekroju, linii i poboczy na obu stronach, dopasowania portali streamingu oraz łączników tras. Dotyczy to również dróg bocznych wewnątrz istniejących kafli, które trzeba otworzyć jako trasę, szczególnie w A. Wstępny projekt najkrótszych pól narożnych obejmuje m.in. **27,7 m** na DK65 (`-20,19)) oraz **3,9 m** w B (`-15,8)). Zachować ciągły przebieg przy wspólnych krawędziach. Punkt startowy w takim polu wymaga kontroli reguł `no_standalone_start`. [Przecięcia, indeksy i długości odcinków](pomiary.json)

## Dane lokalne i lista pozyskania

**OSM** daje ciągłe drogi w całym zakresie, obiekty kolejowe i wodne oraz podstawowe tagi. **BDOT10k** `2008` (moniecki) i `2002` (białostocki) są dostępne jako pakiety GPKG z lokalną warstwą granic. Wzdłuż DK65 od szwu **13,45 km** leży w lokalnym BDOT10k 2008. Na dalszych **21,22 km** do Grajewa potrzebny jest pakiet **2004 (grajewski)**. A i B mieszczą oś drogi w 2008, a zasięg kafla B `(-13,4)` obejmuje też 2002. Oś C ma 34,41 km w 2008 i 20,47 km w 2002, z 39 m poza sumą tych lokalnych poligonów. Dla istniejącej DW671 w analogicznym pomiarze jest 0,88 km poza sumą. Te przerwy zmierzono na granicach z `OT_ADJA_A`. Ich przełożenie na kompletność warstw drogowych i budynków jest **UNVERIFIED**.

Lokalne archiwa **LoD2 2017** zawierają rzeczywiste modele w pasie do 150 m od osi. Wynik: **121** przy DK65 północ, **1043** przy A, **881** przy B i **1254** przy C, z czego 475 w 2002. Pokrycie jest nierównomierne i nie zastępuje aktualnych obrysów BDOT10k. Dla dalszej trasy w powiecie grajewskim potrzebne jest archiwum LoD2 2004. LoD1 2024 dla 2002/2008 jest na dysku i może uzupełniać wysokości zgodnie z działaniem generatora. [Zasięgi BDOT10k i modele LoD2 według kafla](bdot-lod2.json)

Liczba **nowych** kafli według pokrycia (pełne / częściowe / zerowe). Wartości opisują zasięgi arkuszy, a dla NMPT zasięg lokalnych plików `dsm_1m.npz`. Maski NODATA i zgodność wysokości na krawędziach wymagają sprawdzenia przed budową.

| Wariant | NMT | NMPT | Ortofoto |
|---|---:|---:|---:|
| DK65 północ | 0 / 2 / 21 | 0 / 0 / 23 | 0 / 2 / 21 |
| A | 1 / 7 / 2 | 0 / 0 / 10 | 1 / 7 / 2 |
| B | 0 / 4 / 11 | 0 / 0 / 15 | 0 / 4 / 11 |
| C | 0 / 5 / 29 | 0 / 0 / 34 | 0 / 5 / 29 |

Dwa pierwsze kafle DK65 mają **61,85% i 63,27% NMT** z sąsiedztwa `monki` i odpowiednio **61,88% i 63,31% ortofoto**. Lokalny `monki` ma NMT 2022 i ortofoto RGB 2025 0,25 m według `region.yaml`. Częściowe pokrycie wynika z granic arkuszy źródłowych, które wychodzą poza istniejące kafle. W A cały kafel `(-11,6)` mieści się w zasięgu lokalnego NMT i ortofoto. [Zasięgi i ścieżki arkuszy](pomiary.json)

Lista danych do pozyskania po wyborze wariantu:

1. **DK65** — pakiet BDOT10k 2004 oraz LoD2 2004, ewentualnie LoD1 2004 dla wysokości nowszych budynków. Przy granicy 2008/2004 użyć obu pakietów dla przecinanych pól. OSM jest na dysku.
2. **NMT 1 m** — dopełnić wszystkie częściowo pokryte kafle wybranego wariantu oraz pobrać arkusze dla kafli zerowych. Dla DK65 i łączników wychodzących z Moniek najpierw sprawdzić rocznik wspólny z NMT 2022 i datum EVRF2007. Zasięg konkretnego rocznika poza lokalnym archiwum pozostaje **UNVERIFIED**.
3. **NMPT** — arkusze lub próbki WCS dla wybranych nowych kafli. Przy DK65 priorytetem są dolina, nasypy i skraj lasu. Przy łącznikach ważne są miejscowości i drzewa blisko drogi. Tabele pokazują zerowy lokalny zasięg NMPT na nowych polach.
4. **Ortofoto RGB** — dopełnić częściowe zasięgi i pozyskać brakujące. Bazowo 0,25 m zgodnie z sąsiadami, a 0,10 m sprawdzić dla przejazdów, mostów, wlotów i gęstego Grajewa. Lista lokalnych wejść z podziałem na pola jest w JSON.
5. **Łączniki** — wykorzystać BDOT10k i LoD2 2008/2002 z dysku. W C sprawdzić kompletność obrysów i geometrii na granicy pakietów przed decyzją o dodatkowych danych. W A i B wykorzystać je w pierwszej kolejności do pomiaru rzeczywistego przekroju.

## Fala, budżet i ryzyka

Wartości czasu to **WORKING_VALUE**. Analog stanowi 16 kafli `dk65-monki-*` i `dw671-tykocin-*` z `artifacts/regen-wave-18-s25/queue-full.csv` (historyczne pozycje fal 13–14). Mediana `build_s` **292,5 s**, mediana `total_s` **372 s**, zakres `total_s` **227–630 s** na kafel. Poniżej czas szeregowy nowych kafli. Pozyskanie danych, projekt nowych obiektów, przebudowa sąsiadów, pełny build Windows i przegląd wizualny są poza tym pomiarem.

| Zakres | Czas według mediany | Zakres z historycznych minimów i maksimów |
|---|---:|---:|
| DK65 pilot, 9 kafli do wyjścia z pola `(-18,17)` | 56 min | 34 min – 1 h 35 min |
| DK65 do Grajewa, 23 kafle | 2 h 23 min | 1 h 27 min – 4 h 02 min |
| A, 10 kafli | 1 h 02 min | 38 min – 1 h 45 min |
| B, 15 kafli | 1 h 33 min | 57 min – 2 h 38 min |
| C, 34 kafle | 3 h 31 min | 2 h 09 min – 5 h 57 min |

Dla jednego cięższego kafla Grajewa warto podstawić analog `monki` z kolejki (1119 s zamiast 372 s). Zmienia to punktowy szacunek dla całej DK65 na **2 h 35 min**. Większa liczba ciężkich kafli, prace nad mostem i kolejką importu mogą go podnieść.

**Budżet renderingu.** `test_budget_0221.py` pilnuje **≤2 000 000 trójkątów High w najcięższym kadrze regionu C**, **≤200 trójkątów na znak P-23** i upraszczania prostych obrzeży z zachowaniem kształtu. `test_world_v31.py` sprawdza również **≤600 000 Low** w kadrze `dk8_dk19_exit`. Dla nowego korytarza przyjąć **2 mln High na kadr jako bramkę porównawczą WORKING_VALUE**, z kontrolą na styku dwóch kafli. Rzeczywista liczba trójkątów, pamięć streamingu, FPS i czas GPU nowych kafli są **UNVERIFIED** do zbudowania kafli i pomiaru kamer. Budżetów nie zmieniano.

Największe ryzyka:

- **DK65 — Biebrza i tory.** Sprawdzić rzędne pomostów, nasypy, ciągłość poziomu wody na granicy kafli i przejazdy w rejonie Osowca. Dwa bliskie tagi przejazdu przy linii 38 mogą opisać różne stany tego samego miejsca. Włączyć etapy kolei i wody tam, gdzie pomiar potwierdzi obiekty. Kamery z kabiny przed zaporą, na dojeździe do mostu i na zjeździe.
- **Grajewo, Mońki i Tykocin.** Gęsta zabudowa, wloty i krótkie sekcje pasów zwiększają koszt geometrii i ryzyko kolizji zestawu. W Grajewie najpierw pomierzyć sygnalizację, pasy i łuki przy DW665. W Tykocinie sprawdzić prześwit kratownicy i regułę kierowania GPS zgodnie z ADR 0307.
- **A/B/C — drogi o słabo opisanym przekroju.** Zmierzyć dwa mijające się pojazdy na odcinkach bez `lanes` i `width`, przejezdność z naczepą na wlotach oraz ograniczenia na mostach. A wymaga kontroli nośności i stanu odcinka `compacted`. B wymaga kontroli łuków przez zabudowę. C dodaje wiadukt DK64, most przy Strękowej Górze i odcinek z tagiem 8 t na oś.
- **Małe pola narożne.** Krótka geometria wymaga dokładnego dopasowania obu sąsiadów. Ten sam identyfikator OSM i współrzędne na szwie nie weryfikują rzędnej, kolizji ani wczytywania sąsiada. Dla próby po przyszłej realizacji użyć QA szwów z ADR 0224 i 0275 oraz High w clear i overcast po obu stronach.

## Dowody i przekazanie

**Bramki GIS.** Uruchomiono cztery wymagane pliki testów przez `wgpy.cmd`. Wynik **61 PASS / 1 FAIL**. Jedyny błąd to `test_hero_bridge.py::test_asset_matches_spec`. Metadane wiaduktu Bieżeństwa zapisują `spec_sha256=5abc8899…`, a test liczy `8f498313…`. Porównanie blobów Git potwierdziło identyczne pliki specyfikacji, metadanych i testu względem bazy `ee4fb1023`. To stan zastany. Naprawa metadanych wiaduktu wymaga oddzielnej integracji przez lidera. [Log testów](testy.txt)

Stan liczby definicji regionów **54 → 54**. Przyjęcie DK65 i wariantu B oznaczałoby **+38** rozłącznych nowych pól na osiach. Zadanie obejmuje pomiary offline i szkic przebiegu. Mapę PNG obejrzano po wyrenderowaniu w matplotlib. Unity, slot heavy, generowanie świata, import, build i odpowiadające im rendery High clear/overcast pozostają poza wykonanym zakresem researchu. Żadnych danych nie pobierano.

- [Mapa korytarzy PNG](korytarze.png)
- [Pomiary OSM, szwy i spis rastrów](pomiary.json)
- [Odcinki z tagami i identyfikatorami OSM](odcinki.csv)
- [Pokrycie BDOT10k i liczba modeli LoD2](bdot-lod2.json)
- [Skrypt pomiaru OSM i rastrów](audyt.py) · [Skrypt pokrycia wektorowego](pokrycie-wektorowe.py)

Ustalenie dla lidera. Wybrać pilot DK65 do Biebrzy jako pierwszą falę i przygotować listę arkuszy dla dziewięciu pól od `(-14,13)` do `(-18,17)` według `pomiary.json`. Jeśli ważniejsze jest domknięcie jazdy w pierścieniu, wybrać łącznik B z ograniczeniem dostępności mostu w Tykocinie zgodnie z ADR 0307.

Mapa i pomiary drogi wykorzystują dane © OpenStreetMap contributors (ODbL 1.0). Raport pokrycia korzysta z danych GUGiK, w tym archiwów LoD2 na CC BY 4.0. Wszystkie liczby odnoszą się do lokalnych wersji źródeł i definicji kafli w gałęzi zadania.
