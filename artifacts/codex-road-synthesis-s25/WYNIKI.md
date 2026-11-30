# Kamion | ranking rozbudowy dróg na Podlasiu

Gałąź `codex-road-synthesis-s25`, migawka repozytorium `ee4fb1023`, OSM z 8 listopada 2026. Research lokalny, 30 listopada 2026.

## Dla właściciela

**Na pierwszy etap wybrałbym DW669 i zachodnią S8 z łącznikiem do Tykocina.** To 14 komórek siatki. DW669 daje krótki dojazd między zachodnią bramą Białegostoku a Krywlanami, z kandydatami na załadunek i rozładunek blisko istniejącego miasta. Zachodnia S8 daje odcinek ekspresowy i zjazd w Jeżewie na zwykłą DW671. Dla zestawu przekraczającego ograniczenia mostu zlecenie powinno kończyć się po południowej stronie Narwi. W drugiej partii dołożyłbym DW678, a dalej DK65 do Grajewa jako pierwszą dłuższą trasę między ośrodkami przemysłowymi.

**DK19 S ma duży potencjał logistyczny, ale wstrzymałbym wyznaczanie zleceń na tym przebiegu.** Na badanym wyjeździe OSM oznacza ciąg około 1,67 km jako `hgv=no` i `maxweight=3.5`. Najpierw trzeba potwierdzić legalny przejazd od istniejącej sieci do Zabłudowa. Południowy szkic do Bielska Podlaskiego zawiera dalsze 12,70 km po lokalnym łączniku bez numeru w PBF. To odrębna pozycja do rozpoznania.

[Mapa całego województwa z powiększeniem sieci](mapa-podlaskie.png) · [Pomiary i komórki siatki](pomiary.json) · [Wynik czterech bramek GIS](gis-tests.txt)

## Ranking ośmiu kierunków

Dystans i cele w tabeli dotyczą nowej części trasy. **M/Z/P/H** to rekordy magazynów, zakładów, stacji paliw i stacji ze wskazaniem HGV. H jest podzbiorem P. Liczby w kolumnie zabudowy oznaczają obrysy OSM na km² nowych komórek oraz maksimum w jednej komórce. Ocenę 0–5 nadano ekspercko w kolejności **logistyka / różnorodność / koszt / dane / zlecenia**. Wagi to odpowiednio 25/20/20/10/25%, `WORKING_VALUE`. Wyższa ocena kosztu oznacza mniejszy nakład. Kryterium zleceń obejmuje rolę w sieci, możliwość podpięcia dwóch końców zlecenia oraz ograniczenia zestawu. Rozpoznana blokada HGV obniża DK19 poniżej kierunków bez takiej blokady w zbadanym przebiegu.

| Miejsce | Przebieg | Nowe km / komórki | Zabudowa / max | M/Z/P/H · przemysł ha | Ocena / 100 |
|---:|---|---:|---:|---:|---:|
| 1 | **DW669** Porosły → zachodni Białystok → Krywlany, z wejściem z DW678 | 7,39 / 4 | 344,2 / 2057 | 4/3/2/1 · 32,90 | 83 (5/3/4/5/4) |
| 2 | **S8 W** od `s8-05` → Jeżewo → DW671 → południowy Tykocin | 17,29 / 10 | 31,5 / 194 | 0/0/1/0 · 10,63 | 78 (2/5/5/4/4) |
| 3 | **DW678** Krywlany → rejon Markowszczyzny → Łupianka Stara | 22,41 / 14 | 126,6 / 2001 | 2/6/5/1 · 45,56 | 75 (5/4/2/3/4) |
| 4 | **DK65 N** Mońki → odgałęzienie na Goniądz → Grajewo | 34,43 / 23 | 54,7 / 3211 | 11/1/6/0 · 29,58 | 73 (5/4/2/2/4) |
| 5 | **DW676** Wygoda → wylot w kierunku Supraśla → Supraśl | 10,46 / 8 | 158,8 / 1256 | 2/0/2/1 · 2,47 | 70 (3/4/4/4/3) |
| 6 | **DK8 N** od `dk8-korycin-01` → Korycin | 25,83 / 16 | 31,5 / 400 | 1/0/0/0 · 0,19 | 54 (1/4/3/3/3) |
| 7 | **DW670** Mońki → odcinek DK65 → Goniądz → okolice Suchowoli | 45,28 / 28 | 49,5 / 1146 | 0/0/4/0 · 2,63 | 43 (1/4/2/2/2) |
| 8 | **DK19 S** Mickiewicza → Zabłudów → Bielsk Podlaski, szkic warunkowy | 46,32 / 28 | 129,5 / 3385 | 5/4/12/3 · 87,16 | 47 (5/4/1/1/0), blokada |

