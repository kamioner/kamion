# ADR 0604 — Bobrowniki, podlaskie-124-100

Propozycja z 16.12.2026. Wstrzymać generowanie i pozostawić decyzję o kaflu kontekstowym liderowi.

Siatka ADR 0203 (24, 0), EPSG:2180 [826123,595199,828171,597247], kotwica [827147,596223]. Brak zatwierdzonego Z w PL-EVRF2007-NH. Karta 218 w Data/Plans/podlasie-s25/blocked161-260.csv ma 3 730 035 braków na 4 464 769 próbek NMT z buforem. sources.authored.json wskazuje 1 199 992 m² poza PRG/BDOT. Nie interpolować granicy ani nie zastępować źródeł typologią.

W wyciągu OSM podlaskie-261108 odcinki ref=65 mają łącznie 3331,515 m z równoległymi jezdniami. Jedyny punkt ref=65 na ramce to W [826123,595433.032] na way 699259146. Inne drogi primary wymagają osobnego sprawdzenia. Na 42 odcinkach 39 ma oneway=yes, 10 hgv=no i 10 hgv=designated. Most 151911635 ma access=no, motor_vehicle=yes i maxspeed=0. Uwzględnić relację 20192768 no_left_turn. Brak podstaw do zatwierdzenia przejazdu w obu kierunkach z tych danych.

Po zatwierdzeniu pokrycia przez lidera powtórzyć staging i pomiary, sprawdzić zachodni szew z podlaskie-123-100 i wyznaczyć trasę według ADR 0166. Dowody w artifacts/tile-podlaskie-124-100-s25/audit.log.

## Ponowny audyt 18.12.2026

Na W (X 826123) wszystkie 5 osi z seam.log karty 211 ma zgodne ID, klasę i XY po zaokrągleniu do 0,001 m w OSM karty 218. Dodatkowy track grade5 168384574 na Y 595802,103 nie występuje w tym zestawieniu. Sprawdzić filtr dróg przed odbiorem. PC TIR 699259138 na Y 595423,179 ma dwa pasy, hgv=designated i oneway=yes z zachodu na wschód. DK65 699259146 na Y 595433,032 ma dwa pasy i brak tagu oneway. Nie prowadzić powrotu pod prąd PC TIR. To porównanie źródeł, ciągłość grafu i ΔZ pozostają UNVERIFIED.

CheckOnly ponownie odrzucony. Dowody w audit18.log, west18.txt i stage18.log w katalogu zadania. Zachować blokadę do ponownego audytu pokrycia.

## Aktualizacja 19.12.2026 po ADR 0960

Blokada źródeł z 18.12 została zniesiona przez lidera. Odbiór GIS częściowy, player oczekuje. Z kotwicy NMT 136,84 m PL-EVRF2007-NH. W buforze i rdzeniu razem 734 734 próbki oryginalne, 2 424 570 GRID1, 1 305 465 kontynuacji PRG, IDW 0, braków 0. Rdzeń 2049², orto 8192², 64 chunki High i 64 Low plus far field.

DK65 od W do skrzyżowania 3940555975, 401 m. Pierwotne 827 m przecinało szlaban 279996617 na 818 m. Zachowano szlaban i skrócono trasę. Kontrola statyczna po zmianie bez kolizji i braków nawierzchni. Powrót sprawdzony w grafie z osobnej jezdni. Nie zatwierdzać przejazdu granicznego. Relacja 20192768 ma nieustalone from_way.

Szew W z kartą 211 ma 5 dróg, 0 FAIL, przejście na 390903465. DK65 ma 7,5 m i Z terenu 155,75 m z obu stron. Maksymalna różnica R16 na W 0,748 mm. Do kontroli w playerze pozostają para DK65 / PC TIR przed ResolveClosures, dwa ślepe zakończenia pasów na trasie i oznakowanie przejścia przy skrzyżowaniu. E/S/N bez produktów sąsiadów. Szczegóły w artifacts/tile-podlaskie-124-100-r3-s25/WYNIKI.md.
