# codex-znaki-pobocze-s25 · 23.12.2026
Gałąź codex-znaki-pobocze-s25, kod 45937691fd. Bazę źródeł i testów helium 41534f38d5 przeniesiono w 06732eda77 bez merge. Bez push.
Generator sprawdza prawe pobocze przed węzłem, P-10 i linią, trójkąty road/apron, pełne tarcze i wyspy. Odrzuca brak miejsca. Po korektach sprawdza złożone modele i zgodność słupka z tablicą. Zmiany w zmiany.txt, w tym 3 jawne overrides.yaml.
[Załącznik 1, pkt 1.5, 2.2.8, 3.2.21](https://www.gov.pl/attachment/9a372081-6a9b-4843-9a39-8b38da07436d). Na ulicach 0,50–2 m od krawędzi do tarczy znaku. Przyjęty limit 25 m dla obu znaków, krok 1 m i zapas 3 m to WORKING_VALUE. Odległość od końca wlotu lub pozycji OSM przybliża odległość od drogi poprzecznej. Pełna zgodność prawna UNVERIFIED.
## Pomiar przed → po
33 kafle ofert 671→607 (A-7 590→530, B-20 81→77), kolizje 40→0. Knyszyn-s, dk65-02, Bojary i Dojlidy 128→132, kolizje 31→0.
Łącznie 799→739, w tym 22 wyprzedzające po zmianie. Jezdnia 70→0, tarcza 66→0, wyspa 1→0, suma unikalnych 71→0. Po źródle i kodzie ubyły 82, przybyły 22. Dodatkowy Knyszyn poza próbą 41→36 i 4→0, zostały 4 wloty ronda z A-7.
Maczka n3145340766 przesunięty o 15,24 m, Kleeberga n3144201322 o 12,50 m przed zebrę i n7360309971 o 11,95 m, Jeroniki n8267572947 o 11,21 m. Dwa ostatnie błędy z orto nie przecinały starej siatki GLB.
Obejrzałem ortho.png (0–3 zgłoszenia, 4–15 losowanie z pozostałych, seed 25). Czerwony oznacza wcześniejsze pozycje tego źródła i kodu, turkus nową pozycję i kierunek lica. Cienie i korony drzew ograniczają ocenę m.in. 0, 7, 10. Czerń u góry 2 to granica kafla.
ortho-pass1.png i trzy pliki PNG z numerami węzłów dokumentują etap przed korektami. Wykluczono parking w Tykocinie dla obu źródeł, odsunięto znaki w Jeronikach i na Starosielcach. Industrial-C 18→8 wymaga przeglądu utraconych wlotów. Zachowano D-1 bez A-7.
## Zakres i odtworzenie
7 652 076 trójkątów z zapisanych High GLB na 37 kaflach, bieżący graf i tarcze, płaskie wysokości. JSON per kafel zawiera pozycje przed/po i konflikty w kolejności jezdnia, tarcza, wyspa. Przed oznacza generator helium przed ogólnym przesuwaniem mebli, dla gate3 pozycje autorskie. Nie jest to pomiar playera.
Bez Unity, pełnego build_world i zapisu do generated lub derived. UNVERIFIED po ponownej generacji, ogólnych korektach mebli, poza próbą i w High clear/overcast. Audyt odtwarza przejścia z punktów OSM, produkcja dodatkowo czyta stacje P-10. B-20 na murze Dojlid nie jest słupkiem.
tests.log 119 passed z czterema budżetami. Po zachowaniu D-1 ponowny audyt Industrial-C i gate3.log 41 passed (zestawy się pokrywają).
Odtworzenie z worktree przez cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/priority_sites_s25.py oraz drugi przebieg z argumentem knyszyn.
Lider po sprawdzeniu zależności helium powinien przebudować streetscape z przebudowa.txt (35 z 37, bez s8-05 i s8-10, plus Knyszyn), sprawdzić priority_dropped i wloty Industrial-C w High clear i overcast. Liczby per kafel w tiles.tsv.
