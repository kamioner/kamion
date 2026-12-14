# Po Podlasiu • plan trzech województw • 14.12.2026

**Najpierw Mazowsze, potem warmińsko-mazurskie, następnie lubelskie.** Najpierw otwieraj ciągłe korytarze z dostawą na obu końcach. Domknięcie terenu odłóż do czasu uruchomienia trzech osi. Wcześniejszy przejazd przez pole innego województwa przenosi jego koszt do pierwszej realizowanej fali.

## Bilans siatki

| Województwo | PRG km² | Wszystkie pola | W planie Podlasia | Dodatkowo u wcześniejszych sąsiadów | Nowe | km osi OSM | Budynki OSM WORKING_VALUE |
|---|---:|---:|---:|---:|---:|---:|---:|
| [Mazowieckie](mazowieckie.png) | 35 529,18 | 8 877 | 174 | 0 | 8 703 | 82 733 | 2 460 024 |
| [Warmińsko-mazurskie](warminsko-mazurskie.png) | 24 150,65 | 6 025 | 128 | 114 | 5 783 | 37 006 | 563 583 |
| [Lubelskie](lubelskie.png) | 25 134,04 | 6 284 | 5 | 193 | 6 086 | 44 565 | 1 369 490 |

[Indeks krajowy](indeks.csv) zawiera 20 875 unikalnych pól trzech województw. Z nich 303 ma już ID w [planie Podlasia](../codex-podlasie-plan-s25/plan.csv). Dwa pola 20+14+28 i dwa 20+14+06 wchodzą do kilku kolumn regionalnych. Po odjęciu wspólnych pól pozostaje **20 572**. Plan czterech województw rośnie z 5065 do 25 637. Stan faktyczny pozostaje na 218 definicjach, zatem do pełnej realizacji czterech województw brakuje 25 419.

Według [ADR 0203](../../docs/adr/0203-trasa-bialystok-knyszyn-plan-kafli-i-kafel-maczka.md) narożnik SW w EPSG:2180 to (776971 + 2048i, 595199 + 2048j). Uwzględniono każde pole o dodatnim polu przecięcia z PRG. Suma różni się od powierzchni każdego województwa o mniej niż 1 m². Kontrola Podlasia dała zero różnic kluczy. TERYT przechowuje wszystkie przecięcia w badanej czwórce, pierwszy wskazuje właściciela kosztu (20, 14, 28, 06). Przed generacją szukaj po (i,j), zachowaj istniejące ID i uzupełnij dane obu stron szwu. Kolumna istnieje jest pusta dla całego zestawu.

## Kolejność robót

| Nowe pola wg pierwszego właściciela | 1 • S/A/DK | 2 • miasta i przemysł | 3 • DW | 4 • reszta |
|---|---:|---:|---:|---:|
| Mazowieckie | 1470 | 929 | 1021 | 5283 |
| Warmińsko-mazurskie | 775 | 321 | 806 | 3881 |
| Lubelskie | 638 | 532 | 896 | 4020 |

1. **Mazowieckie.** Najbliższe bbox to s8-zambrow-22 i -23 (11,84 i 11,87 km do PRG w linii prostej). Od planowanego podlaskie-064-083 (-36,-17) prowadź S8 przez Ostrów Mazowiecką i Wyszków do Warszawy. Otwiera największy z trzech rynków docelowych według liczby obrysów. Dołącz węzeł S61 i zarezerwuj DK19 od podlaskie-093-056 przez Łosice. Następnie obsłuż siedziby powiatów, magazyny Warszawy i przemysł Płocka, Siedlec i Radomia. Połącz DW z bramami zakładów, na końcu uzupełnij obszary rolnicze i doliny rzek.
2. **Warmińsko-mazurskie.** dk65-grajewo-23 i -22 leżą 1,31 i 1,46 km od PRG. Zacznij od S61 Via Baltica przy podlaskie-071-124 (-29,24), połącz oba podlaskie odcinki przez Ełk i dodaj DK65 z Grajewa. To najmniejsza fala nowych pól i drugi wjazd od strony istniejącej sieci. Dalej DK16, S7, obsługa siedzib powiatów oraz zaplecza Ełku, Olsztyna i Elbląga. Następnie DW wokół jezior, na końcu lasy i wody z kontrolą mostów.
3. **Lubelskie.** Najbliższe dw678-11 i dw678-05 dzieli od PRG 83,66 i 84,01 km. Pięć wspólnych pól z Podlasiem nie zapewnia wjazdu DK19. Zabezpiecz mazowiecki łącznik do pól (-11,-58) i (-10,-58), m.in. OSM way 125831901. Poprowadź Via Carpatia po dostępnych DK19/S19 przez Międzyrzec Podlaski i Radzyń Podlaski do Lublina. Dodaj S17 i dojazdy do siedzib powiatów, przemysłu Świdnika, Puław i Chełma. Potem DW do punktów odbioru płodów rolnych, na końcu tereny nad Bugiem i Roztocze.

