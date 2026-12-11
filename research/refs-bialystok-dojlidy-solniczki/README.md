# Solniczki • (2, −5) • materiał do odbioru południowego szwu

**Rekomendacja ESTIMATED** — zachować przejazd N–S i kontekst obu powiatów. Dostawę pozostawić wyłączoną do kontroli manewrów. EPSG:2180, E/N w metrach, bbox [781067,584959,783115,587007]. Karta i regions.py zgodne. ADR 0380 wskazano w karcie, brak osobnego dokumentu w tej rewizji.

[Manifest 35 kadrów](manifest.csv) • [O01–16](sheet15.jpg) • [O17–32](sheet31.jpg) • [OSM WKT](osm.csv)

## SOURCED [OSM, O01–15] — przejazd od Dojlid Górnych

Scalenie dziewięciu przyciętych linii tertiary po końcach daje jedną linię 2084,72 m od (781711,55; 587007) do (782071,37; 584959). Wszystkie asfaltowe. Kierunek tabeli odpowiada kolejności punktów way. Brak oneway na tej osi. Kreska oznacza brak tagu.

|way od N|pasy OSM|maxspeed km/h|kontrola|
|---|---:|---:|---|
|256316807 Białostocka|—|50|O01–09, zachodni chodnik 759006732, wschodni ciąg 697722569|
|726996804|—|—|O09–10, nie urwać drogi za Wiejską|
|256317008|—|—|O10, most layer=1, ok. 17 m po osi|
|256317012|—|50|O11–12, dwa różne węzły|
|846884972|2|50|O12, wloty wschodni i zachodni przesunięte|
|846884971|2|50|O13, jezdnia na zachód od pętli|
|1527541347|2|50|O13–14, krótki łącznik|
|1527541346|2|30|O14, source:maxspeed=sign, N 585227,5–585158,3|
|1527541345|2|50|O15, wyjście S|

**ESTIMATED [O03, O05, O09, O11]** — na północnym odcinku przyjąć roboczo 1+1. Na odsłoniętych wlotach nie widać wydzielonych pasów skrętu. Brak turn:lanes, ronda i węzłów traffic_signals w wyciągu. Pętla O13 ma osobną geometrię. Nie zamieniać turning_circle w ronda. Oświetlenie, sygnalizacja w terenie, B-16, B-20, ograniczenia mostu i obowiązywanie limitów dzisiaj UNVERIFIED. O11 ma give_way 10748745215 na 209995968 (Niewodnica Nargilewska).

### Różnice i pułapki przy generacji

- SOURCED [O03, O09, O12, osm.csv] Dziewięć punktów crossing, tylko 7089377699, 7089371582 i 7437678848 leżą na głównej osi (N 586664, 585802, 585444). Pozostałe są odsunięte o 7,66–11,12 m. W O03 i O09 czerwone przejazdy po stronie wschodniej i zebry na wlotach. Przypisać do dróg bocznych zgodnie z geometrią. Nie powielać zebry przez główną.
- SOURCED [O03, O09, O11–13] Sześć bus_stop w trzech parach Solniczki I, II i Niewodnica Nargilewska. O09 pokazuje poszerzenie po wschodniej stronie na północ od zebry, brak bus_bay na osi. ESTIMATED zatoka, pozostałe profile i typ wiat UNVERIFIED. Nie kopiować zatoki automatycznie.
- SOURCED [O13] 795213061 → 846884970 prowadzą od N 585276 przez wschodni łuk do N 585349, oba oneway=yes, access=no, psv=yes. Wykluczyć z tras ciężarówki. O03 ma inny, jednokierunkowy dojazd 256317013 od Leszczynowej do Białostockiej.
- SOURCED [O16] Widoczny dojazd na plac nie ma odpowiednika service ani gate w wyciągu. O15 pokazuje budowę, więc nie utrwalać składu materiałów jako stałego obiektu. M01 z 2017 r. bez widocznej linii osi nie rozstrzyga oznakowania w 2024 r. O07 częściowo zakrywają korony.
- SOURCED [PBF] 158 way z highway łącznie z pieszymi i dojazdami, inny zakres niż lista dodatkowych dróg w karcie. Skan relacji type=restriction z członem way z tej listy dał 0. Droga 1182112181 na SW ma maxweight=10 [O28], lokalizacja tarczy B-18 UNVERIFIED. Nie przenosić limitu na oś główną.

### Boczne połączenia SOURCED [osm.csv, O17–32]

