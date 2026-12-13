# Białystok Skorupy — DO POPRAWY

Odbiór częściowy według ADR 0361. Nie aktywować zlecenia. Wyniki generacji dotyczą prywatnego stagingu sprzed scalenia ef9615067.

## Co blokuje odbiór

1. [Teren](terrain.log) odtworzony, 784 krawędzie, 3638 budynków. [build_world](world.log) ukończony w 9478,1 s. Na dysku 130 GLB. [Eksport](reexport.log) zgodny SHA256 z kopią. Pierwszy [import High Win64](import.log) przerwany na materiałach. Ponowna próba czeka na heavy. VQA, przejazd i FPS UNVERIFIED.
2. [Testy przed generacją](retest.txt) 150 PASS i 3 FAIL, tak jak [wcześniej](pytest.txt). Mediana 1,38 → 1,37 m dla odpowiednio 57 640 i 57 969 rekordów przy BASE_M 1,50 m. To znany problem typologii 0238 poza kaflem. Pozostałe trzy pliki budżetowe przeszły. Na DW678 skok wysokości 0,213 m i 5 próbek naczepy poza nawierzchnią.
3. Brak Skorup w aktywnym YAML i runtime JSON. Dla codex-bialystok-integ2-s25 pozostają trzy kandydatury z route_links.bialystok-candidates.csv. Sprawdzić kierunki i połączenia W Mickiewicza → Skorupy → N Pieczurki oraz osobny S Dojlidy-Kolonia. Przed aktywacją w katalogu i menu sprawdzić przejazd zestawu, ograniczenia HGV i zgodność zasobu Nav po eksporcie.

4. Z 42 ostrzeżeń spójności dróg 4 leżą na trasie. Węzeł n2203280918 ma strzałkę w lewo bez wyjazdu i urwany pas. W n1848555845 i n11985958965 sprawdzić kontynuację pasa. Generator wykrył też 6 ścian terenu powyżej 0,15 m, maksymalnie 1,128 m. To sygnały do oględzin. Potwierdzić dostęp HGV na podstawie oznakowania przed zmianą overrides.

## Pomiary

[Porównanie eksportu](export.txt) z gałęzi i skryptu export-route.py z przechwyceniem zapisu do [kopii](route_start.json). Pierwsza linia logu pokazuje logiczny cel skryptu. Bez zmian 51 węzłów, liczba próbek 1308 → 1309, długość łamanej 2615,446 → 2615,490 m. Koniec za granicą N o 1,704 → 1,699 m. Maksimum z logu dotyczy tych samych indeksów przy różnej liczbie próbek. Nie przycinać końca bez próby na obu siatkach. Ponowić route_obstacles na rondzie i końcu trasy ze względu na dwie próbki bez nawierzchni w poprzednim audycie.

[Szwy grafów](seams.md) i [pełne dane](seams.json) obejmują 31 dróg, 0 FAIL, 0 UWAGA i 6 wierszy przejść. W 18 dróg, w279872872 ma po obu stronach 142,29 m i jezdnię 8,5 m. N 7 dróg, w263787044 ma po obu stronach 151,58 m, przejście osi 0,5 m na 50 m i brak potwierdzenia szerokości w roads_qa Pieczurek. S 6 dróg poza trasą kontrolną. To kontrola statyczna.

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