Etapy regionalne etap_14, etap_28 i etap_06 są niezależne. Na wspólnym polu sprawdź wcześniejszy priorytet obu stron, nawet jeśli koszt zapisano tylko raz. Przed odbiorem przejedź trasę w obu kierunkach, sprawdź ograniczenia dla ciężarówek, łącznice, bramy i możliwość zawracania. Przebieg planistyczny nie potwierdza przejezdności.

## Koszt przyrostowy WORKING_VALUE

| Fala | build_world w godzinach, scenariusz Dojlidy / Supraśl | Dysk TB, dziesiętnie |
|---|---:|---:|
| Mazowieckie | 1746 / 4901 | 9,05–18,10 |
| Warmińsko-mazurskie | 1160 / 3256 | 6,01–12,03 |
| Lubelskie | 1221 / 3427 | 6,33–12,66 |
| Razem | 4127 / 11 584 | 21,39–42,79 |

Mnożniki na nowe pole pochodzą z [Dojlid](../tile-bialystok-dojlidy-zabludowska-s25/WYNIKI.md) 722,20 s i [Supraśla](../odbior-dw676-suprasl-02-s25/WYNIKI.md) 2027,1 s. To dwa scenariusze szeregowe bez ingestu, importu, QA, powtórek i kolejki heavy. Nie wyznaczają granic czasu. [Skorupy](../odbior-bialystok-skorupy-s25/WYNIKI.md) zajęły aż 9478,1 s. [Plan Podlasia](../codex-podlasie-plan-s25/WYNIKI.md) przyjmuje 26–52 GB na 25 wejść z derived, bez Library i importu. Dysk oznacza zachowanie wszystkich produktów. Reprezentatywność UNVERIFIED. Po pilotażu Podlasia przelicz osobno wieś, miasto i węzły jako sumę liczebności klas razy mediana oraz p95 czasu i bajtów. Do tego czasu przechowuj produkty falami.

## Dane i kontrola

- Granice GUGiK [PRG WFS](https://mapy.geoportal.gov.pl/wss/service/PZGIK/PRG/WFS/AdministrativeBoundaries?SERVICE=WFS&REQUEST=GetCapabilities) A01_Granice_wojewodztw pobrane 14.12.2026. SHA256 9079c9d9b4661b72985a81c1e6271d7c204bfeeb3ac9bc38f09aaf4f5d91fae2.
- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), dane pochodne ODbL. [Geofabrik Polska](https://download.geofabrik.de/europe/poland.html), pliki nazwa-261213.osm.pbf. SHA256 w kolejności tabeli
  - 7056abec06eb2528803da439392ee3c9acadd76b6dc7a5e177a6330ed3f0234a
  - 4e45b8841a01061dea9dd09c2ce5894bddab77a0e68bd06cfd020c72ce9ca284
  - d6e8e301e51a65b1ac7d529dce490eb84c16b773e4733eb737c24022b08a9793
- Kilometry w granicach PRG obejmują motorway, trunk, primary, secondary, tertiary, residential, unclassified, service, living_street i łącznice. Jezdnie osobno. Ref po podziale średnikami, A/S lub numer jedno- i dwucyfrowy w etapie 1, trzy cyfry w 3. Bez budów. Budynki to centroidy linii zamkniętych way z kluczem building, bez relacji i bez dróg. Kompletność i klasy UNVERIFIED. Wielkości opisują całe województwa, także części wspólnych pól.
- Etap 2 WORKING_VALUE obejmuje wszystkie punkty city/town w promieniu 2 km oraz pola przecinające linie obrysów industrial z centroidem w województwie i odległością linii do miasta do 6 km. To szerszy wybór niż siedziby powiatów. Przed zleceniem sprawdź ich kompletność z TERYT i dostęp do zakładów. Etap 4 wypełnia pozostałe pola.
- [Testy](testy.txt) 77/77. Obejrzano trzy PNG. Wyłącznie plan, bez zmian świata, Unity, build_world i porównań High clear/overcast.

**Dla lidera** — sprawdź szew S8 (-36,-17) z planem Zambrowa, wybierz pierwszy sąsiedni kafel z ciągłą osią do Ostrowi Mazowieckiej i zmierz koszt pilotażu przed przydzieleniem całej fali.
