# B-057 · Obróbka i dojście do bram hali przy Kuronia

Status do odbioru po eksporcie Dojlid. Rozwinięcie ADR 0196 i 0242 oraz recenzji s20-0196.

Na fotografii P11-094 obie bramy mają ciemną ramę z trzech stron i poziome podziały skrzydła. Odczyt w kolumnie każdej bramy na kopii 960 × 540 px daje 37,2% i 36,8% wysokości ściany. Perspektywa i widoczność podstawy ograniczają dokładność. Pozostawiono nominalne 5,9 × 6,6 m z ADR 0242 (`WORKING_VALUE`). Zastosowano istniejące materiały `dock_door` z lamelami i `hall_flashing` w LOD0 i LOD1. Szerokość obróbki ościeży wynosi 0,14 m, a wysokość obróbki nadproża 0,16 m (`WORKING_VALUE`). Blacha leży na zewnętrznym obrysie otworu i zachowuje jego światło.

Zaakceptowany otwór z ADR 0196 wyznacza początek betonowego pasa o głębokości 2,4 m (`WORKING_VALUE`). Jego wewnętrzna krawędź leży na rzędnej progu z ADR 0242, z gęstszym próbkowaniem NMT w świetle wykończonej bramy. Wierzch wygasza różnicę między poziomym progiem a spadkiem terenu. Naddatek na interpolację NMT wynosi do 0,08 m w środku i 0,035 m na końcu (`WORKING_VALUE`). Beton wykorzystuje istniejący materiał `yard_concrete`, a jego wierzch trafia też do kolizji betonowej. Pas pozostaje przy hali, przed widoczną na zdjęciu zielenią. Wymiary pasa i możliwość dojazdu dalej pozostają `UNVERIFIED` do pomiaru terenowego. Symulowane spadki osi pasa wynoszą −29,5% i −26,4%.

`finish` jest opcjonalnym polem bramy w `wall_gates`. Dane autora przechodzą z przypiętego otworu do obu LOD-ów obróbki i do wspólnego pasa betonu. Gdy przypięcie zostanie utracone, ostrzeżenie z B-061 zachowuje identyfikator bramy, a jej obróbka i beton nie powstają. Przypadki bez `finish` nadal korzystają z wcześniejszej geometrii.

Zdjęcie P11-094, Rakoon, 2023-09-03, CC0. [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:20230903_135016_September_2023_in_Bia%C5%82ystok.jpg)
