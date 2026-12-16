# 0466 — Łomża, podlaskie-065-099

Propozycja do uzgodnienia z liderem. Dla pola ADR 0203 (-35, -1), EPSG:2180 [705291,593151,707339,595199], przyjmujemy roboczo DW645 od południa do zachodu. Origin 706315,594175. Wysokość PL-EVRF2007-NH UNVERIFIED do budowy z przypiętego NMT 2025.

## Decyzja o wlocie

Osobne jezdnie wymagają osobnych punktów powrotu. Pomiar osi po przycięciu do pola z podlaskie-261108 © OpenStreetMap contributors, ODbL.

| Kierunek | Start E,N i way | Koniec E,N i way | Długość |
|---|---|---|---|
| S → W | 706589.279,593151 (150737795) | 705291,594038.557 (341872594) | 1857,520 m |
| W → S | 705291,594024.400 (772559125) | 706573.471,593151 (391958653) | 1796,498 m |

S → W ma na całej ścieżce maxaxleload 11,5 t. Przy 6611061373 przechodzi z 704074391 na 1483115857. Zakaz skrętu w lewo dla HGV (20262734) dotyczy 704074390. W → S na 772559125 i 760399348 obowiązuje według OSM 10 t/oś. DW677 na W (705291,594691.908, way 264453330) ma ruch dwukierunkowy i hazmat=no. Brak drugiego przecięcia DW677. W przebadanych drogach highway brak highway=construction. Stan w terenie, ograniczenia węzłowe i legalność konkretnego zestawu UNVERIFIED.

## Warunki odbioru

Sprawdzić graf i relacje skrętów po ingest, osobno oba kierunki. Porównać W z 064-099, S z 065-098, E z 066-099 i N z 065-100. Punkty QA i kadrowanie WORKING_VALUE. Przed zastosowaniem wm11 potwierdzić funkcję i obrys w BDOT10k i na orto. Potrzebny odbiór Win64, kolizji, streamingu i wydajności.

## Wynik GIS 16.12.2026

Przyjęto roboczo S → W. Graf potwierdza połączenie w obu kierunkach (32 i 29 węzłów). Eksport S → W ma 928 punktów i 1855 m. Ograniczenia OSM zmapowano dla 17/19 relacji. Legalność zestawu pozostaje UNVERIFIED.

Na W zgodność 20/20 par way i N z 064-099 wraz z klasą, kierunkiem i pasami. Dla samodzielnego importu przyjęto setback_m 8 m na 287169485 w world_edge.authored.json (WORKING_VALUE). Przy domyślnym ustawieniu odstęp od zapory 87497303 wynosił 0,49 m przy kącie 39°. Po korekcie symulacja ADR 0295 rozwiązuje wszystkie cztery pozostałe przecięcia. Wymaga sprawdzenia RoadY i konfliktu 238234228/85522888 po stronie sąsiada w Unity.
