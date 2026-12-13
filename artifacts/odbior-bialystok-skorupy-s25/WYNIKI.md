# Białystok Skorupy — DO POPRAWY

Odbiór częściowy według ADR 0361. Nie aktywować zlecenia. Wyniki generacji dotyczą prywatnego stagingu sprzed scalenia ef9615067.

## Stan odbioru

1. [Teren](terrain.log) odtworzony, 784 krawędzie, 3638 budynków. [build_world](world.log) ukończony w 9478,1 s. Na dysku 130 GLB. [Eksport](reexport.log) zgodny SHA256 z kopią. Pierwszy [import High Win64](import.log) przerwany na materiałach. [Drugi import Win64 High](import2.log) OK po scaleniu. 64 fragmenty, w korytarzu 31. Importer raportuje 469,3 MB, w tym 417,2 MB siatek renderowanych. Brak opcjonalnego zdjęcia asphalt_detail_photo.
2. [Testy przed generacją](retest.txt) 150 PASS i 3 FAIL, tak jak [wcześniej](pytest.txt). Mediana 1,38 → 1,37 m dla odpowiednio 57 640 i 57 969 rekordów przy BASE_M 1,50 m. To znany problem typologii 0238 poza kaflem. Pozostałe trzy pliki budżetowe przeszły. Na DW678 skok wysokości 0,213 m i 5 próbek naczepy poza nawierzchnią.
3. Brak Skorup w aktywnym YAML i runtime JSON. Dla codex-bialystok-integ2-s25 pozostają trzy kandydatury z route_links.bialystok-candidates.csv. Sprawdzić kierunki i połączenia W Mickiewicza → Skorupy → N Pieczurki oraz osobny S Dojlidy-Kolonia. Przed aktywacją w katalogu i menu sprawdzić przejazd zestawu, ograniczenia HGV i zgodność zasobu Nav po eksporcie.

4. Z 42 ostrzeżeń spójności dróg 4 leżą na trasie. Węzeł n2203280918 ma strzałkę w lewo bez wyjazdu i urwany pas. W n1848555845 i n11985958965 sprawdzić kontynuację pasa. Generator wykrył też 6 ścian terenu powyżej 0,15 m, maksymalnie 1,128 m. To sygnały do oględzin. Potwierdzić dostęp HGV na podstawie oznakowania przed zmianą overrides.

## Pomiary

[Porównanie eksportu](export.txt) z gałęzi i skryptu export-route.py z przechwyceniem zapisu do [kopii](route_start.json). Pierwsza linia logu pokazuje logiczny cel skryptu. Bez zmian 51 węzłów, liczba próbek 1308 → 1309, długość łamanej 2615,446 → 2615,490 m. Koniec za granicą N o 1,704 → 1,699 m. Maksimum z logu dotyczy tych samych indeksów przy różnej liczbie próbek. Nie przycinać końca bez próby na obu siatkach. [Audyt GLB](obstacles.json) wykrył 0 przeszkód kolizyjnych i 0 wizualnych. Liczba próbek bez powierzchni spadła z 2 do 1. [Pomiar](trace.txt) wskazuje koniec trasy E +373,786, N +1025,699 m poza kaflem. Sprawdzić na siatce Pieczurek. Audyt nie bada toru wszystkich kół.

[Szwy grafów](seams.md) i [pełne dane](seams.json) obejmują 31 dróg, 0 FAIL, 0 UWAGA i 6 wierszy przejść. W 18 dróg, w279872872 ma po obu stronach 142,29 m i jezdnię 8,5 m. N 7 dróg, w263787044 ma po obu stronach 151,58 m, przejście osi 0,5 m na 50 m i brak potwierdzenia szerokości w roads_qa Pieczurek. S 6 dróg poza trasą kontrolną. To kontrola statyczna.

## Kontrola po scaleniu

[Osiem plików pytest GIS](final-tests.txt) dało 153 PASS, 5 SKIP, 0 FAIL. Żaden z czterech plików budżetowych nie zgłosił błędu. Prywatny staging zawiera świat Skorup. Pominiętych testów nie liczymy jako potwierdzenia naprawy DW678. [Skrypt](verify.ps1) uruchamia VQA i testy pod heavy z katalogu głównego worktree.

## High Win64, 1920 × 1080

Obejrzano zestawienia 13 PNG dla [clear](clear.jpg) i 13 dla [overcast](overcast.jpg). Oryginały PNG pozostają w lokalnych podkatalogach clear i overcast. Jedna wersja geometrii, bez zmian authored i bez osobnej serii sprzed generacji. Pogody nie oznaczają wersji przed i po. Brak przejazdu w playerze i pomiaru FPS.

W każdym zestawieniu od lewej referencja, clear, overcast. Zdjęcia [F05](https://commons.wikimedia.org/wiki/File:20230704_151032_July_2023_in_Bia%C5%82ystok.jpg) i [F42](https://commons.wikimedia.org/wiki/File:7271_rondo_Powstania_Styczniowego_August_2018_in_Podlaskie_Voivodeship.jpg) autorstwa Rakoon, Wikimedia Commons, CC0. Perspektywy różne.

![Zachód F05 i roundabout-03-above](O06-High.jpg)

Na zachodzie widać jasny pierścień i czerwone przejazdy. W obu pogodach wyspa wygląda jak trawnik. Na F05 widać też pas niskich krzewów.

![Wschód F42 i roundabout-04-above](O05-High.jpg)

Na wschodzie widać osobny prawoskręt. Zweryfikować oznakowanie wysepki i barwę przejazdu z poziomu kierowcy. Przy widoku z góry czerwony pas z F42 jest trudny do rozpoznania.

![Północ O11 i edge-north](O11-High.jpg)

Kamera skorupy-north trafia w drzewa. Zastępcza edge-north patrzy na inną część granicy, z pozycji E +223,7 m. O11 pokazuje przejścia, których ten kadr nie obejmuje. Potrzebna kamera na osi w263787044 przy załadowanych obu kaflach. Brak dowodu ciągłości w ruchu.

## Pary kontrolne

Po lewej ortofotomapa GUGiK 2024 z research/refs-bialystok-skorupy, po prawej ten sam wycinek 100 × 100 m z trasą z repozytorium (czarna) i świeżym eksportem (żółta). Linie w dużej mierze się pokrywają. Północ u góry. Źródło danych Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), graf © OpenStreetMap contributors ODbL. Bez renderów Unity.

![O06](O06.png)

O06 — wjazd od zachodu przecina czerwony przejazd i prowadzi południową stroną ronda.

![O05](O05.png)

O05 — na wschodnim rondzie tor biegnie przy obrzeżu wyspy. Sprawdzić tor wewnętrznych kół naczepy i nawierzchnię na wlocie.

![O11](O11.png)

O11 — koniec przy prawej krawędzi kadru. Widać tylko fragment dojazdu. Potrzebny kadr obejmujący obie strony szwu.

## Następny krok lidera

Integrator powinien uzgodnić łączniki z sąsiadami i ponowić próbę zestawem w Win64. Sprawdzić nawierzchnię na rondach, przebieg kół naczepy i północny koniec trasy.

