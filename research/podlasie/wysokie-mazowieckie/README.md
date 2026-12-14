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