### Jak wykorzystać trasy w zleceniach

- **DW669.** Krótkie wahadło magazyn–zakład, z wjazdem z Porosł i możliwością wyjazdu przez Krywlany. Najwyższa gęstość zabudowy w badaniu wymaga ograniczenia zasięgu wysokiego LOD. Siedem odcinków ma `maxheight=default`, więc prześwity obiektów drogowych trzeba zmierzyć.
- **S8 W.** Przewóz z miejskiej bazy C do placu po południowej stronie Narwi lub powrót na S8. Nowe fragmenty obejmują 9,51 km S8 i 7,13 km DW671, z przejściem od ekspresówki do dojazdu przez otwarty krajobraz i miejscowości. Domknięcie pętli do Knyszyna zależy od zestawu. Na moście OSM way `96942026` podaje 3,7 m i `maxweight:hgv=12 ton`. ADR 0307 potwierdza skrajnię 3,7 m i oznacza limit masy jako `WORKING_VALUE`. Zatwierdzenie punktu docelowego wymaga placu z zawrotką lub wyjazdem na DW671 bez przekraczania mostu.
- **DW678.** Zlecenie z Krywlan do zakładu albo magazynu przy trasie. Podmiejska zabudowa przechodzi w wieś, pola i las. Jeden kafel wspólny z DW669 pokrywa początek wylotu. Łapy wymagają osobnego rozpoznania dojazdu i wykraczają poza zmierzony przebieg.
- **DK65 N.** Najwięcej oznaczonych magazynów wśród kierunków bez wykrytej blokady na osi. Para zleceń rejon Moniek–Grajewo daje dłuższą jazdę krajową przez tereny leśne, wsie i dwa miasta. W pierwszej partii wybrać plac pośredni przed zakończeniem odcinka kontrolnego. Grajewo ma maksimum 3211 obrysów w komórce, więc do osobnego pomiaru kosztu zabudowy.
- **DW676.** Dojazd z Wygody do dostawy lokalnej przy wjeździe do Supraśla. Las zajmuje około 470 ha z badanego pasa. Dwa rekordy magazynowe i punkt paliwa HGV uzasadniają rekonesans, a przejazd przez miejscowości zwiększa zróżnicowanie jazdy. Wybór placu zależy od dojazdu zestawu bez cofania na drogę główną.
- **DK8 N.** Leśno-wiejski odcinek do Korycina z jednym rekordem magazynowym. Dobry na dłuższe przejazdy ze strefy C do punktu lokalnego po potwierdzeniu dojazdu. Trasa biegnie istniejącą DK8. Planowanej S19 przez północną obwodnicę, opisanej w ADR 0315, brak jako alternatywy w badanej konfiguracji.
- **DW670.** Nadrzeczna trasa krajobrazowa z przejazdem przez Goniądz. Sam nowy odcinek oznaczony DW670 to 34,39 km. Początek dzieli siedem komórek z DK65, więc budować po DK65. Potencjał zleceń wynika głównie z dojazdów do miejscowości, a pas pomiaru wykazał tylko stacje paliw. Punkt docelowy przy Suchowoli jest ok. 1,10 km od węzła `place` miasteczka i wymaga sprawdzenia placu.
- **DK19 S.** Białystok–Zabłudów to 16,20 km od punktu startowego na Mickiewicza, łącznie z ograniczonym wyjazdem. Najpierw sprawdzić wariant dojazdu dla ciężarówki przez rejon Ciołkowskiego–Sulika i zweryfikować znaki przy włączeniu na DK19. Cały szkic do Bielska ma 47,60 km wraz z odcinkiem na istniejącym kaflu. Magazyny i zakłady uzasadniają powrót do projektu po audycie. Alternatywny przebieg i liczba komórek po korekcie są `UNVERIFIED`.

