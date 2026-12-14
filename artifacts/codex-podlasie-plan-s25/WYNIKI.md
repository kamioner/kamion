# Podlaskie po Białymstoku • 13.12.2026

**218 → 5065 pól w planie, 4,5281% → 100% powierzchni PRG.** W katalogu Data/Regions tej gałęzi jest 218 katalogów i tyle samo definicji, o jeden mniej niż w opisie zadania. Wszystkie mieszczą się w województwie. Obecne bbox pokrywają 914,358272 z 20 193,044165 km² EPSG:2180. Pozostaje 19 278,685893 km². Sprawdziłem unikalność pól, zgodność prostokątów i sumę przecięć z PRG z tolerancją 1 m². Stan plików regionów po pracy nadal 218. Nie mierzyłem dostępności w playerze.

![Pokrycie i etapy](mapa-pokrycia.png)

| Etap | Pola | km osi OSM w polach | Budynki WORKING_VALUE |
|---|---:|---:|---:|
| 0. [Inwentarz](inwentarz.csv) | 218 | 3836,5 | 100196 |
| 1. S i DK | 456 | 4865,7 | 102111 |
| 2. Centra i przemysł poza etapem 1 | 93 | 1506,4 | 54095 |
| 3. Pozostałe DW | 667 | 4513,1 | 106787 |
| 4. Domknięcie powierzchni, także lasy i pola przygraniczne | 3631 | 15700,0 | 350194 |

## Decyzja dla lidera

Zarejestruj [pierwszą kartę](zadania/01-tile-podlaskie-104-096-s25/task.md), przydziel ADR i prywatne wejścia dla powiatu 2002. Zweryfikuj szew Dojlidy–Zabłudowska. Po pilotażu i pomiarach uruchamiaj [kolejne karty](zadania.md). Pierwsza dwudziestka prowadzi DK19 przez Zabłudów do S19 w kierunku Bielska Podlaskiego. W jej prostokątach jest 181,36 km wszystkich osi i szacunkowo 4580 budynków. Wszystkie 20 szwów wejściowych ma wspólny bok 2048 m i przecięcie z DK19 lub S19. Pozyskaj BDOT10k 2003 przed kartą 16. Nie zakładaj przejezdności łącznic bez kontroli kierunków, ograniczeń i eksportu trasy.

[Plan](plan.csv) zawiera bbox E_min N_min E_max N_max, TERYT, osie, budynki, priorytet, limity i sąsiadów. Zachowano ID istniejące. Proponowane nowe slugi podlaskie-III-JJJ kodują i+100 oraz j+100 względem SW kafla C (776971,595199), krok 2048 m wg ADR 0203. Przed kolejnym województwem sprawdź krajowy indeks (i,j), aby ponownie użyć pól granicznych. Priorytet 0 oznacza inwentarz. Po pilotażu wybór w każdym etapie preferuje pola ze wspólnym bokiem z wcześniejszymi, potem odległość od C. Kolumna wczesniej wskazuje szwy do sprawdzenia przy odbiorze, szwy także przyszłych sąsiadów. Sześć nowych pól bez wcześniejszego sąsiada wymaga osobnego startu lub wcześniejszego łącznika. Wstrzymaj publikację odizolowanych odcinków do połączenia grafów.

[Drogi](drogi.csv) podają ID według ref. W układzie istniejące + nowe mamy S8 37+15, S19 4+39, S61 0+93, DK8 29+39, DK19 32+51, DK63 0+65, DK65 56+30 i DK66 0+71. DK61 ma zero trafień ref=61 w analizowanej sieci. Zweryfikuj oznaczenia przed integracją, nie przypisuj S61 automatycznie do DK61. Współbieżne numery i skrzyżowania powtarzają pola. OSM ref rozdzielono po średnikach, przyjęto S z numerem, 8 i dwucyfrowe jako DK, 6xx jako DW. Klasy i kompletność UNVERIFIED, szczególnie przy granicach. Bez budów i planowanych tras. km sumuje przycięte linie motorway, trunk, primary, secondary, tertiary, residential, unclassified, service, living_street i ich łącznice. Osobne jezdnie liczą się osobno. Na skraju miary obejmują dostępne dane całego bbox, wyciąg może być niepełny.

