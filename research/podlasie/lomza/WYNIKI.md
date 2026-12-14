# Łomża i Piątnica • etap 2

**Pierwszy kafel przemysłowy proponuję oprzeć na Poznańskiej i Małej Krasce.** Są tu dwa różne zadania manewrowe w jednym rejonie. Centrum można dołączyć jako osobny kafel z widokiem ze skarpy i ograniczeniami dla ciężkich zestawów.

![Mapa OSM, cele oznaczone cyframi](mapa.png)

## Zlecenia

Nazwy rzeczywiste służą wyłącznie weryfikacji źródeł. Punkty na mapie wskazują obiekty. Wjazdy, liczba i wysokość doków oraz dostęp publiczny pozostają UNVERIFIED. Ładunki i sposób obsługi są propozycjami do gry.

| Nr | Miejsce i źródło adresu | Zadanie i obserwacja |
|---|---|---|
| 1 | [PEPEES, Poznańska 121, Łomża](https://www.pepees.pl/index.php?k=7) | Przyjąć ziemniaki, wywieźć skrobię na paletach. Na orto05 plac leży między długą halą a mniejszymi budynkami. Sprawdzić drogę od ronda i miejsce na wagę. |
| 2 | [UniGlass Magazyn, Mała Kraska 11A, Łomża](https://www.openstreetmap.org/way/479731760) | Odbiór stojaków ze szkłem. Na orto04 wzdłuż południowej ściany jasnych hal widać pas manewrowy. Kandydat na cofanie pod rampę po skręcie. |
| 3 | [Domel, Akademicka 4, Łomża](https://www.openstreetmap.org/node/5636052291) | Dostawa profili, odbiór stolarki. Potwierdzić, czy adres zakładu jest miejscem załadunku i czy możliwy jest załadunek bokiem. |
| 4 | [Mleczarnia, Forteczna 3, Piątnica Poduchowna](https://www.openstreetmap.org/way/286261666) | Przyjazd cysterny, wyjazd chłodni. Na orto06 gęsta zabudowa domów dochodzi do zakładu. Oddzielić kolejkę dostaw od parkingu osobowego. |
| 5 | [Baza transportowa, punkt OSM 53.14390 N, 22.01931 E](https://www.openstreetmap.org/way/345249074) | Podpięcie naczepy z rzędu przy granicy działki, wyjazd na lokalną drogę między polami (orto02). Numer posesji UNVERIFIED. |

## Ruch ciężki

- Oś tranzytowa S61 omija miasto od zachodu i przecina dolinę Narwi. Na wspólnym odcinku OSM podaje S61 i 63. Na południu DK63 odchodzi na wschód. [GDDKiA, zakres inwestycji](https://www.gov.pl/web/gddkia/budowa-drogi-ekspresowej-s61-odc-w-lomza-zachod---w-stawiski). W stronę Białegostoku uwzględnić nowy przebieg DK64 od północy do Elżbiecina, otwarty [12 października 2026](https://www.gov.pl/web/winb-bialystok/nowy-odcinek-dk64-otwarty-dla-kierowcow-final-duzej-inwestycji-drogowej-w-regionie).
- Dojazd od zachodu przez węzeł z 760 (orto01, dwa ronda i wiadukt), następnie Wojska Polskiego i Poznańska. Od południa DW677 prowadzi Aleją Legionów. DW679 biegnie przez Zawadzką i Szosę do Mężenina. DW645 łączy Nowogrodzką, Sikorskiego i Szosę Zambrowską z węzłem na północnym zachodzie (orto08). Numery według ref OSM, zdjęcia starsze od obwodnicy mogą pokazywać dawne oznaczenia.
- Paliwo i przerwy — [Wojska Polskiego 179](https://www.openstreetmap.org/node/2849193083) na orto03 oraz [al. Legionów 155A](https://www.openstreetmap.org/node/1037270838) na orto07. Obie stacje mają w OSM fuel:HGV_diesel=yes. Sprawdzić promienie skrętów, wysokość wiaty i stanowiska dla zestawów. Sam tag amenity=fuel nie potwierdza parkingu TIR.
- [21 odcinków OSM](limits.csv) z maxweight w tonach. 3,5 na fragmentach Giełczyńskiej, Rządowej, Wąskiej i Słonecznej, 9 na Zamiejskiej, 15 na moście Hubala oraz fragmentach Rybaków i Sikorskiego, 30 na ciągu Zjazd – Stawiskowska. Dla cięższych zestawów do Piątnicy rozważyć dojazd od północy. Nie rozszerzać ograniczenia na całą ulicę. Brak maxheight i hgv w próbce oznacza nieznaną skrajnię i dostęp. Sprawdzić znaki przed wyznaczeniem tras.

## Typologia i kadry

[Tabela CSV](typologia.csv) używa klas i podtypów z ADR 0238. To materiał do kalibracji. Kolumny n_levels i levels_mode to liczba obrysów z podaną liczbą kondygnacji oraz dominanta dla podanej klasy OSM (MEASURED). Nie utożsamiać wszystkich apartments z wielką płytą. W tej grupie 17 obrysów ma pięć kondygnacji, 15 ma cztery, dwa mają dziewięć. Wśród domów 343 z 541 mają dwie kondygnacje. Dla kamienic brakuje oddzielnej klasy w próbce.

Wysokości całkowite w metrach są propozycjami WORKING_VALUE, niezależnymi od dominanty. Visual_status opisuje dach i paletę, ESTIMATED oznacza odczyt wyłącznie ze wskazanych zdjęć. W bryłach dać pierwszeństwo pomiarom LoD, dla dachów stosować kolejność authored_overrides → roof:shape → LoD2. Nie przenosić kolorów z pojedynczego ujęcia na całą dzielnicę.

- **Ronda i znaki** — wm503 pokazuje rozdział kierunków przy przejściu, wm504 wyspę z zielenią, wm554 znak na Wojska Polskiego. Przy rondach S61 porównać układ łącznic z orto01 i orto08.
- **Przekrój ulic** — wm545 pokazuje szpaler i pas trawy przy Legionów, wm41 sygnalizację przy Polowej, wm212 różnicę poziomów przy Zjeździe. wm576 to przeprawa nad Łomżyczką. Nie mylić z mostem przez Narew.
- **Sylweta** — wm153 ceglana katedra i stromy dach, wm174 jasna wieża ratusza, wm161 rytm pierzei z góry. Te obiekty wymagają indywidualnej bryły. Widok rynku jest historyczny. Zieleń osiedlową z wm579 odróżnić od łąk w dolinie na wm208.
- **Usługi i przemysł** — wm509 pokazuje portiernię i pasy okien, wm550 wjazd pod zadaszenie, wm548 rozczłonkowaną bryłę szpitala. Orto07 pozwala porównać parking osobowy z placem naczep orto02.

## Zakres i odtworzenie

Wynik od zera do 25 JPEG (17 Commons i 8 GUGiK), jednej mapy, 21 wpisów drogowych, 9 wierszy typologii i 5 celów. [Atrybucja, licencje i SHA-256](attribution.csv). Daty UNVERIFIED oznaczają brak potwierdzonej daty zdjęcia. Materiały referencyjne poza grą. Szyldy i logotypy zastąpić fikcyjnymi.

Źródło danych drogowych i zabudowy © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf. Przybliżony wycinek mapy obejmuje też sąsiednie miejscowości. Dla tabel filtr otwarty 22,00–22,11 E i 53,140–53,205 N na węźle lub pierwszym punkcie drogi. Pomija relacje oraz drogi zaczynające się poza wycinkiem. Współrzędne CSV wskazują początek geometrii. Mapa poglądowa, skala przybliżona.

Z katalogu repozytorium w PowerShell kolejno uruchomić poniższe polecenia. WMS pokazuje bieżący stan zasobu, ponowne pobranie może dać inne piksele. Źródła Commons pochodzą z metadanych imageinfo przez tools/refs/open_sources.py.

~~~powershell
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$d = 'research/podlasie/lomza'
& $py "$d/extract.py"
& $py "$d/data.py"
& $py "$d/mapa.py"
& $py "$d/orto.py" 8
& $py "$d/check.py"
~~~

**Odbiór** — 77 testów GIS przeszło (budget_0221, typology_0238, world_v31, hero_bridge). Obejrzano mapę oraz zestawienia zdjęć. Bez Unity, build_world i porównań High clear/overcast. Nie zmieniano kafli ani generatora świata. Lider powinien sprawdzić wjazdy do 1 i 2 na aktualnych danych wysokościowych i wyznaczyć obwiednię skrętu przed wpisaniem ramp w authored_overrides.
