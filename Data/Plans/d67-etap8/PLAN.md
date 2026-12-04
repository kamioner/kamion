# Etap 8 · S8 Jeżewo – Zambrów · fala 26

Właściciel zatwierdził realizację etapów 7–9 kolejno oraz pobranie danych GUGiK 02.12.2026. Ślad planu prowadzi z S8 w Jeżewie do S8 przy wschodnim wjeździe do Zambrowa. Odcinek mierzy **36 149,826 m w stronę Zambrowa** i **36 149,876 m w stronę Jeżewa** po osiach z przypiętego PBF `podlaskie-261108.osm.pbf`. [Propozycje i źródła](../d67-etap7-propozycje/PROPOZYCJE.md) · [Siatka ADR 0203](../../../docs/adr/0203-trasa-bialystok-knyszyn-plan-kafli-i-kafel-maczka.md)

## Kafle i przejazd

- **23 nowe kafle** `s8-zambrow-01…23` i **kotwica `s8-12`** z etapu 1. `s8-11` daje zachodni przejazd S8 do wschodniej krawędzi kotwicy. Zestaw [build_regions.d67-etap8.json](../../build_regions.d67-etap8.json) zachowuje cały dojazd etapu 1, bo sam zbiór `d67-full` nie obejmuje `s8-12`.
- [Kolejka](queue.csv) zaczyna się przy kotwicy. [Przejazd](przejazd.csv) ma po 24 wizyty w każdą stronę, bez powtórzeń w jednym kierunku. W kolumnach `via_E/N` podano węzeł zmiany way, a przy braku takiego węzła punkt pomiarowy w połowie wizyty. Punkty kontrolne generatora używają tylko węzłów zmiany way, gdy występują.
- [Szwy](szwy.csv) zapisują zawsze dwie osie w EPSG:2180, w kolejności tam / powrót. Rozstaw wynosi **11,072–53,829 m** mierzony wzdłuż wspólnego boku. [Styki](styki.csv) uwzględniają również istniejących sąsiadów poza mierzonym śladem.
- [Szkic linków i paths](route_links.WORKING_VALUE.yaml) ma osobne odcinki dla obu jezdni. Pierwszy link do Zambrowa zaczyna się na wschodnim boku `s8-12` po trasie S8 z `s8-11`, przed punktem startowym pomiaru. Policzony na istniejącym grafie kotwicy ma 2 153,633 m. Długość szkicu powrotnego w kotwicy wynosi 1 590,889 m. W obu kierunkach graf kotwicy dopina właściwe brzegowe ways `957612911` i `536436347` (odchyłka obu poniżej 1 mm). Dokładne punkty pasów i przejazd w nowym grafie wymagają odbioru.
- Pod Zambrowem dwa punkty pomiarowe wewnątrz ways przypinały się do obcej drogi na przyciętym grafie OSM. Jawne nadpisania w `plan.py` wybierają węzły `2012727867` i `2012727861` na odpowiednich jezdniach. Odcinki w ostatnim kaflu wydłużyły się względem punktów pomiaru o 662,69 m do Zambrowa i 670,58 m na powrocie. Audyt potwierdził 46 z 46 ścieżek na drogach głównych S8 w nowych kaflach.
- W grafie kotwicy rzędne **terenu** przy zachodnich węzłach to 128,08 i 128,04 m. W istniejącym pliku `terrain.json` zapisano 0 brakujących próbek. Sprawdzono graf, trasę, manifest świata i oba GLB kotwicy. [Preflight fali 26](../../../artifacts/regen-wave-26-s25/README.md)

## Krytyczne miejsca odbioru

| Kafle | Pomiar | Odbiór |
|---|---|---|
| `s8-12 / 01` | E 748299, dwie osie N 591452,114534 i 591439,658683. | Obie jezdnie i to samo oznakowanie po obu stronach. Sprawdzić również stary wyjazd `s8-12 → s8-11` na DW671. |
| `01 / 02` | Kąty 68,32° i 67,65° od normalnej. | Końce pasów, przekrój, bariera i pobocze po skosie. |
| `09 / 10` | N 587007, 69,15° i **70,88°** od normalnej. Osie oddalone na krawędzi o 53,829 m. | Obie jezdnie w High clear i overcast, zwłaszcza asfalt, znaki poziome, pobocze, barierę i niweletę. |
| `16 / 17 / 18` | OSM `372723840` i `372723841`. Pomost w stronę Zambrowa ma 170,96 m. Kafel 17 obejmuje 71,64 m osi do Zambrowa i 32,88 m powrotu. Tor `672037204` przecina wszystkie trzy kafle. | Wczytać trzy kafle naraz. Sprawdzić oba pomosty nad koleją, skrajnię, przyczółki i brak gwałtownej zmiany położenia zestawu. Kafel 17 ma `needs_neighbour_context`, a wszystkie trzy mają włączony etap kolei. |
| `21 / 22` | N 576767 przecina `253656373` / `253656365` nad Dębem. Najbliższy węzeł osi 2,32 m od szwu. | Oba pomosty i nawierzchnia przy szwie, ciągłość cieku i obu brzegów. Woda włączona po obu stronach. |

