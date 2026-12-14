# ADR 0390 — DK19 w podlaskie-105-093

Propozycja, 14.12.2026. Siatka ADR 0203 (5, −7), EPSG:2180 [787211 580863 789259 582911], kotwica [788235 581887], TERYT 2002 / 2002143. Z = 158,72 m, NMT 2025 PL-EVRF2007-NH.

Zgodnie z ADR 0166 wyznaczamy trasę kontrolną od północy do wschodu. Wyjście na południe omijałoby DK19. Przecięcia osi z granicą po przycięciu do bbox to [788181.86, 582911] i [789259, 581973.02]. Graf pomocniczy odcinków way 405331575 i 1266303325 łączy je w obu kierunkach przez węzeł 1426510077 na dystansie 1430,60 m. Źródło © OpenStreetMap contributors, ODbL, Geofabrik podlaskie-261108.

Zachowujemy do kontroli oba szwy, zmianę way i 14 styków z innymi drogami, w tym dwie ścieżki piesze. Rozmiar widoku QA 90 m to WORKING_VALUE według wzoru Krywlany. Oba way mają maxaxleload=11.5 i maxspeed:hgv=70. Brak jawnego oneway i relacji restriction w odczycie. Przed odbiorem sprawdzić profil pojazdu, KRTG, dojazdy z bramami, graf po filtrach i wysokości obu szwów. Kafel przejazdowy według grafu generatora.

## Wynik kontroli

Oba kierunki po 15 węzłów. KRTG v2 ma 81 dwukierunkowych krawędzi, 14 z ograniczeniami. Skręty bez danych OSM pozostają UNVERIFIED. Zachowujemy 12 włączeń drogowych i odrębne składowe lokalne zgodnie z danymi. Nie dodajemy łączników przez działki.

Trasa N→E 1431,0 m bez trafień i braków powierzchni. E→N 1430,1 m bez trafień, próbki 0 i 715 poza bbox (E +1,318 m, N +1,157 m). Odbiór wymaga sąsiednich nawierzchni oraz przejazdu w playerze. Raport i rendery w artifacts/tile-podlaskie-105-093-s25/WYNIKI.md.
