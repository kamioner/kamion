# research-regiony-s25 · 12.12.2026

**Wynik częściowy.** W zakresie było 199 plików region.yaml. Wyłączono 13 bialystok-* i istniejące dw676-suprasl-01, -02 oraz -03. Przed badaniem pozostałe 183 regiony nie miały kart. Po badaniu mają 183 README, 183 manifesty i 183 mapy porównawcze.

[Galeria lokalna z filtrem braków](galeria.html) wymaga dostępu do Data/raw/refs/refs-*/. Kliknięcie zdjęcia otwiera źródło. Mapy kontrola.jpg są w tych samych katalogach co zdjęcia. Arkusze sheet0–5.jpg i edge.jpg można obejrzeć bez archiwum danych.

## Pokrycie i decyzje

- 2745 wpisów po 15 w każdym manifeście. Otworzono programowo wszystkie pliki i sprawdzono SHA-256. W obrębie każdego kafla jest 15 różnych sum. Łącznie 1974 unikatowe pliki, gdyż sąsiednie regiony korzystają też z tych samych ujęć kontekstowych.
- 1702 wpisy z pozycją w granicach kafla i 1043 spoza granic. 99 kafli ma 15 lokalnych zdjęć, 46 ma od 1 do 14, a 38 nie ma żadnego lokalnego zdjęcia. Brak zdjęć w próbie nie przesądza o braku pokrycia w serwisach. Pozycja z metadanych nie potwierdza kierunku ani tematu. Selekcja przestrzenna uwzględnia też detale, roślinność i wnętrza. Obejrzano próbkę 36 zdjęć, bez oceny wszystkich ujęć. Nie przenosić znaków firmowych do gry.
- 127 regionów ma obrys potencjalnego celu, 37 ma lokalną parę obiekt–brama. Odległość do geometrii obrysu przyciętej granicą kafla do 40 m jest WORKING_VALUE. Bliskość nie dowodzi połączenia. W pozostałych 146 kartach pokazano przykład poza kaflem. Ładunki są propozycjami do gry.
- **Dla lidera** — w galerii wybrać „Bez zdjęć lokalnych”, zacząć od luk DK65 i DW670. Potem uzupełnić 46 niepełnych kompletów, sprawdzić wjazdy zestawu i aktualność organizacji ruchu przy robotach S19. Nie traktować kart jako potwierdzenia gotowości do budowy tras.

## Metoda i granice porównania

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf. Przycięto 15 912 rekordów do prostokątów EPSG:2180. Tabela grupuje odcinki według tagów, sumuje długości osi osobno dla obu jezdni. Kreska oznacza brak tagu. Pasy według lanes, maxspeed według surowego tagu. Węzły liczone po wspólnych współrzędnych bez analizy relacji zakazów skrętu. Rondo lub most może być podzielone na kilka rekordów. Listy pokazują do 6 przykładów skrzyżowań i do 10 obiektów na kategorię. Filtr OSM nie obejmuje wszystkich klas dróg, zależności czasowych ani całej sygnalizacji. Zero oznacza brak w wyciągu.

