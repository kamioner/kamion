# Leńce • pole (−2, 2)

**Rekomendacja ESTIMATED — kafel kontekstowy do decyzji lidera.** Istnieje geometryczne połączenie S–E. Przejazd ciężarówki, nośność poboczy i legalność dostawy pozostają UNVERIFIED. Nie włączać trasy ani zlecenia na podstawie samego researchu.

## Źródła i odtworzenie

- SOURCED [P] © OpenStreetMap contributors, ODbL 1.0, [PBF Geofabrik](https://download.geofabrik.de/europe/poland/podlaskie-261108.osm.pbf), 08.11.2026. drogi.csv to wyciąg ODbL z tagami, WKT i przecięciami granicy. osm.py przez wgpy.cmd z katalogu repo. EPSG:2180 E/N [772875,599295,774923,601343] zgodnie z regions.py i kartą. Brak pliku ADR 0382 w gałęzi.
- SOURCED [A] [API OSM](https://api.openstreetmap.org/api/0.6/ways.json?ways=208195563,230856006,561597622,208279983,208704164,251692362,208555568,208555585), kontrola 11.12.2026. Tagi wszystkich ośmiu zgodne z P. Dla 251692362 v22 z 01.12 dodatkowo porównano [pełną geometrię](https://api.openstreetmap.org/api/0.6/way/251692362/full.json) po przycięciu. Odległość Hausdorffa 0,0054 m. Nie jest to miara dokładności terenowej.
- SOURCED [L01–L35] GUGiK, 35 okien 192 × 192 m jednej mozaiki WMS 4096², próbkowanie 0,5 m/px. Data nalotu UNVERIFIED. URL w manifest.csv, współrzędne środka, północ siatki u góry. Pobrać jako Data/raw/refs/refs-bialystok-bacieczki-lence/ortho, następnie uruchomić kadry.py przez wgpy.cmd. SHA256 14FCE9F0A6A2D3A04CF1537F7CEA8086F95D7C0552952E92F191A1733B62C42F. Oglądać arkusz kadry.png wierszami po pięć. Wyłącznie referencje. Zachodni pas ma inną tonację, szczególnie L32. Nie odtwarzać tej granicy materiałem terenu.
- SOURCED [M] lokalne bialystok-open-data, drogi_osie, sciezki_rowerowe i lasy po 0 przecięć. Wycinek drogi_osie zaczyna się na 23,147092°E poza polem. Nie wnioskować o braku infrastruktury.
- Brak zdjęć ulicznych. Panoramax w prostokącie i Commons w promieniu 1450 m od 53,1974 N 23,1023 E zwróciły puste listy, KartaView ograniczyło dostęp. Kadry lotnicze nie spełniają celu 30 niezależnych zdjęć.

## Drogi i różnice

SOURCED [P] 97 ways z highway, w tym 36 z karty (18 residential, 13 service, 5 unclassified), 38 track, 13 path, 9 construction i 1 proposed. Brak czynnych motorway–tertiary. Wśród 36 brak tagów liczby pasów, skrętów, rond i jednokierunkowości. Węzły nie potwierdzają sygnalizacji ani przejść. Zatoki, B-16, B-18, B-20, inne ograniczenia i relacje zakazów skrętu UNVERIFIED. Nie dodawać oznakowania z domysłu.

|Oś [P,A] i długość w polu|Porównanie z orto i zalecenie|
|---|---|
|251692362, 1642,3 m, dirt|L01–06 droga na skraju polany i pod koronami. Zachować łuk L02, nie prostować do linii lasu.|
|208555585, 575,6 m, compacted|L01,08,09 jasny przebieg między rozproszonymi dachami. Nie poszerzać na całą szerokość rozwidlenia.|
|208555568, 866,0 m, ground|L09–12 przy L10 kilka śladów wokół trójkąta. Pojedyncza oś nie oddaje powierzchni rozjazdu. ESTIMATED odtworzyć ślady bez dodatkowego ronda.|
|208704164, 1425,6 m, gravel|L31–33 i przegląd view.jpg. Na N 600252 oś E 773487 w lesie jest słabo widoczna. Nie potwierdzono szerokości ani ciągłości żwiru.|
|208195563, 542,9 m, asphalt, lane_markings=no → 230856006, 1010,2 m, compacted|L25–26,28–30 widoczny ciąg jasnej drogi. Granica materiałów przy 774153,47 / 599502,74 nieczytelna. Zachować podział P i nie malować osi.|
|S19 [P] 1551929488 i 1551929490|L35 środek okna odpowiednio 19 i 3 m od osi, widać zieleń bez dwóch jezdni. W P sześć fragmentów S19 łącznie z wiaduktami ma construction, lanes=2 i oneway=yes. Różnica czasowa ESTIMATED. Wyłączyć z ruchu, nie tworzyć skrzyżowania w poziomie.|

SOURCED [P] Na południu sprawdzić również E 773402 (1450213836), 773575 (881764145), 773885 (561597626). Ścieżka przy 774357 ma access=no. Na zachodzie nie ma przecięcia 36 osi. Wykluczyć skróty forestry 208838583, 406679072, 1568621018, 519590758. Przy L11 drogi 208555578 i 1470825405 mają destination. Bramy 2188410336 (773859,600996) i 3119165779 (773784,600895) potwierdzają foot i bicycle, dostęp HGV UNVERIFIED. Bród 7112599090 przy 774921,599425 poza kandydatem.

## Przejazd i miejsca zleceń

SOURCED [P] Połączenie końców osi 208195563 → 230856006 daje 1553,1 m. ESTIMATED najmniejszy promień okręgu przez trzy kolejne punkty połączonej polilinii wynosi 75,0 m przy 774713,600035. To przybliżenie krzywizny osi. Promień w bramie, szerokość użytkowa, obwiednia zestawu i graf gry UNVERIFIED.

- ESTIMATED „Skład Polana” [L23,26,P]. Od asfaltu na 774103,599484 w 208279983, następnie na zachód do jasnego poszerzenia przy ok. 773983,599535. Nie rozstrzygnięto, czy to czynny plac. Sprawdzić nawrotkę, grunt i prawo wjazdu.
- ESTIMATED „Zagroda nad Łąką” [L26–27,P]. Z 774095,599480 na południowy wschód w 561597622 do zabudowań koło 774333,599415. Odnoga nieutwardzona. Dwa zjazdy oddalone o 8,79 m między węzłami, zachować oba. Widoczne podwórze, dokładne połączenie z bramą UNVERIFIED. Nie zakładać wyjazdu przodem.

SOURCED [L08–12,22–27] Krótsze budynki rozdzielone ogrodami, dłuższe czerwone i szare dachy w głębi, na południu wąskie parcele. [L13–18,30] Zachować zwarte skraje lasu, przerwy w szpalerach i pojedyncze drzewa. Gatunki, kondygnacje, spadki dachów, kolory elewacji, oprawy, mała architektura i funkcje zakładów UNVERIFIED.

## Kamery ESTIMATED

E/N w metrach, azymut od północy siatki zgodnie z ruchem wskazówek zegara.

|E|N|°|Kontrola|
|---:|---:|---:|---|
|773657|599295|71|szew asfaltu z Bacieczkami Północ|
|773159|599295|16|szew żwiru|
|774086|599474|60|dwa zjazdy L26|
|774153|599503|72|zmiana nawierzchni|
|774923|600129|246|powrót ze wschodu|
|773639|600949|128|rozjazd L10|
|774923|601127|285|leśna oś z E|
|773173|601343|127|wjazd N 1150529199|

## Runda 2

**12.12.2026 • 0/30 zdjęć ulicznych w polu.** Wzmianka o braku zdjęć powyżej dotyczy pierwszej rundy. Wszystkie pięć nowych kadrów to porównania spoza pola. Nie potwierdzają wyglądu Leńc ani dostępu do posesji.

SOURCED [rejestr zapytań](../../artifacts/research2-bialystok-bacieczki-lence-s25/WYNIKI.md). Mapillary i Panoramax zwróciły puste listy. KartaView tym razem odpowiedziało poprawnie, także dla zjazdów L26. Wyszukiwanie nazw w serwisach Flickr i Openverse nie dało potwierdzonych ujęć lokalnych.

|SOURCED • obejrzane porównania|ESTIMATED • zastosowanie|
|---|---|
|R2-01 i R2-02, Nowe Aleksandrowo. Na obu zdjęciach lampy są na słupach z przewodami. Przy ogrodzeniach widać różne kolory kostki.|Warianty słupów i zjazdów dla zabudowy zwartej. Nie przenosić chodników na L25–30 bez potwierdzenia.|
|R2-03, Nowe Aleksandrowo. Gęste pionowe sztachety i murowane słupki zasłaniają podwórze.|Wzór przesłonięcia posesji. Szerokość i sposób otwierania bramy UNVERIFIED.|
|R2-04 i R2-05, Podleńce i widok ku Letnikom. Widać przerwy między domami, zieleń i pasy odsłoniętej gleby.|Dla L01–12 sprawdzić widok przez polanę. Zachować przerwy wynikające z orto. R2-04 przydatne do pobocza asfaltu, nie do materiału drogi gruntowej.|

Miniatury zmniejszono i zapisano jako PNG. Wyłącznie referencje. R2-01/02/04/05 © Krzysztof Kundzicz [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), R2-03 © Kedzio89r [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Linki do oryginałów w manifest.csv. E/N z GPS aparatu w metadanych Commons po transformacji do EPSG:2180, zaokrąglone do metra. Kierunki z nazw plików, odniesienie północy nieznane.

**Priorytet dogrywki** — od kamery 774086 / 599474 / 60° obejrzeć osobno obie strony drogi przy L26. Dla każdej odnogi potrzebne są widoki krawędzi zjazdu, znaków i miejsca do zawracania. Na północy od 773639 / 600949 / 128° sprawdzić rozjazd i obie bramy z [P]. Przejazd HGV i oba zlecenia pozostają UNVERIFIED.
