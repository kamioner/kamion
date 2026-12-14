# Zambrów • centrum i przemysł • 14.12.2026

Na pierwszy kafel proponuję oś Polowa – ronda w centrum – park przemysłowy. Łączy dwa różne manewry dostawy z przejazdem przez wspólny odcinek DK63 i DK66. Fabryka okien daje przedłużenie trasy poza miasto.

![Sieć dróg i cele dostaw](mapa.png)

## Sieć i ograniczenia

- S8 Warszawa – Białystok omija miasto od północy. Zachód obsługuje relację z DK63 od Łomży, Wschód daje wjazd od strony Białostockiej. Na Wschod.jpg widać rozdzielone jezdnie, łącznice i wiadukt. Nie łączyć przecinających się osi w jeden węzeł jednopoziomowy.
- W OSM wspólne oznaczenie 63 i 66 występuje m.in. na Łomżyńskiej, Ostrowskiej, Białostockiej, Kościuszki, Piłsudskiego i Sadowej. Zachować ronda Dmowskiego i Mazowieckiej Szkoły Podchorążych Rezerwy Artylerii. Dalej DK63 prowadzi al. Wojska Polskiego na Czyżew, DK66 Mazowiecką na Wysokie Mazowieckie. Brak odrębnego numeru DW w badanych drogach. To korytarze do modelowania, bez gwarancji przejezdności zestawu.
- [GDDKiA](https://www.gov.pl/web/gddkia-bialystok/wazny-krok-do-obwodnicy-zambrowa) opisuje zachodnie i południowo-zachodnie obejście DK63/66 jako inwestycję planowaną. Nie włączać do aktywnego routingu.
- [Bracka](https://www.openstreetmap.org/way/256825394) ma maxweight=10 t. [Droga lokalna przy węźle Wschód](https://www.openstreetmap.org/way/253712410) ma maxheight=3 m. Limit dotyczy drogi lokalnej, jezdnie S8 mają odrębną geometrię. Nie przenosić ograniczeń na całą ulicę ani sąsiednie łącznice.
- Źródłem mapy, limits.csv i statystyk jest podlaskie-261108.osm.pbf, stan 2026-11-08 21:21 UTC, [© OpenStreetMap contributors, ODbL](https://www.openstreetmap.org/copyright). Prostokąt 22.16–22.32 E, 52.945–53.015 N, węzły i drogi z co najmniej jednym wierzchołkiem wewnątrz. CSV podaje pierwszy wierzchołek obiektu. Nie znaleziono hgv w wycinku. Brak tagu nie potwierdza dopuszczenia ruchu. Relacje zakazów skrętu i aktualne znaki wymagają osobnej kontroli.

## Cele zleceń

Litery wskazują punkt na obrysie OSM. Nazwy rzeczywiste służą wyłącznie identyfikacji źródeł. W grze stosować neutralne szyldy. Ładunki i manewry są propozycjami projektowymi. Lokalizacje bram, ramp i ich liczba pozostają UNVERIFIED.

|Mapa i obiekt OSM|Adres i źródło|Scenariusz do gry|
|---|---|---|
|A • mleczarnia w301029921|[Polowa 8, Zambrów](https://mlekpol.com.pl/index.php/kontakt/zaklady/)|Rozładunek cysterny na placu, odbiór palet chłodnią przy rampie. Oddzielić oba potoki.|
|B • park przemysłowy [w245033451](https://www.openstreetmap.org/way/245033451)|[Park](https://www.zpp.info.pl/witamy-na-stronie-zambrowskiego-parku-przemyslowego/), al. Wojska Polskiego 27a, Zambrów wg OSM|Dostawa opakowań, cofanie pod halę z wewnętrznej drogi między budynkami.|
|C • fabryka okien w256813943|[Stary Laskowiec 4](https://sklep.dobroplast.pl/kontakt/), poza miastem|Dowóz profili, odbiór okien na stojakach z załadunkiem bocznym od placu.|
|D • ciepłownia w256823968|[Prymasa Stefana Wyszyńskiego 16, Zambrów, raport operatora s. 5](https://zciw.com/wp-content/uploads/2023/03/2023_p03_zal_02_Raport-MSC-Zambrow.pdf#page=5)|Dostawa części do utrzymania instalacji na plac serwisowy.|

[Stacja przy Polowej 8](https://mlekpol.com.pl/index.php/stacje-paliw/) jest kandydatem na postój. Przed aktywacją dla TIR sprawdzić prześwit, tor skrętu i wyjazd. Parking osiedlowy z 11.jpg nie jest wzorcem postoju ciężarówek.

## Jak używać referencji

W research/podlasie/zambrow/ przybyło od zera 22 zdjęć Commons i 3 ortofotomapy, mapa PNG, attribution.csv, limits.csv, typologia.csv i ten raport. STATUS.md zawiera przebieg prac. Wszystkie 25 sum SHA-256 sprawdzone. Licencje poszczególnych zdjęć i autorzy są w CSV. [GUGiK](https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/) dopuszcza dowolne wykorzystanie ORTO. Data WMS oznacza pobranie, data nalotu UNVERIFIED.

- 01–03 pokazują krajówki i historyczne oznakowanie, 24–25 wyspę ronda i nasadzenia. Z archiwalnych zdjęć nie przepisywać aktualnych kierunków.
- 04–09, 11–15 pokazują rytm balkonów, pasy zieleni, garaże i niską zabudowę. 18, 19, 21 dokumentują zieleń miejską, 26–28 kościół i ogrodzenie. Panoramy z deformacją perspektywy służą do oceny charakteru ulicy.
- Polowa.jpg pokazuje układ placów i hal, Park.jpg powtarzalne pasma dachowe i styk z osiedlem. Nie ustalać koloru ścian z koloru dachu.
- typologia.csv jest tabelą pomocniczą. n_osm liczy obiekty z danym building, dominanta obejmuje wyłącznie podane building:levels. Wśród bloków 34 mają 5 kondygnacji, wśród domów 177 ma 2, wśród magazynów 10 ma 1. Dla hal tylko 3 wpisy jednokondygnacyjne, garaży 1. Puste pola oznaczają brak wyboru. Wysokości w metrach, palety i geometrie dachów to WORKING_VALUE. Pierwszeństwo mają pomiary konkretnego obiektu. Kościół opracować indywidualnie.

## Kontrola i przekazanie

77 testów przeszło w 166,30 s (test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge). Dowody w artifacts/research-podlasie-zambrow-s25/ obejmują tests.txt, mapa.png i stykówki check.jpg oraz orto.jpg. Bez Unity, visual-qa gry, generacji kafli i zmian ustawień. Brak potwierdzonych ujęć ulicznych bazy transportowej, urzędu miasta, ramp i stacji dla zestawów. Punkt urzędu w OSM [n12546616545](https://www.openstreetmap.org/node/12546616545).

Lider może rozpocząć od sprawdzenia bram A i B na aktualnym ortofoto i w terenie, następnie zlecić próbę przejazdu zestawem przez ronda. Do tego czasu nie przypisywać współrzędnych etykiet jako punktów rozładunku.