## Etapy

Komórki są policzone z przebiegów w `pomiary.json`. Każdy podział jest `WORKING_VALUE`. Dla otwarcia etapu wymagany jest możliwy manewr na końcu, dlatego rzeczywisty koniec można przesunąć na najbliższy potwierdzony plac lub węzeł. W tabeli podano ostatnią komórkę części trasy, jako `(i,j)` siatki ADR 0203.

| Etap | Zakres | Nowe | Sieć w planie |
|---:|---|---:|---:|
| 1 | S8 od `s8-05` przez Jeżewo do Tykocina (10) oraz DW669 do Krywlan (4). Dwa odgałęzienia do istniejącej sieci | 14 | 68 |
| 2 | DW678 od wspólnej komórki DW669 do Łupianki Starej `(-10,-7)` | 13 | 81 |
| 3 | DK65 z Moniek, pierwsze 11 komórek do `(-19,18)` | 11 | 92 |
| 4 | DK65 dalej do węzła docelowego w Grajewie `(-24,25)` | 12 | 104 |
| 5 | DK8 od zachodniego szwu `dk8-korycin-01` do `(-2,11)` | 11 | 115 |
| 6 | Pozostałe 5 komórek DK8 do Korycina `(-3,15)` i 8 DW676 do Supraśla | 13 | 128 |
| 7 | DW670 po etapie 3, 11 pierwszych nowych komórek po odjęciu wspólnych z DK65, do `(-9,20)` | 11 | 139 |
| 8 | DW670 dalej do okolic Suchowoli `(-3,24)` | 10 | 149 |
| 9 | DK19 S warunkowo po audycie, do `(5,-10)` w szkicu | 14 | 163 |
| 10 | DK19 S warunkowo, do Bielska `(2,-21)` w szkicu | 14 | 177 |

131 wskazań tras daje 123 unikalne komórki. Poza 28 warunkowymi komórkami DK19 jest 95 komórek do dalszej weryfikacji. W rzeczywistym repozytorium **54 → 54** kafle. Żadnej z komórek planu jeszcze nie utworzono.

## Dane do uzupełnienia przez lidera

Lokalnie są katalogi trzech warstw powiatowych (BDOT10k, LoD1 i LoD2) dla 2002, 2008 i 2061. Zweryfikowano obecność katalogów, a pokrycie rastrów zbadano ich zasięgami przestrzennymi. Dwa pliki ortofoto odpadły na sprawdzeniu CRS lub zasięgu. Procenty dotyczą powierzchni nowych komórek i są górną granicą wynikającą z prostokątów plików. Weryfikacja pikseli NoData, aktualności i dostępności konkretnych arkuszy pozostaje otwarta.

