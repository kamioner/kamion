# Augustów • kafle centrum i przemysłu

Pierwszy kafel warto oprzeć o węzeł DK8 z Wojska Polskiego, stację D i strefę E. Ten układ pozwala sprawdzić zjazd z obwodnicy, tankowanie i cofanie pod halę. Przed trasowaniem wysokiego zestawu trzeba rozstrzygnąć wpisy 3,5 m na rondzie. Drugi kafel może połączyć stocznię A z Rajgrodzką. Wschodnie zakłady B i C wymagają osobnego sprawdzenia dojazdu dostawczego.

![Drogi i tereny przemysłowe Augustowa](mapa.png)

## Przebieg i dostęp ciężarówek

- Tranzyt północ–południe prowadzić z Białostockiej na DK8 zachodnim obejściem ku węzłowi Raczki i S61. Według [GDDKiA](https://www.gov.pl/web/gddkia/s61dk8-obwodnica-augustowa) odcinek Augustów–Raczki to jednojezdniowa GP. Kadr 32 pokazuje odległy węzeł Raczki. Kadr 36 z 2012 r. jest historycznym wzorem wiaduktu, bez podstaw do odtwarzania dzisiejszego oznakowania.
- DK16 od zachodu łączy się z DK8 na wspólnym odcinku 8/16. Dalej ku centrum biegnie przez Wojska Polskiego, Chreptowicza, Brzostowskiego, 29 Listopada i Szosę do Sejn. W ciągu są ronda Ofiar Obławy Augustowskiej i NSZZ „Solidarność”. DW665 to południowo-zachodni wlot Wojska Polskiego. DW664 odchodzi przez Obrońców Westerplatte w stronę Mgielnej. DW662 prowadzi przez Wyszyńskiego i Klonownicę na północ.
- Nie wyznaczać automatycznego tranzytu przez centrum. Chreptowicza [209239605](https://www.openstreetmap.org/way/209239605) ma 14 t, podobnie Arnikowa i fragmenty Mgielnej. Waryńskiego ma 15 t, fragmenty 29 Listopada, Wyszyńskiego i Klonownicy 7,5 t. Na Szosie do Sejn hgv=delivery dopuszcza dostawy, nie tranzyt. W grze sprawdzać także pozostałe ograniczenia każdego odcinka.
- [306213673](https://www.openstreetmap.org/way/306213673) i [995322512](https://www.openstreetmap.org/way/995322512) mają maxheight=3.5 na łukach ronda DK16. Rzeczywista skrajnia UNVERIFIED. Nie przenosić na jezdnię główną DK8. Sześć wpisów default pozostawić bez liczby. Nie stosować do nawigacji w terenie.

Mapa i ograniczenia.csv opracowane z podlaskie-261108.osm.pbf, © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), baza [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Wybrano drogi z pierwszym węzłem w prostokącie 22,82–23,09 E i 53,79–53,91 N, szerszym niż mapa. Współrzędne CSV wskazują początek geometrii, nie znak. 55 odcinków z masą w tonach, 9 z hgv i 8 z wysokością w metrach lub default. Puste pole oznacza brak tagu. Brak analizy relacji skrętów i wyjątków czasowych. Punkty A–E wskazują obiekty, nie bramy.

## Zlecenia dla gry

Adresy to punkty odniesienia. Rodzaje ładunków i manewry są propozycjami WORKING_VALUE. Czynne bramy, doki i zgody na wjazd pozostają UNVERIFIED. Nie przenosić marek, napisów ani logotypów do gry.

|Miejsce w Augustowie i źródło|Kadr|Zlecenie i manewr|
|---|---|---|
|A [stocznia, Rajgrodzka 195](https://slepsk.com.pl/kontakt/)|73|Dostawa osprzętu, odbiór kadłuba z placu obok długich hal. Zostawić miejsce na wyprostowanie naczepy.|
|B [fabryka i magazyn, Tytoniowa 16](https://www.gov.pl/attachment/69edc19a-d5f5-4a91-8059-b126e90dafcf)|72|Opakowania na paletach w obiegu z magazynem. Cofanie prostopadle do długiej hali, poza parkingiem pracowniczym.|
|C [wodociągi, Filtrowa 2](https://www.openstreetmap.org/way/484283629)|mapa|Rury i armatura, rozładunek bokiem na placu.|
|D [stacja, Wojska Polskiego 74](https://find.shell.com/pl/fuel/10054848-1608-augustow/pl_PL)|70|Operator podaje szybki diesel dla TIR i parking. Dostawa cysterną. Liczba stanowisk dla zestawów UNVERIFIED.|
|E [strefa aktywności gospodarczej](https://www.openstreetmap.org/way/737395293), rejon Wojska Polskiego|71|Fikcyjny magazyn dystrybucyjny przy drodze wewnętrznej. Cofanie z placu do rampy.|
|[Baza komunikacji, Komunalna 3](https://www.zkm.necko.com.pl/), [przystanek zajezdni](https://www.openstreetmap.org/node/7050277520)|74|Opony i części do autobusów, dostawa do warsztatu poza torem wyjazdu autobusów.|

## Typologia i materiał wizualny

typologia.csv stosuje typ, sub i roof_shape z ADR 0238. To tabela referencyjna. Wszystkie wysokości i kolory są robocze, w tym elewacja hali niewidoczna z góry. W badanym prostokącie OSM building:levels=2 występuje na 325 domach, =1 na 166 domach i 34 obiektach industrial, =5 na 14 apartments. Nie ekstrapolować udziałów na miasto. Przed generacją zastąpić wysokości pomiarem LoD1, dachy sprawdzić w LoD2 i zachować pierwszeństwo jawnych wyjątków.

Przy blokach zachować odstępy, trawniki i dojścia z 17, przy domach zróżnicować kalenice według 23–25. 05 pokazuje niski kościół Świętej Rodziny. 75 obejmuje [Urząd Miejski przy Młyńskiej 35](https://urzad.augustow.pl/content/kontakt) ([obrys](https://www.openstreetmap.org/way/228291564)), jedynie z góry. Nie utożsamiać go z Urzędem Gminy. Dla bazy i stacji również wykorzystano widok z góry.

## Weryfikacja

Od pustego katalogu do 25 JPG, 25 wpisów attribution.csv, 72 rekordów ograniczeń, 8 wariantów typologii i jednej mapy. Commons przez tools/refs/open_sources.py, 19 zdjęć CC0, BY, BY-SA lub domena publiczna. Dodatkowo 6 kadrów [GUGiK](https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/) do dowolnego wykorzystania, daty nalotów UNVERIFIED. Obejrzano kadry i mapę, sprawdzono SHA-256. Cztery wskazane zestawy pytest przeszły 77/77. Dowody w artifacts/research-podlasie-augustow-s25 (testy.txt, sheet.png z kandydatami, orto.png, orto2.png, mapa.png). Bez Unity, generacji świata i renderów High.

Lider może zacząć od porównania obu łuków ronda z aktualnymi znakami zarządcy drogi, następnie wybrać bramę E na ortofoto 71 i sprawdzić promień skrętu zestawu.