Źródło ortofotomap — [Główny Urząd Geodezji i Kartografii](https://www.geoportal.gov.pl/). 71 lokalnych rastrów i 112 odpowiedzi WMS, w tym 6 z warstwy StandardResolution. Daty nalotów UNVERIFIED. Na 179 kaflach próbkowano przekroje co 40 m od 12. metra linii, pomijając granice i krótkie fragmenty. Dla każdej strony w odległości 2–10 m szukano największej różnicy jasności na odcinku 2 m, po uśrednieniu wzdłuż drogi na 11 pozycjach. Progi WORKING_VALUE — kontrast ≥20/255 po obu stronach, asymetria ≥5 m różnicy odległości. Nie jest to pomiar szerokości ani błędu OSM. Wybrano przekrój o najwyższym słabszym kontraście z preferencją asymetrycznych. W 4 narożnikach oceniono fragment bez profilu.

Obejrzano po jednym kadrze 160 × 160 m na kafel. Na arkuszach różowe punkty pokazują wybraną linię OSM, czarne pola otoczenie poza kaflem. Opis rozbieżności dotyczy kadru, nie całej sieci. Ortofoto nie weryfikuje prawnych ograniczeń ani liczby pasów pod koronami drzew. Pełne mapy kontrola.jpg pokazują osie od tertiary wzwyż, łącznice i roboty, bramy, przejazdy i pozycje lokalnych zdjęć.

## Źródła i dowody

1505 wpisów Wikimedia Commons z licencją na stronie pliku, 1178 [KartaView](https://kartaview.org/landing/open-imagery), 54 z lokalnego archiwum Mapillary oraz 8 Panoramax. Użyto publicznych metadanych i archiwum projektu. Atrybucję oraz linki do warunków podano w każdym CSV. To materiał referencyjny. Zdjęcia i rastry pozostają poza Git. Pliki pośrednie wyszukiwania i roads.json pozostają lokalnie. Skrypty dokumentują pozyskanie i analizę. Weryfikacja gotowych danych nie wymaga ponownego pobrania.

[77 testów przeszło](testy.txt) — test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge. [Kontrola manifestów](kontrola.txt). Bez zmian w grze, bez Unity, build_world i renderów High clear/overcast. Nie kopiowano raportu poza dozwolony worktree.

## Lista regionów

W kolumnie „Brama” podano lokalną parę według kryterium odległości. Pozostałe zdjęcia do 15 są kontekstowe.

|Region|Zdjęcia lokalne|Brakuje|Obrysy celów|Brama|
|---|---:|---:|---:|---|
|[dk19-sokolka-01](../../research/refs-dk19-sokolka-01/README.md)|15|0|9|tak|
|[dk19-sokolka-02](../../research/refs-dk19-sokolka-02/README.md)|15|0|12|—|
|[dk19-sokolka-03](../../research/refs-dk19-sokolka-03/README.md)|15|0|6|tak|
|[dk19-sokolka-04](../../research/refs-dk19-sokolka-04/README.md)|15|0|4|—|
|[dk19-sokolka-05](../../research/refs-dk19-sokolka-05/README.md)|9|6|4|—|
|[dk19-sokolka-06](../../research/refs-dk19-sokolka-06/README.md)|15|0|1|—|
|[dk19-sokolka-07](../../research/refs-dk19-sokolka-07/README.md)|15|0|4|—|
|[dk19-sokolka-08](../../research/refs-dk19-sokolka-08/README.md)|15|0|0|—|
|[dk19-sokolka-09](../../research/refs-dk19-sokolka-09/README.md)|15|0|5|—|
|[dk19-sokolka-10](../../research/refs-dk19-sokolka-10/README.md)|9|6|0|—|
|[dk19-sokolka-11](../../research/refs-dk19-sokolka-11/README.md)|15|0|0|—|
|[dk19-sokolka-12](../../research/refs-dk19-sokolka-12/README.md)|9|6|0|—|
|[dk19-sokolka-13](../../research/refs-dk19-sokolka-13/README.md)|15|0|1|—|
|[dk19-sokolka-14](../../research/refs-dk19-sokolka-14/README.md)|15|0|0|—|
|[dk19-sokolka-15](../../research/refs-dk19-sokolka-15/README.md)|12|3|5|—|
|[dk19-sokolka-16](../../research/refs-dk19-sokolka-16/README.md)|15|0|16|—|
|[dk19-sokolka-17](../../research/refs-dk19-sokolka-17/README.md)|15|0|11|—|
|[dk19-sokolka-18](../../research/refs-dk19-sokolka-18/README.md)|15|0|0|—|
|[dk19-sokolka-19](../../research/refs-dk19-sokolka-19/README.md)|15|0|15|—|
|[dk19-sokolka-20](../../research/refs-dk19-sokolka-20/README.md)|3|12|3|—|
|[dk19-sokolka-21](../../research/refs-dk19-sokolka-21/README.md)|15|0|103|tak|
|[dk65-01](../../research/refs-dk65-01/README.md)|15|0|10|tak|
|[dk65-02](../../research/refs-dk65-02/README.md)|5|10|0|—|
|[dk65-03](../../research/refs-dk65-03/README.md)|3|12|1|—|
|[dk65-04](../../research/refs-dk65-04/README.md)|7|8|20|tak|
|[dk65-05](../../research/refs-dk65-05/README.md)|1|14|2|—|
|[dk65-06](../../research/refs-dk65-06/README.md)|15|0|4|tak|
|[dk65-07](../../research/refs-dk65-07/README.md)|6|9|0|—|
|[dk65-08](../../research/refs-dk65-08/README.md)|0|15|0|—|
|[dk65-09](../../research/refs-dk65-09/README.md)|4|11|0|—|
|[dk65-10](../../research/refs-dk65-10/README.md)|0|15|0|—|
|[dk65-11](../../research/refs-dk65-11/README.md)|0|15|1|—|
|[dk65-grajewo-01](../../research/refs-dk65-grajewo-01/README.md)|0|15|0|—|
|[dk65-grajewo-02](../../research/refs-dk65-grajewo-02/README.md)|1|14|6|—|
|[dk65-grajewo-03](../../research/refs-dk65-grajewo-03/README.md)|2|13|5|—|
|[dk65-grajewo-04](../../research/refs-dk65-grajewo-04/README.md)|5|10|8|—|
|[dk65-grajewo-05](../../research/refs-dk65-grajewo-05/README.md)|4|11|0|—|
|[dk65-grajewo-06](../../research/refs-dk65-grajewo-06/README.md)|0|15|0|—|
|[dk65-grajewo-07](../../research/refs-dk65-grajewo-07/README.md)|15|0|1|tak|
|[dk65-grajewo-08](../../research/refs-dk65-grajewo-08/README.md)|1|14|0|—|
|[dk65-grajewo-09](../../research/refs-dk65-grajewo-09/README.md)|15|0|0|—|
|[dk65-grajewo-10](../../research/refs-dk65-grajewo-10/README.md)|0|15|0|—|
|[dk65-grajewo-11](../../research/refs-dk65-grajewo-11/README.md)|0|15|0|—|
|[dk65-grajewo-12](../../research/refs-dk65-grajewo-12/README.md)|0|15|0|—|
|[dk65-grajewo-13](../../research/refs-dk65-grajewo-13/README.md)|15|0|0|—|
|[dk65-grajewo-14](../../research/refs-dk65-grajewo-14/README.md)|15|0|3|—|
|[dk65-grajewo-15](../../research/refs-dk65-grajewo-15/README.md)|0|15|3|—|
|[dk65-grajewo-16](../../research/refs-dk65-grajewo-16/README.md)|0|15|0|—|
|[dk65-grajewo-17](../../research/refs-dk65-grajewo-17/README.md)|0|15|0|—|
|[dk65-grajewo-18](../../research/refs-dk65-grajewo-18/README.md)|0|15|2|—|
|[dk65-grajewo-19](../../research/refs-dk65-grajewo-19/README.md)|13|2|7|—|
|[dk65-grajewo-20](../../research/refs-dk65-grajewo-20/README.md)|0|15|2|—|
|[dk65-grajewo-21](../../research/refs-dk65-grajewo-21/README.md)|1|14|15|tak|
|[dk65-grajewo-22](../../research/refs-dk65-grajewo-22/README.md)|0|15|10|—|
|[dk65-grajewo-23](../../research/refs-dk65-grajewo-23/README.md)|15|0|22|tak|
|[dk65-monki-01](../../research/refs-dk65-monki-01/README.md)|0|15|0|—|
|[dk65-monki-02](../../research/refs-dk65-monki-02/README.md)|0|15|0|—|
|[dk65-monki-03](../../research/refs-dk65-monki-03/README.md)|0|15|0|—|
|[dk65-monki-04](../../research/refs-dk65-monki-04/README.md)|2|13|8|—|
|[dk65-monki-05](../../research/refs-dk65-monki-05/README.md)|4|11|3|—|
|[dk65-monki-06](../../research/refs-dk65-monki-06/README.md)|2|13|2|—|
|[dk65-monki-07](../../research/refs-dk65-monki-07/README.md)|5|10|17|tak|
|[dk8-korycin-01](../../research/refs-dk8-korycin-01/README.md)|15|0|4|tak|
|[dk8-korycin-02](../../research/refs-dk8-korycin-02/README.md)|15|0|0|—|
|[dk8-korycin-03](../../research/refs-dk8-korycin-03/README.md)|15|0|0|—|
|[dk8-korycin-04](../../research/refs-dk8-korycin-04/README.md)|15|0|4|—|
|[dk8-korycin-05](../../research/refs-dk8-korycin-05/README.md)|15|0|0|—|
|[dk8-korycin-06](../../research/refs-dk8-korycin-06/README.md)|15|0|0|—|
|[dk8-korycin-07](../../research/refs-dk8-korycin-07/README.md)|15|0|0|—|
|[dk8-korycin-08](../../research/refs-dk8-korycin-08/README.md)|15|0|0|—|
|[dk8-korycin-09](../../research/refs-dk8-korycin-09/README.md)|15|0|0|—|
|[dk8-korycin-10](../../research/refs-dk8-korycin-10/README.md)|15|0|1|—|
|[dk8-korycin-11](../../research/refs-dk8-korycin-11/README.md)|15|0|1|—|
|[dk8-korycin-12](../../research/refs-dk8-korycin-12/README.md)|15|0|1|—|
|[dk8-korycin-13](../../research/refs-dk8-korycin-13/README.md)|15|0|1|—|
|[dk8-korycin-14](../../research/refs-dk8-korycin-14/README.md)|15|0|1|—|
|[dk8-korycin-15](../../research/refs-dk8-korycin-15/README.md)|15|0|4|—|
|[dk8-korycin-16](../../research/refs-dk8-korycin-16/README.md)|15|0|11|—|
|[dk8-korycin-17](../../research/refs-dk8-korycin-17/README.md)|15|0|7|—|
|[dk8-korycin-18](../../research/refs-dk8-korycin-18/README.md)|15|0|8|—|
|[dk8-s8-jeroniki](../../research/refs-dk8-s8-jeroniki/README.md)|15|0|15|—|
|[dk8-wasilkow-01](../../research/refs-dk8-wasilkow-01/README.md)|15|0|2|tak|
|[dk8-wasilkow-02](../../research/refs-dk8-wasilkow-02/README.md)|15|0|7|tak|
|[dk8-wasilkow-03](../../research/refs-dk8-wasilkow-03/README.md)|15|0|3|—|
|[dw669-bacieczki](../../research/refs-dw669-bacieczki/README.md)|15|0|30|tak|
|[dw669-paderewskiego](../../research/refs-dw669-paderewskiego/README.md)|15|0|17|tak|
|[dw669-starosielce](../../research/refs-dw669-starosielce/README.md)|15|0|15|tak|
|[dw669-wiadukt](../../research/refs-dw669-wiadukt/README.md)|15|0|50|tak|
|[dw670-01](../../research/refs-dw670-01/README.md)|0|15|0|—|
|[dw670-02](../../research/refs-dw670-02/README.md)|15|0|6|tak|
|[dw670-03](../../research/refs-dw670-03/README.md)|0|15|1|—|
|[dw670-04](../../research/refs-dw670-04/README.md)|0|15|0|—|
|[dw670-05](../../research/refs-dw670-05/README.md)|0|15|1|—|
|[dw670-06](../../research/refs-dw670-06/README.md)|0|15|7|—|
|[dw670-07](../../research/refs-dw670-07/README.md)|0|15|1|—|
|[dw670-08](../../research/refs-dw670-08/README.md)|2|13|3|—|
|[dw670-09](../../research/refs-dw670-09/README.md)|1|14|9|—|
|[dw670-10](../../research/refs-dw670-10/README.md)|1|14|1|—|
|[dw670-11](../../research/refs-dw670-11/README.md)|1|14|7|—|
|[dw670-12](../../research/refs-dw670-12/README.md)|0|15|30|—|
|[dw670-13](../../research/refs-dw670-13/README.md)|0|15|3|—|
|[dw670-14](../../research/refs-dw670-14/README.md)|15|0|13|—|
|[dw670-15](../../research/refs-dw670-15/README.md)|2|13|4|—|
|[dw670-16](../../research/refs-dw670-16/README.md)|0|15|0|—|
|[dw670-17](../../research/refs-dw670-17/README.md)|4|11|0|—|
|[dw670-18](../../research/refs-dw670-18/README.md)|10|5|0|—|
|[dw670-19](../../research/refs-dw670-19/README.md)|0|15|0|—|
|[dw670-20](../../research/refs-dw670-20/README.md)|15|0|7|—|
|[dw670-21](../../research/refs-dw670-21/README.md)|15|0|0|—|
|[dw671-jasionowka-01](../../research/refs-dw671-jasionowka-01/README.md)|3|12|1|—|
|[dw671-jezewo-01](../../research/refs-dw671-jezewo-01/README.md)|3|12|13|—|
|[dw671-jezewo-02](../../research/refs-dw671-jezewo-02/README.md)|2|13|13|—|
|[dw671-jezewo-03](../../research/refs-dw671-jezewo-03/README.md)|0|15|6|tak|
|[dw671-tykocin-01](../../research/refs-dw671-tykocin-01/README.md)|8|7|1|—|
|[dw671-tykocin-02](../../research/refs-dw671-tykocin-02/README.md)|14|1|4|tak|
|[dw671-tykocin-03](../../research/refs-dw671-tykocin-03/README.md)|15|0|0|—|
|[dw671-tykocin-04](../../research/refs-dw671-tykocin-04/README.md)|0|15|2|—|
|[dw671-tykocin-05](../../research/refs-dw671-tykocin-05/README.md)|0|15|1|—|
|[dw671-tykocin-06](../../research/refs-dw671-tykocin-06/README.md)|0|15|0|—|
|[dw671-tykocin-07](../../research/refs-dw671-tykocin-07/README.md)|0|15|1|—|
|[dw671-tykocin-08](../../research/refs-dw671-tykocin-08/README.md)|3|12|0|—|
|[dw671-tykocin-09](../../research/refs-dw671-tykocin-09/README.md)|1|14|1|—|
|[dw676-suprasl-04](../../research/refs-dw676-suprasl-04/README.md)|15|0|2|tak|
|[dw676-suprasl-05](../../research/refs-dw676-suprasl-05/README.md)|15|0|2|—|
|[dw676-suprasl-06](../../research/refs-dw676-suprasl-06/README.md)|0|15|0|—|
|[dw676-suprasl-07](../../research/refs-dw676-suprasl-07/README.md)|15|0|2|tak|
|[dw676-suprasl-08](../../research/refs-dw676-suprasl-08/README.md)|15|0|1|tak|
|[dw678-01](../../research/refs-dw678-01/README.md)|12|3|8|tak|
|[dw678-02](../../research/refs-dw678-02/README.md)|2|13|5|tak|
|[dw678-03](../../research/refs-dw678-03/README.md)|3|12|14|tak|
|[dw678-04](../../research/refs-dw678-04/README.md)|0|15|0|—|
|[dw678-05](../../research/refs-dw678-05/README.md)|0|15|2|—|
|[dw678-06](../../research/refs-dw678-06/README.md)|0|15|16|tak|
|[dw678-07](../../research/refs-dw678-07/README.md)|15|0|11|tak|
|[dw678-08](../../research/refs-dw678-08/README.md)|0|15|1|—|
|[dw678-09](../../research/refs-dw678-09/README.md)|2|13|7|tak|
|[dw678-10](../../research/refs-dw678-10/README.md)|0|15|4|tak|
|[dw678-11](../../research/refs-dw678-11/README.md)|15|0|0|—|
|[dw678-12](../../research/refs-dw678-12/README.md)|2|13|0|—|
|[dw678-13](../../research/refs-dw678-13/README.md)|12|3|2|—|
|[knyszyn](../../research/refs-knyszyn/README.md)|15|0|2|—|
|[knyszyn-s](../../research/refs-knyszyn-s/README.md)|4|11|1|—|
|[knyszyn-w](../../research/refs-knyszyn-w/README.md)|10|5|1|—|
|[monki](../../research/refs-monki/README.md)|15|0|49|tak|
|[monki-e](../../research/refs-monki-e/README.md)|15|0|5|tak|
|[s19-krynice-01](../../research/refs-s19-krynice-01/README.md)|15|0|4|—|
|[s19-krynice-02](../../research/refs-s19-krynice-02/README.md)|2|13|4|—|
|[s8-01](../../research/refs-s8-01/README.md)|15|0|37|tak|
|[s8-02](../../research/refs-s8-02/README.md)|15|0|8|—|
|[s8-03](../../research/refs-s8-03/README.md)|15|0|11|—|
|[s8-04](../../research/refs-s8-04/README.md)|15|0|8|tak|
|[s8-05](../../research/refs-s8-05/README.md)|15|0|4|—|
|[s8-06](../../research/refs-s8-06/README.md)|15|0|5|—|
|[s8-07](../../research/refs-s8-07/README.md)|15|0|10|—|
|[s8-08](../../research/refs-s8-08/README.md)|15|0|8|—|
|[s8-09](../../research/refs-s8-09/README.md)|15|0|13|—|
|[s8-10](../../research/refs-s8-10/README.md)|15|0|4|—|
|[s8-11](../../research/refs-s8-11/README.md)|15|0|14|tak|
|[s8-12](../../research/refs-s8-12/README.md)|15|0|9|tak|
|[s8-zambrow-01](../../research/refs-s8-zambrow-01/README.md)|15|0|5|—|
|[s8-zambrow-02](../../research/refs-s8-zambrow-02/README.md)|15|0|2|—|
|[s8-zambrow-03](../../research/refs-s8-zambrow-03/README.md)|15|0|12|—|
|[s8-zambrow-04](../../research/refs-s8-zambrow-04/README.md)|15|0|3|—|
|[s8-zambrow-05](../../research/refs-s8-zambrow-05/README.md)|15|0|0|—|
|[s8-zambrow-06](../../research/refs-s8-zambrow-06/README.md)|15|0|1|—|
|[s8-zambrow-07](../../research/refs-s8-zambrow-07/README.md)|15|0|0|—|
|[s8-zambrow-08](../../research/refs-s8-zambrow-08/README.md)|15|0|0|—|
|[s8-zambrow-09](../../research/refs-s8-zambrow-09/README.md)|15|0|3|—|
|[s8-zambrow-10](../../research/refs-s8-zambrow-10/README.md)|15|0|0|—|
|[s8-zambrow-11](../../research/refs-s8-zambrow-11/README.md)|15|0|0|—|
|[s8-zambrow-12](../../research/refs-s8-zambrow-12/README.md)|15|0|2|—|
|[s8-zambrow-13](../../research/refs-s8-zambrow-13/README.md)|15|0|3|—|
|[s8-zambrow-14](../../research/refs-s8-zambrow-14/README.md)|15|0|4|—|
|[s8-zambrow-15](../../research/refs-s8-zambrow-15/README.md)|15|0|0|—|
|[s8-zambrow-16](../../research/refs-s8-zambrow-16/README.md)|15|0|0|—|
|[s8-zambrow-17](../../research/refs-s8-zambrow-17/README.md)|5|10|0|—|
|[s8-zambrow-18](../../research/refs-s8-zambrow-18/README.md)|15|0|0|—|
|[s8-zambrow-19](../../research/refs-s8-zambrow-19/README.md)|15|0|0|—|
|[s8-zambrow-20](../../research/refs-s8-zambrow-20/README.md)|15|0|2|—|
|[s8-zambrow-21](../../research/refs-s8-zambrow-21/README.md)|15|0|1|—|
|[s8-zambrow-22](../../research/refs-s8-zambrow-22/README.md)|15|0|2|—|
|[s8-zambrow-23](../../research/refs-s8-zambrow-23/README.md)|15|0|5|—|
|[tykocin](../../research/refs-tykocin/README.md)|15|0|6|tak|