| Korytarz | Lokalny NMT / ortofoto | Co doliczyć do listy danych |
|---|---:|---|
| DW669 | 33,7 / 21,2% | Brakujące arkusze. BDOT/LoD dla 2002 i 2061 są lokalnie. Zdjęcia lub pomiary prześwitów. |
| S8 W | 20,4 / 20,4% | Brakujące arkusze przy S8 i DW671. BDOT/LoD dla 2002 są lokalnie. Potwierdzenie oznakowania mostu i placu od południa. Poszerzenie okna ekstrakcji OSM wg ADR 0288 dla zachodnich kafli. |
| DW678 | 5,7 / 0,0% | NMT i ortofoto oraz pakiety BDOT/LoD 2013 tam, gdzie poligon powiatu nachodzi na komórkę. 2002 i 2061 lokalnie. |
| DK65 N | 5,4 / 5,4% | Prawie cały pas NMT/ortofoto, pakiety BDOT/LoD 2004 dla północnej części. 2008 lokalnie. Uzupełnienie zasięgu PRG przed rozpisaniem arkuszy. |
| DW676 | 17,5 / 17,5% | Brakujące arkusze, 2002 i 2061 lokalnie. Zdjęcia lub pomiary placu i wjazdu w Supraślu. |
| DK8 N | 8,3 / 8,3% | Brakujące arkusze oraz lokalnie brakujące pakiety BDOT/LoD 2011. 2002 i 2008 lokalnie. |
| DW670 | 4,5 / 4,5% | Brakujące arkusze po odjęciu wspólnego odcinka DK65. Uzupełnić PRG na wschodzie, potwierdzić udział 2011 przy Suchowoli i dołączyć brakujące pakiety powiatowe. 2008 lokalnie. |
| DK19 S | 4,4 / 4,4% | Dopiero po wyborze przebiegu. Uzupełnić PRG na południu i sprawdzić udział powiatu bielskiego 2003 przed doborem BDOT/LoD. 2002 i 2061 lokalnie. Zdjęcia znaków oraz przebiegu skrzyżowań. |

1. Dla zatwierdzonej partii wykonać inwentaryzację arkuszy po komórkach i szwach. Pobierać brakujący **NMT 1 m** ze spójnym rokiem na styku z istniejącym kaflem oraz ortofoto referencyjne i NMPT dla trudnych przejazdów, obiektów oraz ścian lasu. Rozbieżność pomiędzy seriami NMT dokumentować i mierzyć na szwie według ADR 0209 i 0275.
2. Uzupełnić **PRG powiatów**, pakiety **BDOT10k** i dane budynków **LoD1/LoD2** dla powiatów przeciętych przez zatwierdzony ślad. Lokalny PRG pokrywa 39,6% komórek DK65, 51,1% DW670 i 49,0% DK19. Reszta przynależności jest `UNVERIFIED` do rozliczenia z pełną geometrią.
3. Przypięty PBF zawiera geometrię ośmiu szkiców. Nowszy wycinek OSM rozważyć osobno dla zmienionej organizacji ruchu lub brakujących tagów po uzgodnieniu nowej migawki. Dane o naciskach osi, masie i skrajni potwierdzić na znakach i w informacjach zarządcy. Dokumentować źródło i licencję w manifestach. W tym zadaniu niczego nie pobrano.

## Część techniczna

