# ADR 0527 — Krynki, pole graniczne podlaskie-120-107

Propozycja do decyzji lidera. Siatka ADR 0203 (20, 7), EPSG:2180 [817931,609535,819979,611583], kotwica [818955,610559]. Zachować pełny kwadrat i jawnie rozróżnić pokrycie terenu od zasięgu polskich danych administracyjnych.

## Granica

PRG 2011 pozostawia 7832,21 m² w narożniku NE. Po tolerancji 2 m funkcja powiat_shares nadal odrzuca 7434,70 m². W GPKG 2011 suma ADJA_A obejmująca Polskę i osobno ADMS_A Krynek pozostawiają po 7797,70 m². Powierzchnia miejscowości wynosi więc 4 186 506,30 m². To granica państwa w samym polu. Nie rozszerzać powiatu ani globalnej tolerancji. Proponuję wyjątek ograniczony do tego ID z maską Polski i kontrolą danych poza maską. Do zatwierdzenia pozostają wspólny walidator, coverage.csv i zakres OSM. Bez tych zmian nie przypinać wejść.

## Wlot

Proponuję W Sokólska 509618273 (817931, 610593,18) ↔ S 41552574 (818795,25, 609535). Graf pomocniczy OSM daje 1436,74 m W→S i 1652,98 m S→W. Zweryfikować osobno powrót ulicami lokalnymi, promienie skrętu i kolizje wg ADR 0166. Północny 121121308 ma access i vehicle agricultural w obu kierunkach. Nie wyznaczać tam tranzytu. N i E mają tylko przecięcia track w badanym wyciągu. Szwy W 119-107, S 120-106, N 120-108, E 121-107 czekają na porównanie sąsiadów.

## Odbiór

Po stagingu sprawdzić w orto promieniste wloty placu Jagiellońskiego, drzewa w środku, osie widokowe i cofnięte budynki gospodarcze. Bez potwierdzenia nie przypisywać typologii. Dowody w artifacts/tile-podlaskie-120-107-s25.

## Kontrola po wznowieniu

Na c1e04cd0b karta 142 pozostaje w blocked81-160.csv. CheckOnly zwraca „No approved coverage”. Węzły wszystkich 15 ways z obu wariantów i próbek DW676 są obecne w PBF. Filtr nodes.py nie wykrył na nich ani na ways jawnych tagów ograniczeń HGV, gabarytów, barier lub budowy. Kierunkowość ronda wynika także z junction=roundabout. Wynik dotyczy wyłącznie wyciągu podlaskie-261108. Do czasu decyzji o masce i wlocie W–S pozostaje wariantem roboczym.

## Kontrola karty 142 na c39f0b5f9

Plan DW676 1615,2 m zgadza się z sumą siedmiu odcinków secondary i residential po zaokrągleniu do 0,1 m. Wszystkie ref=676 dają 2264,62 m. Różnicę wyjaśniają dwa track (121121308 – 430,90 m i 509622982 – 218,49 m, audit.log). Długość z planu nie potwierdza dostępności tranzytu na północ.

W blocked81-160.csv wpisano 4/4 arkusze obu warstw, 0 braków na 4 464 769 węzłów NMT i 67 108 864 piksele orto. Są to pomiary prep3. Kontrola CheckOnly wciąż odrzuca ID przed weryfikacją lokalnych plików. sources.authored.json zachowuje blokadę PRG. Nie zmieniono zasięgu OSM.

## Wznowienie 18.12.2026 po 215d071ef3

Z audit.log wyodrębniono 34 punkty przecięcia 32 dróg OSM z obwodem pola (seams-215d.csv, EPSG:2180). W ma 20 punktów, S 3, E 5 i N 6. Way 168385549 przecina S i E, a 499917568 N i E. To liczby przecięć geometrycznych. Nie potwierdzają przejezdności ani zgodności grafów sąsiadów. Wlot W–S nadal do decyzji lidera.

Karta 142 pozostaje w blocked81-160.csv. CheckOnly odrzuca ją w scripts/stage-podlasie.ps1 w wierszu 19. W ośmiu ścieżkach manifestów brak plików (inputs-215d.log zawiera oczekiwane SHA). Raport prep3 wskazuje cache w innym worktree, poza zakresem zlecenia. Potrzebne zatwierdzenie maski granicy i zakresu OSM przez lidera, obsługa wyjątku w walidatorze, wpis coverage.csv i prywatna kopia wejść.

## Prep6, 19.12.2026

Na 1d4ce4c97d w cache F:\kamion-archiwum\cache-prep\podlaskie-120-107 zweryfikowano rozmiary i SHA-256 12/12 plików względem indeksu prep6 (568 680 066 B). Poprzedni brak plików nie dotyczy tego cache. Nadal brak zgody w coverage.csv. Przed stagingiem lider musi rozstrzygnąć maskę PRG/BDOT, zakres OSM i zapewnić izolację derived. Dowody w artifacts/tile-podlaskie-120-107-r2-s25.

## Wynik r3 po ADR 0960

Blokada historyczna rozwiązana. PRG A00 pozostawia poza Polską 7797,67 m² w pasie 200 m. Kontynuacja NMT obejmuje 18 923 węzły z marginesem. Graf i budynki mieszczą się w Polsce. W–S 23 węzły, powrót 20. Eksport 718 punktów. Odbiór warunkowy do kontroli dwóch par zamknięć W, szwów i playera.

Środek ronda wypada poza zakresem wyszukiwania surface_at. Do odtworzenia użyć prywatnego camera0527.py z artifacts/tile-podlaskie-120-107-r3-s25/ zamiast bezpośredniego wejścia build_world.py. Tylko dla kamery nad rondem przy braku dopasowania pobrać wysokość w najbliższym wierzchołku pierścienia, bez przesunięcia celu XY. Wspólną poprawkę integruje lider. Pomiary i komenda w WYNIKI.md w tym samym katalogu.
