# Sokółka • centra i przemysł

![Plan z OSM](mapa.png)

© [współtwórcy OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL 1.0. Wyciąg podlaskie-261108.osm.pbf. Próba obejmuje węzły i drogi z pierwszym punktem wewnątrz 23.44–23.58 E i 53.365–53.455 N, bez relacji. Mapa pokazuje wycinek. Dane do symulacji, bez gwarancji kompletności zakazów.

## Przejazd

- DK19 od Białegostoku prowadzi Białostocką i Grodzieńską w stronę Kuźnicy. [GDDKiA](https://www.gov.pl/web/gddkia-bialystok/dwie-eski-polaczone-kolo-bialegostoku) potwierdza oddawanie trasy Kuźnica – Sokółka Północ etapami. Dla przedłużenia do Czarnej Białostockiej podaje wniosek ZRID. W tym wariancie świata zostawić tranzyt w mieście, pominąć proposed S19.
- DW673 od północnego zachodu przechodzi Mariańską do DK19. Dalej DW674 biegnie Mariańską przez rondo Ofiar Obławy Augustowskiej i wiadukt nad torami na Kryńską. [Wiadukt](https://www.openstreetmap.org/way/609309101) ma dwa pasy i maxweight:signed=no. Rondo Solidarności leży dalej na zachód przy kolei.
- Z Grodzieńskiej do strefy wschodniej preferować [Torową](https://www.openstreetmap.org/way/28252514) (hgv=designated). Wykluczyć dla zestawu powyżej 10 t skrót przez [Przemysłową](https://www.openstreetmap.org/way/40901932) i [Bartosza Głowackiego](https://www.openstreetmap.org/way/40901933) (maxweight=10 na wskazanych odcinkach).
- [Tunel](https://www.openstreetmap.org/way/27339560) i [sąsiedni odcinek](https://www.openstreetmap.org/way/362567544) mają maxheight=2.5 i maxwidth=2 w metrach, highway=track przy rowie. Wyłączyć z tras TIR.
- [Wodna 5](https://www.openstreetmap.org/node/12647268257) ma olej napędowy. [Wiata przy zachodnim wlocie](https://www.openstreetmap.org/way/239915463) to drugi kandydat. Dostęp dla zestawów i parking TIR UNVERIFIED.

## Zlecenia

Adresy identyfikują zakłady w Sokółce. Nazwy źródłowe pozostają w dokumentacji. W grze stosować fikcyjne szyldy. Ładunki i sposób obsługi są propozycjami. Lokalizacje bram i ramp UNVERIFIED.

|Plan i obrys OSM|Źródło adresu|Zadanie w grze|
|---|---|---|
|[A](https://www.openstreetmap.org/way/1374943955) mleczarnia|[Kołłątaja 65](https://mlekpol.com.pl/index.php/kontakt/zaklady/)|Dowieźć mleko cysterną, wywieźć nabiał chłodnią spod rampy|
|[B](https://www.openstreetmap.org/way/781559446) stolarka|[Lotników Lewoniewskich 1](https://sokolka.com.pl/kontakt/)|Dostarczyć szkło na stojakach, odebrać okna z placu za halą|
|[C](https://www.openstreetmap.org/way/1374857924) przeładunek kolejowy|[os. Buchwałowo 2](https://bartergaz.pl/wp-content/uploads/2024/03/Statut-OIU-Terminal-Przeladunkowy-Barter-S.A.-w-Sokolce.pdf#page=3)|Odebrać workowane nawozy z magazynu przy bocznicy|
|[D](https://www.openstreetmap.org/way/1119592464) terminal LPG|[Buchwałowo 1](https://paliwa.orlen.pl/pl/o-firmie/tgp/sokolka)|Podstawić cysternę na wyznaczone stanowisko|

## Klucz do zdjęć

[Autorzy, licencje i strony plików](attribution.csv). Numery odpowiadają nazwom JPEG. Kadry historyczne służą do porównania form i materiałów.

- 142–143 DK19 i oznakowanie, 145 DW673, 150 pierzeja z ruchem ciężarowym, 151 Targowa przy torach, 222 kolej.
- 110 i 146 plac i postój, 148–149 osiedla, 170 alejka, 191–192 domy, 195 biuro, 212 ratusz, 253 kościół.
- 190 zaplecze drogowe, 198–199 i 201 fabryka stolarki z parkingiem, 200 obiekt usługowy, 202 piekarnia.

## [Tabela do generatora](typology.csv)

sample_n liczy obiekty danej klasy w prostokącie razem z obrzeżami. levels_mode to dominująca liczba kondygnacji wśród znanych building:levels, mode_n to liczba jej wystąpień. Pominięto building=yes bez rozpoznanej funkcji. W tych klasach brak tagów height i roof:shape. Wysokości robocze dotyczą całej bryły. Dachy i palety to propozycje na podstawie kadrów, bez pomiarów. Pierwszeństwo mają lokalne pomiary LoD i dane BDOT. Puste pola oznaczają brak podstaw do automatycznego wyboru.