- `region.yaml` i `tile_graph.json` mają identyczne 54 identyfikatory i 54 granice. Graf ma 45 portali i 8 opisanych korytarzy. `route_links.json` ma 17 linków i 5 korytarzy. Białystok–Tykocin, Białystok–Dojlidy DK19 i Białystok–Wasilków mają odpowiednio 28, 7 i 5 kafli oraz puste pola `missing`. Dwa wpisy S8 wskazują `s8-06…12`. Trzy dodatkowe komórki DW671 do Tykocina pochodzą z pomiaru i planu ADR 0288. Obecność granicy, portalu, linku i sceny w buildzie to odrębne warunki.
- Pomiar wykorzystuje **EPSG:2180**, linie ways OSM i wspólne węzły. Uwzględnia odcinki ze wskazanym numerem, łącznice i ronda oraz lokalne połączenia w węzłach Jeżewa i na południu DK19. Odrzucono drogi `construction` i `proposed`. Graf jest nieskierowany i służy wycenie. Skręty, kierunkowość, dostępność obu jezdni i parametry przejazdu zestawu pozostają `UNVERIFIED`. Odcinki w komórkach już istniejących odjęto od nowego dystansu. Nawet krótki przekrój narożnika powyżej 1 cm liczy się jako komórka. Przed wdrożeniem sprawdzić korytarze narożne i dodatkowe kafle kontekstu.
- Pas **±500 m** od osi to `WORKING_VALUE`. Przecięto go z nowymi komórkami. Powierzchnie terenów są sumą unii geometrii w danej klasie. Las to `landuse=forest` lub `natural=wood`, osadnictwo przybliża `landuse=residential`. Liczba budynków zlicza punkty reprezentatywne obrysów we wszystkich nowych komórkach. Miary opisują nakład generatora w przybliżeniu. Trójkąty, pamięć i wydajność nowych kafli są `UNVERIFIED`.
- Cele są odrębne według typu elementu i identyfikatora OSM. Oddzielne wpisy punktu i obrysu tego samego obiektu mogą zwiększyć wynik. Magazyny to `building=warehouse` lub `industrial=warehouse|logistics`. Zakłady to `man_made=works`. Przemysł korzysta z `landuse=industrial`. Wskaźniki HGV to `hgv=yes|designated` lub `fuel:HGV_diesel=yes` przy `amenity=fuel`. W pasach brak rekordów parkingu ciężarowego według użytego filtra. Kompletność tagów jest `UNVERIFIED`. Każde wdrażane zlecenie wymaga sprawdzenia obu bram, nośności i skrajni, promienia skrętu, miejsca na cofanie lub zawrotkę oraz wyjazdu zestawu. Firmy w grze otrzymują fikcyjne nazwy.
- Pętla kontrolna wdrożenia po decyzji lidera obejmuje wygenerowanie grafu kafli, portali, linków i wpisów GPS, przejazd przez każdy szew w obie strony, sprawdzenie śladu zestawu oraz cztery bramki GIS. Ciężkie operacje pod slotem. Potem dowody High w `clear` i `overcast` oraz przegląd PNG. Dla S8 kontrolować kierunkowość węzła Jeżewo, obie jezdnie i alternatywę powrotu bez przeprawy.
- Źródła mapy i pomiaru to lokalny PBF ODbL (© OpenStreetMap contributors), lokalne dane GUGiK oraz wersjonowane pliki projektu. Odtworzenie z katalogu worktree przez `wgpy.cmd`, kolejno `ekstrakcja.py`, `lacznice.py`, `pomiary.py`, `mapa.py`. Wszystkie skrypty są w katalogu raportu. Tymczasowe wyciągi `osm-*.json` odtwarzają się lokalnie.
- **Bramki GIS: 61 PASS, 1 FAIL** w 75,29 s. `test_hero_bridge.py::test_asset_matches_spec` porównuje inne SHA-256 specyfikacji i metadanych wiaduktu. Obie wartości są identyczne w commicie bazowym i w worktree. Dowód w [gis-baza-hash.txt](gis-baza-hash.txt). Pozostałe trzy bramki przeszły.
- **Zakres zmian:** `STATUS.md` i pliki raportu, dowodów oraz skryptów w `artifacts/codex-road-synthesis-s25/`. Przejrzano PNG mapy. Unity, build i visual-qa w silniku pozostały poza zakresem tego researchu. Odczyt historii `main` nie wykazał powiązanych raportów badawczych gotowych do włączenia. Ranking powstał z własnych pomiarów lokalnych.
- **Następny krok lidera:** z katalogu repo wykonać `git diff --stat ee4fb1023..codex-road-synthesis-s25` i przejrzeć etap 1. Przed definicjami komórek wybrać plac na południowym brzegu Narwi i zlecić kontrolę dwóch przebiegów HGV, DW669 oraz od węzła Jeżewo do placu. Osobno uzgodnić synchronizację specyfikacji i assetu wiaduktu w gałęzi integracyjnej.
