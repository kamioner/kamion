# Siemiatycze • centra i przemysł • 14.12.2026

Powstało od zera 25 referencji (15 zdjęć Commons i 10 wycinków ORTO), mapa, rejestr OSM oraz 8 wierszy typologii. [Atrybucja i SHA-256](attribution.csv) zawiera źródło każdego obrazu. Sprawdzono 25/25 sum i obejrzano miniatury. [Testy GIS](tests.txt) obejmują budget_0221, typology_0238, world_v31 i hero_bridge. Przeszło 77 testów. Bez zmian gry, Unity, pomiarów FPS i visual-qa.

![Drogi, przemysł i stacje](mapa.png)

## Przejazd przez miasto

- Z północy DK19 prowadzi Białostocką, następnie Ciechanowiecką przez plac Jana Pawła II i 11 Listopada na południe. DW690 dochodzi z północnego zachodu i współdzieli fragment Ciechanowieckiej. Przy centrum zachować ciasną pierzeję, parking i zieleń (01, 02, 12). Most nad Kamionką ma niskie przyczółki i barierę przy chodniku (21).
- Na południowym rondzie DK62 odchodzi na zachód, droga 640 na wschód (orto0 i 30). OSM klasyfikuje 640 jako tertiary. Archiwalna nazwa zdjęcia ronda z numerem 604 nie jest podstawą oznakowania. W stronę północno-wschodnią DW693 prowadzi Grodzieńską przez rondo Solidarności i Górną (orto5).
- Zachodnie obejście S19 ma highway=construction. Wyłączyć z trasowania do potwierdzenia otwarcia. [Powiat opisuje roboty przy wiaduktach na drodze do Rogawki](https://samorzad.gov.pl/web/powiat-siemiatycki/planowane-czasowe-zamkniecie-drogi-siemiatycze--rogawka).
- Na południowym zachodzie [236169215](https://www.openstreetmap.org/way/236169215) i [1435130332](https://www.openstreetmap.org/way/1435130332) tworzą jeden ciąg maxweight=5 t. Wykluczyć skrót dla cięższych zestawów. Brak maxheight i hgv w badanej próbce oznacza nieznaną skrajnię i dostęp. Trasy są kandydatami do symulacji.

[Rejestr OSM](osm.csv) zawiera początek geometrii, nie współrzędne bramy. Źródło © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Geofabrik podlaskie-261108.osm.pbf. Węzły i drogi z pierwszym punktem w 52.39–52.46 N, 22.80–22.94 E. Pominięto relacje i drogi wchodzące spoza okna. Kolor drogi na mapie wynika z ref. Siedem stacji paliw, w tym Białostocka 14 i Armii Krajowej 25. Orto1 pokazuje szeroki plac przy DK19. Dostęp TIR i postój nocny UNVERIFIED.

## Zlecenia do prototypu

Nazwy operatorów wyłącznie w źródłach. Wszystkie manewry i rampy to propozycje WORKING_VALUE. Bramy, dostęp i rzeczywiste kierunki dostaw UNVERIFIED.

| Miejsce | Podstawa | Ładunek i manewr |
|---|---|---|
| A • Armii Krajowej 18 | [rejestr skupu, poz. 141](https://www.gov.pl/attachment/0bb97443-761b-479a-8dd7-00acc84f36bd#page=4), OSM 1221370985, orto2 | Cysterna z mlekiem na stanowisko boczne, odbiór nabiału chłodnią |
| Armii Krajowej 31 | [zakład mrożonek](https://lokalnapolska.pl/siemiatycze/przetworstwo-spozywcze/oerlemans-foods-siemiatycze-siemiatycze/), adres katalogowy do weryfikacji | Skrzyniopalety z warzywami, cofanie pod izolowany dok |
| B • Kościuszki 96 | [baza drogowa](https://www.openstreetmap.org/way/244142459), orto3 | Wywrotka z kruszywem, rozładunek na placu |
| Kościuszki 88 | [stacja](https://www.openstreetmap.org/way/1015291986), orto4 | Dostawa paliwa, wyjazd bez cofania na ulicę |
| Armii Krajowej 25 | [stacja komunalna](https://www.openstreetmap.org/way/245099221), orto7 | Dostawa materiałów eksploatacyjnych do zaplecza |

## Typologia i granice danych

[CSV](typologia.csv) rozwija pola manifestu białostockiego o dach i elewację. Status dotyczy całego wiersza. Wysokości i palety są parametrami startowymi, bez pomiaru NMPT. W próbce OSM 162 obiekty house i 15 warehouse mają building:levels=1. Dla 57 apartments brak kondygnacji. Nie przenosić koloru dachu na ściany. Świątynie wydzielić do authored_overrides po weryfikacji bryły. CSV nie jest podłączony do generatora.

Brak osobnych ujęć elewacji urzędu, wiaduktów S19 i doków. [DK19](https://commons.wikimedia.org/wiki/File:Siemiatycze_droga_krajowa_nr_19_p_10.07.2009.jpg) i [rondo](https://commons.wikimedia.org/wiki/File:Siemiatycze_rondo_62x19x604_10.07.2009_p.jpg) z 2009 r. pozostały linkami po HTTP 429. Daty nalotów ORTO nieustalone. Żwirownia 34 tylko jako odniesienie materiałowe. Zdjęcia pozostają poza grą.

Lider powinien zacząć od przejazdu DK19 → rejon Kościuszki i Armii Krajowej, sprawdzić wjazd do A i łuk cofania, następnie potwierdzić stan S19 przed utworzeniem grafu.
