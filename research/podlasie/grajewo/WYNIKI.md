# Grajewo | Etap 2. Centrum i przemysł

Przed zadaniem w tym katalogu nie było zestawu. Po badaniu jest 20 zdjęć z 20 wpisami atrybucji, mapa, 9 wariantów zabudowy i 3 przemysłowe cele dostaw. Priorytet dla pierwszego kafla ma ciąg od DW665 przez dwa ronda do zakładu płyt i mleczarni. Łączy przejazd przez miasto z manewrami na terenach przemysłowych.

![Sieć drogowa Grajewa](mapa.png)

## Sieć do symulacji

- DK65 od Ełku prowadzi Ełcką, Wojska Polskiego i Białostocką w kierunku Białegostoku. DW665 od Szczuczyna prowadzi Piłsudskiego i dalej Kopernika ku Augustowowi. Skrzyżowanie z DK65 jest punktem orientacyjnym centrum. [GDDKiA potwierdza zmianę z DK61 i zakres rozbudowy Ełckiej](https://www.gov.pl/web/gddkia-bialystok/jest-zgoda-na-rozbudowe-dk65-w-grajewie). Zgoda na roboty nie potwierdza ukończenia nowych skrzyżowań.
- W badanym prostokącie brak ciągłej obwodnicy obu osi. Dla ruchu dalekiego od strony Szczuczyna ku Ełkowi uwzględnić S61 poza kaflem. Nie kierować całego dawnego tranzytu DK61 przez rynek. Natężenie i udział ciężarówek UNVERIFIED.
- Z DW665 skręcić w Braci Świackich do [ronda 1 Pułku Piechoty Legionów](https://www.openstreetmap.org/way/173859658). Wyjazdy na Przemysłową oraz Wiórową. Dalej [rondo Wiórowa–Robotnicza](https://www.openstreetmap.org/way/173864022). Robotnicza łączy się z Elewatorską. Zachować przecięcia kolejowe, np. [przejazd](https://www.openstreetmap.org/node/1846193889) w rejonie Elewatorskiej wymaga sprawdzenia geometrii przed importem. Brak potwierdzenia wiaduktu na tym dojeździe.
- OSM maxweight=12 t na drogach mieszkalnych. Identyfikatory way dla Krasickiego 173859475, ks. Aleksandra Pęzy 173859478, Wesołej 174000174, Wyzwolenia 173859479, 1513976348 i 1513976349. Blokować skróty powyżej limitu tylko na tych odcinkach. Brak wartości maxheight i hgv w próbce nie potwierdza skrajni ani dopuszczenia ruchu. Dane służą wyłącznie symulacji.

## Zlecenia i place

Nazwy w źródłach służą identyfikacji. W grze stosować fikcyjne szyldy. Ładunki i układ ramp to propozycje WORKING_VALUE. Adres zakładu nie przesądza o miejscu wjazdu.

| Cel | Adres i źródło | Proponowany manewr |
|---|---|---|
| Płyty drewnopochodne | [Wiórowa 1](https://www.woodeco.eu/contact), OSM way 173864012 | Rozładunek drewna na placu, odbiór płyt bokiem naczepy pod wiatą |
| Mleczarnia | [Elewatorska 13](https://mlekpol.com.pl/index.php/kontakt/zaklady/), OSM way 1162758550 | Oddzielić stanowisko cysterny od cofania chłodni do doku |
| Wytwórnia pasz | [Elewatorska 5, wykaz WIOŚ](https://www.wios.bialystok.wios.gov.pl/sites/default/files/2025-08/IPPC_30_06_2025.pdf#page=23) | Wyładunek ziarna do kosza, odbiór paszy |
| Zaplecze przewoźnika | [Elewatorska 6A, obiekt biurowy](https://pksnova.pl/wp-content/uploads/2026/03/Zalacznik-nr-1-do-Zapytania-nr-3-2026.pdf#page=3) | Dostawa części, warsztat i plac UNVERIFIED |
| Paliwo | Kopernika 26, [OSM](https://www.openstreetmap.org/way/213918659) | Dostawa paliwa. Przejazd zestawu i postój TIR UNVERIFIED |

## Referencje i generator

![Przegląd zdjęć, numery odpowiadają nazwom JPG](kadry.png)

Autorzy i warunki każdego kadru w attribution.csv. Dla 20 i 81 Commons przypisuje autorstwo na podstawie historii. Kadry archiwalne służą do oceny brył i materiałów. Nie kopiować reklam ani odtwarzać bieżącej organizacji ruchu ze zdjęć. W centrum zestawić słupki i przejścia z 76–78 z wyspą malowaną z 27 i 80. Zachować kontrast zwartej pierzei z otwartą zielenią 24–25. Dla kolei wykorzystać 33 i 85, dla sylwety przemysłu 65. Kościół 108 traktować jako indywidualną dominantę.

Tabela typologia.csv rozwija klasy z docs/WORLD_GENERATION.md. Wszystkie height_m to WORKING_VALUE dla bryły do okapu lub attyki. Kolory, detale, kondygnacje usług i dachy poza blokiem to WORKING_VALUE. Pierwszeństwo mają pomiary konkretnego budynku. W próbce OSM pary building i building:levels obejmują 86 domów parterowych i 98 dwukondygnacyjnych bez tagu dachu i wysokości, 15 pięciokondygnacyjnych bloków z roof:shape=flat oraz 20 magazynów, 15 obiektów przemysłowych i 261 gospodarczych jednokondygnacyjnych bez tagu dachu i wysokości. To liczebności kombinacji tagów, nie proporcje dla całego miasta.

## Dowody i ograniczenia

Dane © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. Pobranie 14.12.2026 przez API /api/0.6/map.json, bbox 22.415,53.616,22.515,53.676 w siatce 4 × 4. Deduplikacja po typie i ID. API zwraca też końce dróg poza ramką. Mapa przycięta do wycinka, północ u góry. Zdjęcia z [Commons](https://commons.wikimedia.org/wiki/Category:Grajewo) pobrane przez strony plików i miniatury po ograniczeniu API. Sprawdzono dekodowanie JPG, obejrzano arkusz i mapę.

Brakuje osobnych zdjęć rond, wiaduktów, baz, stacji i parkingów TIR, ramp oraz jednoznacznych zbliżeń bloków i domów. Bez pomiarów ortofoto, Unity, build_world i renderów przed/po. Cztery zestawy testów GIS po zmianie dały 77/77 w 151,06 s, bez pomiaru bazowego. Log testy.txt w artifacts/research-podlasie-grajewo-s25.

Lider powinien przed budową kafla sprawdzić w ortofoto GUGiK wjazdy Wiórowa 1 i Elewatorska 5/13, promienie skrętu i położenie doków, następnie zapisać zweryfikowane odstępstwa jako authored_overrides.