[Miasta](miasta.csv) obejmują 14 siedzib. Punkty place mieszczą się już w polach Białegostoku, Grajewa, Moniek i Sokółki. Zambrów ma cztery pola w obszarze analizy poza punktem centrum. Pozostałe dziewięć miast wymaga nowego pokrycia. WORKING_VALUE dla centrum to pola w promieniu 2 km od punktu OSM, dla zaplecza pola przecięte przez obrysy landuse=industrial oddalone od punktu o mniej niż 6 km. Sprawdź dojazdy do bram, place manewrowe, zakazy tonażowe i wyjazdy na DK. To kandydaci do weryfikacji logistycznej. Pełne gminy domyka etap 4.

## Wydajność i ryzyka

- docs/PERFORMANCE_BUDGETS.md, D74, WORKING_VALUE. Dla każdej próby Low 1,8 GB VRAM, High 5 GB VRAM, High 256 MB tekstur łącznie. Proponuję test okna 3×3 z rezerwą 64 MB na wspólne tekstury, czyli 21,33 MB tekstur na pole. To przydział roboczy. Historyczne 22,4 MB samej mapy oświetlenia High w C już przekracza ten udział. Sprawdź współdzielenie, mip streaming i zwalnianie zasobów przed rozszerzeniem okna. W Win64 High 1080p zmierz szczyt VRAM, RAM, p95/p99 (cele 17/20 ms), także przy zmianie okna i powrocie. Brak pomiaru RAM na pole.
- Przy 64 chunkach/tier pełna siatka daje 324160 chunków/tier. Ładuj lokalne sąsiedztwo z wyprzedzeniem w kierunku jazdy, testuj narożniki, cofanie i zmianę LOD. Sprawdź precyzję pozycji daleko od C i ciągłość wysokości. Nie pakuj pełnej siatki do jednej sceny.
- Dysk WORKING_VALUE na podstawie artifacts/codex-bialystok-plan-s25/WYNIKI.md (26–52 GB na 25 wejść z derived). Liniowo 20 pól to 20,8–41,6 GB, 4847 to 5,04–10,08 TB przed Library i importem. Dodaj około 8 GB na aktywny worktree wg zlecenia. W trakcie pracy wolne C/D/E około 92/220/197 GB. Kontroluj fizyczny wolumin junctionów i przechowuj produkty falami. Ekstrapolacja miejska na wieś jest UNVERIFIED.
- Czas generacji UNVERIFIED. Na pilotażu zmierz osobno ingest, build_region, build_world, import i QA. Dla każdej klasy gęstości pomnóż medianę przez liczbę pól, policz też wariant p95 i kolejkę heavy. Nie uruchamiaj całej serii przed pomiarem czasu i rozmiaru.

## Źródła i odtworzenie

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL, Data/raw/osm/podlaskie-261108.osm.pbf. Dane pochodne OSM na ODbL. Źródło danych GUGiK, [PRG](https://www.geoportal.gov.pl/pl/dane/panstwowy-rejestr-granic-prg/) WFS AdministrativeBoundaries A01–A03 z 13.12.2026, 17 powiatów i 119 gmin oraz lokalne archiwa BDOT10k OT_BUBD_A. [SHA-256](SHA256.txt). Budynki przypisano według centroidu BDOT10k w polach pokrytych archiwami 2001, 2002, 2004, 2007, 2008, 2011, 2013, 2014, 2061. Na pozostałych i brzegowych użyto centroidów obwodów zamkniętych way building OSM bez relacji. Możliwe pominięcia i duplikaty. Bez sumowania obu źródeł.

Z katalogu worktree przez wskazany wgpy.cmd uruchamiaj kolejno skrypty z artifacts/codex-podlasie-plan-s25/ w kolejności prg.py, osm.py, bdot.py, plan.py, etapy.py, mapa.py, karty.py. WFS może zmienić wersję. XML, NPZ i pośrednie pola.csv są lokalne. [Testy](pytest-budzety.log) 77/77. Obejrzano podgląd mapy PNG. Bez Unity, visual-qa scen, generacji regionów, zmian Data, push i merge.
