# ADR 0386 — DK19 w podlaskie-105-093

Propozycja, 14.12.2026. Siatka ADR 0203 (5, −7), EPSG:2180 [787211 580863 789259 582911], kotwica [788235 581887], TERYT 2002 / 2002143. Z w PL-EVRF2007-NH oczekuje na pin NMT.

Zgodnie z ADR 0166 wyznaczamy trasę kontrolną od północy do wschodu. Wyjście na południe omijałoby DK19. Przecięcia osi z granicą po przycięciu do bbox to [788181.86, 582911] i [789259, 581973.02]. Graf pomocniczy odcinków way 405331575 i 1266303325 łączy je w obu kierunkach przez węzeł 1426510077 na dystansie 1430,60 m. Źródło © OpenStreetMap contributors, ODbL, Geofabrik podlaskie-261108.

Zachowujemy do kontroli oba szwy, zmianę way i 14 styków z innymi drogami, w tym dwie ścieżki piesze. Rozmiar widoku QA 90 m to WORKING_VALUE według wzoru Krywlany. Oba way mają maxaxleload=11.5 i maxspeed:hgv=70. Brak jawnego oneway i relacji restriction w odczycie. Przed odbiorem sprawdzić profil pojazdu, KRTG, dojazdy z bramami, graf po filtrach i wysokości obu szwów. Bez decyzji o kaflu kontekstowym do testu generatora.