W — Wiejska 207878461 → 207878469 (N 585694), asfalt opisany na krótkiej końcówce. Leśna 705272025 compacted (N 586029,6), odnoga 1248745782 ground. Na południu 209995975 sand. E — zachować 129304686 asfalt od (782046,1;585430,1) do N 585110,7 przez rozwidlenie O30. Pozostałe przecięcia E to 807876232 (585400,4), 256312503 (586309,7), 197438155 track (586568,8). Szwy są geometryczne, test routingu UNVERIFIED.

## Dostawy ESTIMATED — fikcyjne nazwy robocze

1. **Skład Północny** [O03, 256317013]. Wjazd od Leszczynowej (781815,2;586656,0), wyjazd na zachód (781778,2;586699,3). Zachować kierunek. Łuk i miejsce postoju sprawdzić przy ciągu pieszo-rowerowym i zacienionym wyjeździe. Nie zakładać, że cały jasny teren jest dostępny.
2. **Skład Nad Łąką** [O16, O17]. Z 207878461 na południe około (781821;585737), odczyt środka jasnego wjazdu z obrazu O16, skala 0,25 m/px. Budynki industrial 1107529815 i 1107530046 mają po jednej kondygnacji według OSM. Między rzędami materiałów mało miejsca. Nie łączyć automatycznie z piaszczystą 704206288 na zachodzie.

Dla obu brama, jej światło, dostęp prawny, wolny promień skrętu oraz możliwość zawracania zestawu UNVERIFIED. Z ortofoto nie wynika obrys przejezdny między składowanymi przedmiotami. Potrzebny aktualny widok wjazdów i symulacja obwiedni zestawu przed authored_overrides.

## Wygląd i kamery

SOURCED [C01, C02, O17–24, O29–32] Zachować nieregularne odstępy, starszy typ domu z żółtym szalunkiem, wysokim cokołem i użytkowym szczytem, obok budynki gospodarcze i siatka. Nowsze bryły z dachami czterospadowymi, grafit i ceglasty czerwony. Nie ujednolicać koloru podjazdów. [M01, O04–08, O22] Skupiska iglastych i liściastych, przerwy na pola, pojedyncze szpalery przy działkach. ESTIMATED sosna i brzoza, dokładne gatunki, współczesne elewacje, liczba pięter domów, oprawy i funkcje handlowe UNVERIFIED.

Kamery ESTIMATED na osi OSM, azymut od północy siatki zgodnie z ruchem wskazówek zegara z cięciwy 8 m. Wysokość do ustalenia z NMT.

|E|N|°|cel|
|---:|---:|---:|---|
|781711,8|587006,0|168|szew N|
|781779,1|586694,2|169|O03|
|781901,7|586153,0|167|Leśna|
|781967,4|585855,1|167|O09|
|782002,4|585699,0|167|most|
|782041,0|585502,8|173|O12|
|782050,7|585343,2|177|pętla|
|782056,3|585243,3|177|limit 30|
|782069,0|585003,7|177|szew S|

## Źródła i odtworzenie

- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, osobny wyciąg osm.csv. Data/raw/osm/podlaskie-261108.osm.pbf SHA256 0FF26CD42F175A5711C69B6D3087A9DCD3BB93367EDA16809C75A11CE6C3869D. audit.py filtruje wybrane tagi i way z wierzchołkiem w buforze. Lokalny zestaw Data/raw/refs/bialystok-open-data/*.geojson bez przecięć, brak potwierdzenia z miasta.
- Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl). [Arkusze, daty i URL](../../Data/SourceManifests/wave-offline-orto-bialystok-dojlidy-solniczki.json). 32 wycinki 144 × 144 m z czterech arkuszy jednego nalotu według daty produktu, bez przypisywania im statusu niezależnych zdjęć ulicznych. E/N wskazuje środek. Miniatury zbiorcze z numerami. O01 obejmuje mały margines za szwem.
- Tylko porównanie wizualne, poza bazą OSM i buildem. C01/C02 Krzysztof Kundzicz [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), M01 zsolt [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), pomniejszono i zapisano jako JPEG. Odnośniki do oryginałów w manifeście. Commons geosearch 1500 m od 53.06457,23.21199 dał dwa zdjęcia wewnątrz. Mapillary bbox jeden wynik, Panoramax i KartaView zero. Brakuje 27 do 30 zdjęć ulicznych.
- Z katalogu worktree przez wskazany wgpy.cmd kolejno audit.py, ortho.py i manifest.py z katalogu pakietu. Pliki C01/C02 i M01 dostarczone statycznie.
