# Podlasie, grupa 5 • 14.12.2026

W research/podlasie/miasteczka przybyło 5 katalogów i 44 zdjęcia (wcześniej 0). Każdy zawiera attribution.csv i osm.csv. Obejrzano proof.jpg, porównano SHA-256, 44 różne pliki. 30 ortofotomap GUGiK i 14 miniatur Commons. Licencje w końcowej sekcji docs/LICENSES.md. Testy budget_0221, typology_0238, world_v31 i hero_bridge razem 77 PASS (tests.txt). Bez zmian gry, Unity, visual-qa i pomiarów FPS.

| Miejscowość | SIMC | BDOT budynki | JPG | Firma-nadawca do gry i ładunek (WORKING_VALUE) | Podstawa OSM |
|---|---|---:|---:|---|---|
| Suchowola | 0041312 | 1893 | 9 | zachodnia baza rolna, płody rolne | w319028868 |
| Dąbrowa Białostocka | 0922923 | 2899 | 8 | skład budowlany, palety | w229563844 |
| Janów | 0030350 | 617 | 8 | magazyn rolniczy, worki | w1422443003 |
| Korycin | 0032253 | 475 | 10 | hurtownia spożywcza, chłodnia | w250634885 |
| Sztabin | 0769960 | 729 | 9 | tartak, tarcica | n13459596528 i w269808718 |

Łącznie 6613 centroidów OT_BUBD_A wewnątrz OT_ADMS_A według IDENTYFIKATORSIMC, EPSG:2180, paczki GUGiK 2011 oraz 2001 (Sztabin). SIMC z teryt:simc węzłów OSM potwierdzone w BDOT. Liczono wszystkie funkcje budynków. Jedynie w Sztabinie tag sawmill określa branżę. Pozostałe wskazania landuse=industrial potwierdzają teren. Operatorzy, faktyczne wysyłki, dostęp zestawu i aktualność zdjęć UNVERIFIED. Bez nazw handlowych.

## Przejazd i ograniczenia

© OpenStreetMap contributors, ODbL 1.0, podlaskie-261108.osm.pbf. osm.csv zawiera drogi z numerami i obiekty z ograniczeniami do 1 km od poligonu. inside=1 oznacza przecięcie z obszarem, lon/lat to przykładowy węzeł całej linii. Prefiks w oznacza https://www.openstreetmap.org/way/ z podanym numerem. Nie wykryto hgv ani maxheight w wyciągu. Brak tagu nie potwierdza przejezdności. Limity maxweight dotyczą wyłącznie wymienionych dróg lokalnych.

- Suchowola. DK8 po wschodniej stronie, DW670 na północ od centrum w stronę Dąbrowy. Nie prowadzić tranzytu po starych słupkach kilometrowych. w400565777 6 t, w424998622 10 t.
- Dąbrowa Białostocka. DW670 od Suchowoli na wschód, DW673 od strony Sokółki obchodzi centrum od zachodu. Wspólny odcinek na Wojska Polskiego między rondami, dalej rozdzielić kierunki. Małyszówka Kolonia w736903112 10 t.
- Janów. DW671 z zachodu Korycińską przez Rynkową na Sokólską. Brak odczytanych limitów.
- Korycin. DK8 Białostocką i Traktem Królewskim, wspólny fragment z DW671. Na osi DW671 od Knyszyna uwzględnić Knyszyńską, Rynek i Browarną, dalej Janów. Poza granicą w400512515 15 t, w400512518 i w400515209 po 10 t.
- Sztabin. DK8 od południowego wschodu przez dolinę Biebrzy omija centrum po wschodniej stronie i wraca na północny zachód. w1308867871 14 t. w16.jpg pokazuje dawny przejazd.

[Pozwolenia na użytkowanie obu obwodnic DK8](https://www.gov.pl/web/gunb/nowe-obwodnice-na-podlasiu-z-pozwoleniem-na-uzytkowanie). Geometrię brać z OSM, bo ortofoto może pokazywać etap robót.

Kadry o0 centrum, o1 kościół, o2 korytarz drogi, o3 teren przemysłowy, o4 okolice punktu paliw (Janów ma zabudowę), o5 zabudowa lub cerkiew w Dąbrowie. Punkty paliw OSM w1416328036, n1332102172, w250634856 i n2081020096 odpowiednio dla Suchowoli, Dąbrowy, Korycina i Sztabina. W Janowie w promieniu około 2 km nie znaleziono amenity=fuel. Nie importować oznaczeń ze zdjęć.

Odtwarzanie przez wgpy.cmd z katalogu worktree w kolejności osm.py, counts.py, wm.py, photos.py 0 1 2 3 4, proof.py. API Commons może zmieniać kolejność, dlatego do ponownego pobrania konkretnych zdjęć użyć kolumny download i SHA-256. Lider powinien sprawdzić wjazdy do baz oraz ograniczenia przed wpięciem tras. Tabela generatora poniżej jest propozycją WORKING_VALUE.

| slug | strefa | typ | regula | kadry |
|---|---|---|---|---|
| suchowola | centrum | usługi | niska pierzeja z przerwami na wjazdy i przejściem przy skrzyżowaniu | w10 w11 |
| suchowola | zachód | hale | oddzielić szeroki dach od działek mieszkalnych pasem pól | o3 o5 |
| dabrowa-bialostocka | centrum | domy | zwarta siatka ulic z ogrodami za domami i cofniętym kościołem | o0 o1 |
| dabrowa-bialostocka | wjazd | rozproszona | utrzymać widok ponad spadkiem drogi i otwarty skraj pól | w15 w16 |
| janow | rynek | dominanta | front dwóch wież na osi placu i osobny drewniany dom z facjatą | w0 w1 |
| janow | zachód | ulicówka | rozluźniać zabudowę wzdłuż drogi i pozostawić długie pasy pól | o0 o2 |
| korycin | rynek | plac | zachować otwarty środek i niskie domy za chodnikiem | w15 w16 |
| korycin | DK8 | obsługa podróżnych | oddzielić parking zestawów od łuku jezdni i zielonego pobocza | w14 w17 o4 |
| sztabin | stary trakt | domy | zmieniać ustawienie szczytów i kalenic przy krótkich przedogródkach | w6 w16 w17 |
| sztabin | obrzeże | tartak | utwardzony plac między długimi dachami i ścianą lasu | o3 |
