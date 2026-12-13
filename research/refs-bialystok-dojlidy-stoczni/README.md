# Dojlidy • Stoczni Gdańskiej | kontrola przed generacją

**Wstrzymać trasowanie ciężarówki w Stoczni Gdańskiej do odczytu wyjątku.** Na dojeździe od miasta M03 i M31 pokazują zapowiedź zakazu dla ciężarówek na prawej odnodze. Osobno sprawdzić wjazd na plac po drugiej stronie DK19. Nie łączyć obu manewrów w jeden węzeł.

## Jak czytać dowody

- SOURCED [rejestr](../../tools/worldgen/regions.py) i karta 0371, pole (3,−3), E/N EPSG:2180 od 783115/589055 do 785163/591103. Samodzielnego ADR 0371 nie znaleziono.
- SOURCED [graf.csv](graf.csv) i [szwy.csv](szwy.csv) © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, podlaskie-261108.osm.pbf z 08.11.2026. Wyciąg obiektów liniowych i punktów, w tym 172 ways highway wszystkich klas. WKT przycięte do bbox, obrysy jako linie, E/N do 0,01 m. Bez relacji i identyfikatorów węzłów składowych, nie używać jako gotowego grafu tras. Osobny skan PBF nie znalazł type=restriction z członkiem way z tej listy. 36 przecięć granicy obejmuje też ścieżki i wielokrotne przecięcia.
- SOURCED [manifest.csv](manifest.csv) podaje autorów, linki, daty i SHA256. M01–36 Mapillary, C01 Wikimedia Commons, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Tylko do oglądania. JPG w Data/raw/refs/refs-bialystok-dojlidy-stoczni/. M to computed_geometry i compass_angle z API, odniesienie magnetyczne/geograficzne UNVERIFIED. Zwłaszcza M32 i M35 wyglądają na wcześniejszy fragment niż sugeruje pozycja względem M33–34. Nie kotwiczyć znaków na GPS zdjęcia.
- SOURCED [ortofoto GUGiK](https://opendata.geoportal.gov.pl/ortofotomapa/81421/81421_1363522_N-34-107-C-b-4-4.tif), zasób PZGiK, aktualność 27.05.2024 wg [indeksu](../../Data/SourceManifests/bialystok-dojlidy-stoczni.gugik-availability.json), 0,25 m/px. PNG w artifacts/research-bialystok-dojlidy-stoczni-s25/, środki w manifeście, każde okno 400 × 300 m, północ siatki u góry. grid.png pokazuje zbliżenie z punktami co 10 m, E od 783220, N od 589710 maleje w dół.
- Miejskie drogi_osie.geojson z lokalnego manifest.jsonl (10.11.2026) kończą się na 23,174022°E, poza kaflem. Nie potwierdzają organizacji ruchu. KartaView i Panoramax bez trafień w sprawdzonych oknach. M01–30 biegną ku SE, M31–35 uzupełniają węzeł zachodni, M36 południe. Brakuje przejazdu kamerą wzdłuż Stoczni i kierunku powrotnego.

## Osie i różnice do uwzględnienia

SOURCED po numerze way lub węzła i kadrze. Interpretacja pasów bez tagu lanes jest ESTIMATED. W oznaczeniach kierunek forward na DK19 prowadzi ku SE.

|Odcinek OSM|Obraz i decyzja dla generatora|
|---|---|
|210488456 od W, 50 km/h, brak lanes|wjazd, M01–05, M31–34. Jedna jezdnia, bazowo 1+1, na dojeździe z miasta prosto i dodatkowy prawoskręt. Osobno klin kreskowania, zatoka i pas skrętu. Belka ze strzałkami, boczny sygnalizator. Nie przedłużać dodatkowego pasa do szwu.|
|347897304 od W, asfalt, 50 km/h|wjazd. Wąska jezdnia 1+1 bez widocznego wydzielonego pasa skrętu, rozszerzenie przy świetle 2075991238. Przejście 5906211428 blisko szwu, 2951393791 ze światłami przy wlocie. Potokowa 197348500 dochodzi w 783234,18/589615,49, dirt według OSM. Nie asfaltować automatycznie. Przystanek 638 na żądanie, geometria zatoki UNVERIFIED.|
|349660708 od świateł do Gminnej, brak lanes i maxspeed|wjazd, zag, M06–21. Przejście sterowane 4318471418. Zatoka o jasnej nawierzchni za węzłem, poza pasem ruchu. Między wyspami 1+1 z odcinkami dodatkowych lewoskrętów i kreskowania. M08–10 metalowa bramownica. M13–15 lewoskręt na Zagórki, brak turn:lanes. Nie kopiować 50 z sąsiada bez sprawdzenia.|
|711382659 i 210286205|zag. Wlot Zagórki 783552,41/589423,58 i Kolonia Dojlidy 783570,78/589408,76 są przesunięte. Zebra 4751723671 na DK19, przejście 2951393784 na Kolonii. Zachować osobne łuki. Zatoki przy rejonie 627 i po przeciwnej stronie, M13, M18.|
|984078935, 50, lanes=2|gmin, M22–26. Gminna 268377091 przy 783775,79/589232,86, następnie azyl 783789,52/589221,39 i Liniowa 210218193 przy 783857,10/589164,04. Przejście 2951393781 bez świateł na Liniowej. Dwa przesunięte wloty, bez ronda.|
|1279979836 → 1279979837, 50|gmin, M27–30, M36. Trzy pasy. Do 783935,95/589094,14 układ 1+2 z lewym i prostym ku NW, potem 2+1 z prostym i prawym ku SE wg OSM. Na orto przy S widać też poszerzenie przystankowe. M29–30 z 2017 r. nie potwierdzają początku prawoskrętu. Zachować tagi przez szew, sprawdzić kontynuację na sąsiedzie. 617 ma wiatę, ławkę i kosz wg OSM.|

SOURCED [wjazd] trzy punkty przystankowe przy węźle 622, 618 i 2951393788. Zatoki odtwarzać po obrysie nawierzchni, nie z liczby punktów. Główne osie bez oneway i ronda w PBF. Na DK19 maxaxleload=11.5 t to nacisk osi, nie masa całkowita. **UNVERIFIED** B-16, B-18, B-20, pełna treść zapowiedzi B-5 i wyjątki. Brak tagu hgv nie rozstrzyga legalności. Brama 8947015287 z maxheight=1.5 i maxwidth=3 leży przy 784957,99/589099,51, daleko od placu. Nie przenosić ograniczeń. Zaobserwowane różnice dotyczą przede wszystkim braków opisu pasów i zjazdów. Nie stwierdzono podstaw do przesuwania całej osi względem orto.

## Fikcyjne zlecenia

SOURCED [197347294](https://www.openstreetmap.org/way/197347294), wjazd i grid. Punkt karty 783317/589693 leży wewnątrz obrysu przemysłowego. Nie jest bramą. Od NW ku SE widać kolejno trzy niezależne place.

|Nazwa robocza|Połączenie z DK19 i obsługa|
|---|---|
|Skład Trzy Dachy|280926068 od 783293,73/589636,09 do 783319,95/589670,16. Preferowany do dalszych prób. Na NE od jezdni jasny plac, długie stosy przy krawędzi, boczna alejka 1504105386 łączy się przy 783312,46/589656,80. Punkt próby rozładunku ESTIMATED 783334/589659. Sprawdzić najpierw prawoskręt z kierunku SE bez przecinania osi.|
|Serwis Pod Lasem|280926061 od 783266,27/589658,36. Rzędy zaparkowanych samochodów, mało miejsca na obrót. Tylko kandydat dla dostawczaka.|
|Hala Jasna|280926062 od 783225,41/589690,57. Jasny dwuspadowy dach, plac przed halą, konflikt z rejonem przystanków. Zweryfikować dostęp przed wyznaczeniem postoju.|

ESTIMATED [grid] pierwszy wybór ma około 10 m utwardzonego przekroju na linii działki, pomiar między pikselami około (468,347) i (515,382) przy 6 px/m. To nie jest pomiar światła otwartej bramy. UNVERIFIED promień, cofanie, uprawnienie do wjazdu i przejazd zestawu. Brak pewnych krawędzi łuku pod pojazdami. Przed aktywacją zmierzyć obwiednię ciągnika z naczepą przez chodnik, między składem a zaparkowanymi pojazdami i na wyjeździe. Nie prowadzić przez sąsiedni parking.

## Wygląd i kamery

SOURCED C01, M31. Gniazdo na ażurowym słupie przy zachodnim dojeździe, za siatką żywopłot i beżowy dom z poddaszem. M14–17 jasna zieleń i biel usług, M22–24 ciemne strome dachy przy łąkach. M08, M20–21 gęste iglaste przy ogrodzeniach, M25–30 nieregularny szpaler wysokich liściastych i trawa przy chodniku. Gatunki UNVERIFIED. M06–07 ciepłe punkty światła na wygiętych ramionach, M13 i M29 czerwone wiaty. Nie powtarzać hal na otwartym odcinku. Usunąć realne logotypy i treści reklam.

Kamery ESTIMATED na osiach OSM, stopnie zgodnie z ruchem wskazówek zegara od północy siatki. Wysokość z NMT po imporcie.

|E|N|°|Kontrola|
|---:|---:|---:|---|
|783115|589527,51|53|szew W Stoczni, przejście i przystanek|
|783234,18|589615,49|53|wylot na sygnalizację|
|783115|589778,49|128|szew W DK19, gniazdo|
|783236,27|589682,01|128|strzałki i sygnalizacja|
|783293,73|589636,09|39|wjazd na skład|
|783509,09|589460,15|130|Zagórki i azyl|
|783775,79|589232,86|131|Gminna i Liniowa|
|783980,97|589055|311|szew S, kierunek NW|

Na N sprawdzić Stawową 208417004 i drogi gruntowe, na E m.in. Kuriany 197348480 oraz Stawową 347168580. Wszystkie współrzędne w szwy.csv. To kontrola danych przed budową. Brak odbioru przejazdu i VQA Unity.
