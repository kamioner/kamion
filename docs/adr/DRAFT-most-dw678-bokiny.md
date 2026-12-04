# ADR DRAFT — most belkowy DW678 przez Narew w Bokinach

Status: propozycja do fali 20, gałąź `codex-hero-narew-dw678-s25`. Powiązane ADR 0067, 0317, 0320 i 0330.

## Podstawa

- Oś OSM `w87573970`, długość 213,23 m w EPSG:2180. Oś drogi i pomost biegną wspólnie z podniesionym ciągiem `w578730394` po stronie południowej. Krawędzie przekroju oszacowano z obrysu `w1040531674`. Podłoże to NMT GUGiK 2025, a układ brzegów i przęsło nad wodą porównano z ortofotomapą 2024. [OpenStreetMap, ODbL 1.0](https://www.openstreetmap.org/way/87573970)
- PZDW opisuje stary most jako siedmioprzęsłową belkę ciągłą i podaje rozpiętości teoretyczne 29,60 + 30,20 + 30,05 + 30,00 + 29,85 + 29,70 + 27,78 m. Przebudowa częściowo wykorzystała podpory, wymieniła stalowy ustrój nośny i płytę żelbetową. Docelowy projekt podaje długość całkowitą 208,18 m i szerokość 11,74 m. [Ogłoszenie PZDW, 2012/S 210-345433](https://ted.europa.eu/pl/notice/-/detail/345433-2012) · [Kopia ogłoszenia](https://pl.openprocurements.com/tender/2012-przebudowa-mostu-przez-rzeke-narew-k-m-bokiny-w-ciagu-drogi-wojewodzkiej-nr-678-na-odcinku-kleo/) · [Opis inwestycji PZDW](https://www.pzdw.bialystok.pl/?p=1408)
- Zdjęcie `narew_01` Krzysztofa Kundzicza, CC BY-SA 3.0, pokazuje przeprawę przed przebudową. Służy jako referencja osprzętu i perspektywy. Do assetu użyto materiałów i prototypów z biblioteki projektu. [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Podlaskie_-_%C5%81apy_-_Baciuty;Bokiny_-_DW678_20110827_02.JPG)

## Decyzja

Override `beam_bridge` w `dw678-09` wykorzystuje stacje, profil niwelety i przekrój wygenerowanego łańcucha drogi. Rozpiętości projektu służą jako proporcje do rozstawienia sześciu podpór między końcami przebiegu OSM. Kolejność rozpiętości od zachodu i geometria przekroju dźwigarów, podpór oraz skrzydełek to `WORKING_VALUE`. W przypadku braku pełnego biegu generator zachowuje generyczne podpory i raportuje `stale`.

Jezdnia, płyta pomostu i kolizja nawierzchni pochodzą z generatora dróg. Asymetryczne kapy mają szerokość zależną od końcowej szerokości jezdni. Południowa kapa przejmuje asfalt ścieżki OSM i ma W-beam przy jezdni. Dedykowane siatki High/Low zastępują generyczną balustradę i podpory. Na pomoście zachowano otwartą sylwetkę z ortofotomapy, a dwa maszty na dojazdach wykorzystują prototyp `lamp_9m`. Lokalizacje i obecność tych dwóch masztów są `UNVERIFIED`, przyjęte jako `WORKING_VALUE`.

## Weryfikacja przed falą 20

Wycinek na osi OSM, z lokalnym NMT i geometrią wygenerowaną bez budowy kafla, ma 212,88 m, 7 przęseł, 6 filarów i 2 przyczółki. Dedykowane siatki z dylatacjami mają 8 508 tris High i 1 968 tris Low, kolizja podpór ma 80 tris. Zestaw 99 testów GIS przeszedł, a niezależna ocena geometrii na kadrach Blender clear/overcast dała PASS. Bramka fotograficzna w Unity, widok nocny i sprawdzenie przejazdu zostają do fali 20.

## Korekta po przeglądzie s25

Paletę zewnętrznej balustrady i grzebień dylatacji opracowano na podstawie `narew_01`. Szerokość strefy dylatacji 0,40 m, rozmiar zębów, barwy i wysokość podstawy podpór są `WORKING_VALUE`. Dylatacja wykorzystuje przekrój jezdni i kapy na stacji, z zachowaniem rozdziału przy krawężniku. Cztery obrysy stożków odrysowano z ortofotomapy GUGiK 2024 i osadzono na konformowanym terenie. Próbę Unity URP z asfaltową jezdnią, NMT i taflą z BDOT10k zapisano w `artifacts/codex-hero-fix-bridges-s25`. Położenie masztów, roślinność i przejazd na docelowym kaflu pozostają `UNVERIFIED`.

W rundzie 2 łącznik nawierzchni na nasypie dołączono do maski dróg na gruncie. Dopasowanie przecinających się biegów W-beam uwzględnia teraz wysokość sąsiedniej bariery na stacji złącza i wygładza zmianę na dotychczasowym odcinku przejściowym. W wycinku wykorzystano produkcyjny prześwit NMT pod pomostem.

## Osadzenie podpór (B-265)

Podstawy korpusu przyczółka, obu skrzydeł i stopy filara mają osobne rzędne. Generator próbuje konformowany teren po całej podstawie, włącznie z krawędziami, w odstępach nie większych niż 0,25 m. Pozioma podstawa schodzi co najmniej 0,65 m poniżej minimum próbek. Odstęp i zapas są `WORKING_VALUE`. High, Low i kolizja stosują wspólną geometrię osadzenia. W Osowcu ta sama reguła obejmuje opaskę grodzic wraz z obwiednią żeber High. Szczegóły żeber i skosu oczepu mają uproszczoną kolizję.

## Rama pomostu (B-264)

Rozpiętości są liczone od końca o mniejszej współrzędnej E, a przy równym E od końca o mniejszej współrzędnej N. Belki, odwodnienie, podpory i balustrady używają lokalnej lewej i prawej strony tego kierunku na całym biegu. Przy wyborze kap według przekroju w połowie łańcucha zachód rozstrzyga remis dla osi północ–południe. Dylatacja grzebieniowa wykorzystuje ten sam kierunek pomostu do ułożenia zębów, z wysokościami pobranymi z jezdni i kap.
