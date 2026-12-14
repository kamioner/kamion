# Wysokie Mazowieckie | ruch ciężki

![Plan](mapa.png)

Źródło geometrii i tagów [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, eksport 14.12.2026. Plik osm.csv udostępniony na ODbL 1.0. Odtworzenie z katalogu badań w PowerShell (bieżący stan danych może być inny):

~~~powershell
curl.exe -fL 'https://api.openstreetmap.org/api/0.6/map.json?bbox=22.47,52.897,22.55,52.935' -o export.json
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd mapa.py export.json
~~~

## Kolejność budowy

1. Od Zambrowa DK66 dociera do zachodniego włączenia al. Samorządu Terytorialnego. Dla ciężarówek zbudować najpierw łuk zachodni i południowy tej alei, przecięcie Ludowej i powrót przez al. Niepodległości na DK66. Z Ludowej odtworzyć dojazd do strefy A. [Miasto](https://wysokiemazowieckie.pl/inwestycje-drogowe/) oraz [urząd wojewódzki](https://www.gov.pl/web/uw-podlaski/otwarcie-tzw-malej-obwodnicy-wysokiego-mazowieckiego) potwierdzają funkcję małej obwodnicy i obsługę mleczarni. To sugestia trasowania w symulatorze. Nie zakładać nakazu objazdu.
2. Zachować równoległą oś DK66 przez Zambrowską i 1 Maja oraz wschodnie odgałęzienie DW678 przez Warszawską. Ronda odtwarzać z geometrii, grupując fragmenty o wspólnej nazwie (np. Paderewskiego). Na zachodzie rozróżnić węzeł przy zakładzie od skrzyżowania obu numerowanych dróg.
3. Połączyć lokalne drogi z punktami A–C dopiero po kontroli bram i znaków. F wskazuje 7 węzłów amenity=fuel, w tym 1 Maja 28. Nie potwierdzono gabarytów stanowisk TIR ani liczby niezależnych stacji.

## Ograniczenia z eksportu

osm.csv zawiera identyfikatory, linki, średnie współrzędne wierzchołków i surowe tagi. Liczone są obiekty ze środkiem w prostokącie eksportu, także poza granicą administracyjną. Znaki blisko siebie mogą nakładać się na mapie. Dane służą wyłącznie do modelowania gry.

- maxweight 2,5 t na 8 odcinkach i 3,5 t na 14. Sprawdzić m.in. Leśną, Edmunda Pawłowskiego, plac Odrodzenia i Armii Krajowej. Nie rozszerzać zakazu na całą ulicę.
- Na 31 odcinkach DK66 widnieje maxaxleload=10 (nacisk osi w tonach). Aktualność prawna UNVERIFIED. Nie wpisywać do pola masy całkowitej.
- hgv=no przy trzech znakach B-5, direction=forward, węzły 2993082904, 2993083591 i 2996179110. Nie blokować automatycznie obu kierunków.
- Brak maxheight w badanym wycinku. Skrajnia i ewentualne wyjątki UNVERIFIED. Eksport nie obejmuje oceny relacji zakazów skrętów.

## Pierwsze zlecenia

| Punkt | Potwierdzony adres | Scenariusz do zaprojektowania |
|---|---|---|
| A | [Mleczarnia, Ludowa 122](https://mlekovita.com.pl/oddzialy) · [obrys](https://www.openstreetmap.org/way/295711633) | Cysterna spożywcza do stanowiska przyjęcia mleka. Osobna trasa dla chłodni, cofanie do doku i wyjazd na małą obwodnicę. |
| B | [Hurt i detal materiałów budowlanych, Długa 101](https://www.rolteks.com.pl/) · [obrys](https://www.openstreetmap.org/way/295708214) | Palety z zaprawą i tynkami, boczny rozładunek na placu, powrót z pustymi paletami. |
| C | [Szpital, Szpitalna 5](https://www.openstreetmap.org/way/282476778) | Mniejszy samochód z dostawą pralniczą na zaplecze. Pozostawić wolny dojazd do wejścia głównego. |

Układ ramp, manewry i ładunki są propozycjami do gry. Współrzędne bram, dopuszczalne zestawy i rzeczywiste kierunki dostaw są UNVERIFIED. Nazwy i znaki handlowe pozostają wyłącznie w źródłach.

## Jak czytać typologia.csv

Kolumny typ, subtype i roof_shape odpowiadają ADR 0238 i tools/worldgen/streetscape/typology.py. To tabela badawcza do kalibracji, bez automatycznych zmian generatora. n_osm to liczba obrysów way danego building z konkretnym building:levels w pełnej odpowiedzi API map, łącznie z obrysami przecinającymi krawędź. Nie jest to rozkład wszystkich budynków miasta. Przykładowo 208 z 263 opisanych domów ma dwie kondygnacje. Brak danych o liczbie kondygnacji nie oznacza parteru.

Wysokość całkowita w metrach, kolor sRGB i kształt dachu to WORKING_VALUE dla makiety. Również warianty kamienica i wielka_plyta określają tylko proponowany wygląd. Przed generacją zastąpić parametry wymiarami LoD1/LoD2 i funkcją BDOT10k. Brak tagów roof:shape w tym eksporcie. Kościoły i instalacje technologiczne mleczarni wymagają oddzielnych brył na podstawie pomiarów. Ewentualne wyjątki zapisać jako authored_overrides.

## Referencje fotograficzne

Źródłem opisów jest [Wikimedia Commons](https://commons.wikimedia.org/wiki/Category:Wysokie_Mazowieckie). Użyto commons_candidates i commons_category_candidates z tools/refs/open_sources.py, punktu 52.916, 22.510 i promienia 3000 m oraz kategorii miasta. Pozostawiono CC BY i CC BY-SA po filtrze Restrictions. Openverse zwrócił HTTP 401, a z zapytań do Panoramax i KartaView nie uzyskano dodatkowych kandydatów.

Numery odpowiadają nazwom plików w attribution.csv. Kolumna page_url prowadzi do strony autora i licencji danego zdjęcia. LOCAL oznacza zweryfikowany plik JPEG z sumą SHA-256, REMOTE oznacza sam wpis źródłowy. Brak współrzędnych oznacza brak pozycji w wynikach wyszukiwania. Zdjęcia mają służyć jako referencje. Nie przenosić znaków handlowych ani napisów do gry.

| Numery | Materiał i zastosowanie |
|---|---|
| 54, 58 | DW678 oraz zestaw znaków D-2 i A-7. Porównać ustawienie słupka i przekrój ulicy. |
| 28, 34, 39, 41, 46, 40 | Przy Ludowej rozdzielić zakład, biuro i ruch ciężarowy. Nie wyprowadzać geometrii ramp z samej obecności pojazdu. |
| 26, 20, 21, 23 | Dawny kontekst dworca, rzeki Brok i rynku. |
| 11, 13, 00, 03, 17, 27, 33 | Urząd miasta, starostwo, dom kultury, urząd skarbowy, szkoła, pływalnia i szpital. |
| 01, 38, 02, 25, 48 | Kościoły, parki i panorama. |

Odtworzenie brakujących zdjęć z katalogu głównego worktree:

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd research/podlasie/wysokie-mazowieckie/zdjecia.py
~~~

### Wnioski po obejrzeniu zdjęć

- 54 pokazuje wlot DW678 z trawiastym poboczem, kreską krawędziową i niską halą w tle. Kadr 23 daje inny przekrój ulicy w centrum, z krawężnikiem, chodnikiem i strzałkami na pasach. 58 dokumentuje wspólny słupek dwóch znaków.
- 39 i 41 pokazują pionowe niebieskie zbiorniki, niski korpus z pasem okien, ogrodzenie i osłonięte stanowiska. 28 i 34 wiążą błękitną bryłę z wysokim kominem. W 46 jest osobne jasne wejście administracyjne z przeszkleniem. Dla tej strefy zachować różnicę wysokości i kolorów zamiast powtarzać szarą halę.
- Na 11 widać jasny urząd z przeszklonym szczytem, na 00 kremowy budynek z czerwonym dachem, na 13 jasną elewację z ciemnym cokołem. Wariant płaski z tabeli nie pasuje do frontu urzędu. Przy 27 widać łukowe przekrycie pływalni i postój aut przy ogrodzeniu.
- 01 i 38 dają dwa różne punkty orientacyjne, jasną bryłę z kopułą i ceglany kościół z wieżą. 48 pokazuje polną drogę na przedpolu miasta. 20 to koryto Broku, bez czytelnej konstrukcji wiaduktu.
- W zestawie brak jednoznacznych zbliżeń DK66, rond, wiaduktów, domów jednorodzinnych, bloków, osobnej bazy przewoźnika, stacji i parkingu TIR. Kadr 40 potwierdza obecność zestawu ciężarowego. Nie wystarcza do wyznaczenia stanowisk postoju.
