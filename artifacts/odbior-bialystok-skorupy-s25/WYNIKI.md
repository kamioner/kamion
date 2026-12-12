# Białystok Skorupy — DO POPRAWY

Odbiór częściowy na odbior-bialystok-skorupy-s25, ADR 0361. Brak podstaw do aktywacji zlecenia. Bez zmian kafla i plików wspólnych.

## Co blokuje odbiór

1. W worktree nie ma Data/raw/derived/bialystok-skorupy, w tym heightmap_2049.r16 i świata GLB. Manifest opisuje 64 fragmenty. Data/raw/derived jest junction. build_region odtwarza tam teren, build_world zapisuje także Data/Regions/bialystok-skorupy/generated, import-region wymaga GLB pod ścieżką derived. Oba miejsca zapisu wyłączone w zleceniu. Nie uruchomiono build_world, importu Win64 ani Unity. Przerwano oczekiwanie na heavy przed przydziałem. High clear i overcast przed/po, przejazd, kolizje i FPS UNVERIFIED.
2. [Testy GIS](pytest.txt) dały 150 PASS i 3 FAIL na wejściu. Spośród czterech plików budżetowych zawiódł test_typology_0238.py:524. Mediana dla 57 640 rekordów wszystkich regionów wynosi 1,38 m przy BASE_M 1,50 m, różnica 0,12 m przy wymaganej poniżej 0,10 m. W test_route_links_s23.py:250 i :292 odchylenie wysokości dw678-01 → dw669-wiadukt wyniosło 0,213 m wobec limitu 0,10 m, a dw678-06-to-krywlany ma 5 próbek prawej strony naczepy poza twardą nawierzchnią. Przekazać właścicielom typologii i DW678. Brak dedykowanego testu pytest Skorup.
3. Brak Skorup w aktywnym YAML i runtime JSON. Dla codex-bialystok-integ2-s25 pozostają trzy kandydatury z route_links.bialystok-candidates.csv. Sprawdzić kierunki i połączenia W Mickiewicza → Skorupy → N Pieczurki oraz osobny S Dojlidy-Kolonia. Przed aktywacją w katalogu i menu sprawdzić przejazd zestawu, ograniczenia HGV i zgodność zasobu Nav po eksporcie.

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

Udostępnić prywatne produkty Skorup z poprzedniej generacji lub dopuścić zapis do izolowanych derived i generated. Po uzgodnieniu łączników z integratorem pod heavy odtworzyć świat, eksport i import Win64, porównać obie pogody z kamer kontrolnych, sprawdzić obie jezdnie i szwy w playerze. Polecenia kontroli offline w STATUS.md.
