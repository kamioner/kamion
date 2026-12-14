# Suwałki i Dubowo Pierwsze • etap 2

Najpierw zbudować południowy pas dostaw. Węzeł Suwałki Południe, Raczkowska i Leśna pozwalają zestawić krótki kurs między halami z wyjazdem na S61. Centrum potraktować jako osobne zadanie z dostawą lokalną.

![Sieć drogowa i cele](mapa.png)

## Sieć

[Opis GDDKiA](https://www.gov.pl/web/gddkia/s61-obwodnica-suwalk) potwierdza przebieg obwodnicy. Tranzyt w grze prowadzić S61 od strony Augustowa i Ełku przez Południe, Zachód i Północ ku Budzisku. Zjazd Zachód obsługuje kierunek Bakałarzewa. Estakady modelować osobno od jezdni pod nimi, np. [obiekt południowy](https://www.openstreetmap.org/way/208411145). Nie łączyć geometrii na podstawie przecięcia linii.

| Oś wg ref OSM | Fragmenty do odwzorowania |
|---|---|
| DW652 | Filipowska, Sikorskiego, Bulwarowa, ronda POW i Suwalskiej Brygady Kawalerii |
| DW653 | Bakałarzewska, 24 Sierpnia, wspólny fragment Utraty, Sejneńska |
| DW655 | Raczkowska, Leśna, odcinki Utraty, wschodni i północny łuk przez 100-lecia Niepodległości, Pileckiego, Armii Krajowej do Reja |
| DW662 | Wojska Polskiego, Utrata, Podhorskiego, Pułaskiego, rondo Unii Europejskiej |

[osm.csv](osm.csv) zawiera odnośniki do geometrii. Czerwone liczby oznaczają maxweight w tonach. Kościuszki w345122892 ma 11 t, grupa czterech odcinków przy 22.9215 E, 54.083 N ma 18 t. Na wschodzie w231916353 ma 7,5 t, w231916345 i w254215582 po 15 t, w48213804 ma 16 t. Ograniczenia przypisać tylko do wskazanych way. Bliskość etykiety do DW nie przesądza o zakazie na DW.

Cztery hgv=no dotyczą drogi serwisowej, mieszkalnej, secondary i track. Parkingi w207315518 na północnym wschodzie (designated) i w641557096 przy Dubowie (yes) są potencjalnymi postojami. 118 maxheight=default, zero liczbowych maxheight. maxheight:signed=no nie określa prześwitu. Skrajnie, wyjątki dostaw i dostęp przez bramy UNVERIFIED. Dane służą do gry.

## Zlecenia

Numery odpowiadają mapie i adresom w osm.csv. Nazwy funkcjonalne zastępują marki. Dobór według funkcji i lokalizacji, bez rankingu obrotów. Ładunki i sposób obsługi są propozycją gry (WORKING_VALUE). Punkt mapy to pierwszy węzeł obiektu. Położenie i liczba ramp UNVERIFIED.

| ID | Obiekt i adres według OSM | Proponowana obsługa |
|---|---|---|
|1|Centrum logistyki i dystrybucji, Leśna 68|przeładunek palet, cofanie do doku|
|2|Magazyn, Wojska Polskiego 102|odbiór drobnicy, rampa tylna|
|3|Zakład wyrobów metalowych, Karola Majerskiego 19|profile, załadunek boczny na placu|
|4|Zakład spożywczy, Wojska Polskiego 108a|dostawa opakowań do bramy|
|5|Przetwórnia mleczarska, Wojska Polskiego 110c|odbiór chłodnią, dok z uszczelnieniem|
|6|Fabryka mebli metalowych, Wojska Polskiego 114A|blacha na wejściu, szafy na wyjściu|
|7|Zakład produkcyjny, Brylantowa 7|kartony i ramy, dok wysyłkowy|
|8|Zakład kablowy, Szafirowa 9|bębny, załadunek boczny|
|9|Kompleks meblowy, Dubowo I 60|płyty, plac manewrowy i brama hali|

Pierwszy scenariusz: puste opakowania z 1 do 4, następnie odbiór z 5 do 1. Drugi: odbiór z 9 na S61. Sprawdzić ciągłość dróg serwisowych, strefy prywatne i tor naczepy przed wyznaczeniem punktów spawnu.

## Typologia dla generatora

Percentyle p10/p50/p90 osobno dla liczbowych building:levels i height na obiektach OSM. Próby nie są sparowane. Wysokości tagowane, bez pomiaru LiDAR. WV = WORKING_VALUE w metrach, wyłącznie do makiety. Kolory opisowe z kadrów, bez kalibracji albedo. Dachy i kolory bez kadru to WV.

| Typ / building | n poziomów • p10/p50/p90 | n wysokości • p10/p50/p90 m lub WV | Dach | Elewacja i detal | JPG |
|---|---|---|---|---|---|
|blok / apartments|248 • 3/5/6|44 • 14/20/35|płaski|krem, brzoskwinia, piony balkonowe, trawnik|13–15|
|dom / house|1536 • 1/2/2|1 • pojedynczy wpis 11, domyślnie WV 8|spadzisty grafit lub ceglasty|jasny tynk, cegła, uskoki szczytów|20–21|
|hala / industrial|33 • 1/1/1|0 • WV 9|niski spadek WV|jasnoszara blacha WV, instalacje i silosy osobno|73 tylko instalacje|
|magazyn / warehouse|27 • 1/1/1|0 • WV 10|attyka WV|szarość, ciemny cokół, bramy WV|brak|
|usługi / commercial|5 • 2/2/2,6|0 • WV 8|spadzisty|pastelowy tynk, witryny parteru|06–07|
|pierzeja śródmiejska|brak próby|WV 9|kalenica równoległa do ulicy|ochra, krem, gzyms, rytm okien|22, 24–25, 30, 32|
|ratusz i świątynie|indywidualne|UNVERIFIED|wieże osobno|jasne pilastry, arkady ratusza|02, 27, 35–36|

Zaokrąglać dopiero w generatorze. Nie przypisywać mediany wysokości bloków każdemu pięciokondygnacyjnemu budynkowi. Wysokie dominanty wymagają lokalnej weryfikacji.

## Materiał i granice

[25 miniaturek Commons](attribution.csv), bez zmian poza skalowaniem Commons. Autor, tytuł, URL pliku i licencji w każdym wierszu. 00–01 S61 i bariery, 03–05 ulice i skrzyżowania, 23 wiata przy Kolejowej, 71 parking i zieleń, 75 przekrój Wojska Polskiego. Marki widoczne na dokumentacji pomijać w grze. Przy adaptacji respektować BY i SA. Brakuje jednoznacznych zbliżeń ronda, wiaduktu, bazy przewoźnika, doków i stanowiska tankowania TIR. Nie potwierdzono obsługi TIR na zdjęciu 23. Limit API Commons wymusił odczyt stron plików zamiast pobierania przez open_sources.py.

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, także dla wyciągu CSV. [Geofabrik Podlaskie](https://download.geofabrik.de/europe/poland/podlaskie.html), stan PBF 2026-12-13 21:20:59 UTC. Zakres 22.82–23.03 E, 54.035–54.18 N, węzły i drogi z pierwszym punktem wewnątrz, bez relacji i dróg przecinających ramkę z początkiem poza nią. Obejmuje obrzeża. Punkty nie wskazują wjazdów.

## Bilans

Przed → po: 0 → 25 zdjęć, 0 → 9 celów, 0 → 1 mapa. Zmieniono STATUS.md i research/podlasie/suwalki (JPG, attribution.csv, osm.csv, mapa.png, WYNIKI.md). 77 testów zaliczonych w 132,18 s w czterech wskazanych zestawach. Bez Unity, visual-qa i generowania kafli. Dowody lokalne w artifacts/research-podlasie-suwalki-s25 tego worktree: tests.txt, przeglad.jpg, mapa.png. Lider: zweryfikować bramy 1, 4, 5 na ortofoto GUGiK i ustalić tor dojazdu przed generacją.