Przy narożniku (−26,−7) przesunięcie tylko jednej z dwóch linii o ±128 m (`WORKING_VALUE`) nadal tnie oba pomosty. Wariant lokalnych linii **E +128 m i N −128 m** omija oba pomosty oraz wydłuża ślad w odpowiadającym polu do 436,98 / 397,81 m. Takie przesunięcie wymaga ponownego podziału sąsiednich kafli lub niepełnych styków, dla których preflight fali 24 wykazał ryzyko otwierania zapór na całym boku. Plan pozostawia siatkę ADR 0203. Jeśli w odbiorze pojawią się podwójne przyczółki lub zerwany pomost, fala ma się zatrzymać przed publikacją. Wariant zmiany szwu wymaga osobnego sprawdzenia zapór, ponownego doboru arkuszy oraz ponownego `prepare`.

Próba B-212 wykazała, że przy czasach ADR 0235 i 90 km/h komplet trzech `Ready` w stronę Zambrowa pojawia się 68,193 m za początkiem pomostu. Odbiór fali 26 obejmuje przejazd z pomiarem czasu aktywacji, zatrzymanie przed pomostem lub wcześniejszą zaporą przy opóźnieniu oraz pomiar skrajni w dwóch przekrojach. [Ślad prób, warunek zatrzymania i współrzędne](b212/README.md)

Kafle `17`, `19` i `21` mają `no_standalone_start`. Odcinki w kierunku domyślnej trasy mają odpowiednio 71,64 m, 417,13 m i 383,04 m wobec 450 m wymaganych przez ADR 0231 §5a.

[Mosty](mosty.csv) zawierają 24 odcinki z tagiem mostu/wiaduktu w stronę Zambrowa, w tym 50,21 m nad Śliną i 93,27 m nad Kołomyją. [HGV](hgv.csv) zapisuje tagi z obu osi. PBF wskazuje 11,5 t na oś i nie zawiera `hgv=no` lub `maxweight` na tym śladzie. Nośność konkretnych konstrukcji, aktualne ograniczenia przy węzłach, wybór MOP i dokładne bramy dostaw pozostają **UNVERIFIED**. Propozycja to kurs paletowy z postojem na MOP. Wschodni wjazd do Zambrowa jest granicą pomiaru, a dojazd z S8 pod bramę wymaga sprawdzenia na grafie i przejazdu zestawem.

## Dane i odtworzenie

- NMT 1 m PL-EVRF2007-NH, ortofoto RGB 0,25 m oraz BDOT10k GPKG, LoD1 2024 i LoD2 2017 z oficjalnych usług GUGiK. Dobór arkuszy według obwiedni rdzenia z marginesem 32 m (`WORKING_VALUE`). Powiaty według PRG dla rdzenia i otoczenia ±4200 m. Powiaty **2002, 2007, 2013, 2014**, w tym 2007 wyłącznie w otoczeniu. Źródło zachodniego wycinka opisuje [manifest PRG](../../SourceManifests/gugik-prg-powiaty-s8.json).
- [Arkusze](arkusze.csv), [paczki](paczki-powiatowe.csv), [cache z SHA-256 i rozmiarami](cache.csv), [maski rastrów](pokrycie.csv) i [różnice rzędnych na wspólnych bokach](rzędne-szwów.csv) są wejściami i dowodami statycznymi. ORTO służy wyłącznie jako referencja wyrównania i odbioru.
- Maski w każdym kaflu wykazały 0 brakujących próbek NMT wraz z marginesem 32 m i 0 brakujących pikseli ORTO w rdzeniu. Rzędne na 22 szwach pomiędzy nowymi kaflami są identyczne. Maksymalna różnica surowej wysokości względem zakodowanej wysokości kotwicy wynosi 0,221 mm.
- Okno ekstraktu OSM rozszerzono do `(22.19, 52.96, 23.37, 53.66)`. Zmierzone skrajne granice otoczenia na zachodzie i południu to 22,19372°E i 52,96211°N. Przy pierwszym wykonaniu fali zmieni się klucz cache ekstraktu.

Z katalogu worktree w PowerShell:

```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy Data/Plans/d67-etap8/plan.py
& $wgpy Data/Plans/d67-etap8/plan.py --definitions
& $wgpy -m tools.worldgen.navgraph.build_stage_restrictions --pbf Data/raw/osm/podlaskie-261108.osm.pbf --stages 8
& $wgpy Data/Plans/d67-etap8/dane.py prg
& $wgpy Data/Plans/d67-etap8/dane.py index
& $wgpy Data/Plans/d67-etap8/dane.py download
& $wgpy -m tools.worldgen.wave_inputs Data/Plans/d67-etap8 --write
& $wgpy Data/Plans/d67-etap8/odbior.py
& $wgpy Data/Plans/d67-etap8/odbior.py --raster
& $wgpy Data/Plans/d67-etap8/odbior.py --graf-osm
```

Dane OSM © OpenStreetMap contributors, ODbL 1.0.
