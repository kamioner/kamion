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
