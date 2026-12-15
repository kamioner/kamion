# ADR 0506 — Kolno, podlaskie-059-112

Status roboczy. Karta 121, plan 366, siatka ADR 0203 (-41,12), pipeline ADR 0166. Wlot W do uzgodnienia z liderem. Brak bazowego przejazdu i gotowych par w tej rewizji.

## Decyzja

Trasa kontrolna prowadzi DK63 z zachodu na południe przez dwa ronda. Osobne południowe jezdnie wymagają różnych punktów odbioru. W EPSG:2180 W (693003, 620711.771) way 97516054, S wyjazd (694936.545, 619775) way 1314244059, S wjazd (694945.800, 619775) way 1314244058. Wymagany kontekst sąsiadów. Nie przesuwamy osi, by ukryć brak pokrycia skrajnych próbek na pojedynczym kaflu.

Graf kierunkowy W–S 2219,854 m, S–W 2223,872 m. Powrót obejmuje primary 1198047272 bez ref. OSM podlaskie-261108 © OpenStreetMap contributors ODbL. Trzy no_u_turn, only_straight_on z 292659473 na 1209541547 zgodne z jazdą na wprost. Na 59/83 krawędzi ref 63 maxaxleload=10. Bez potwierdzenia nacisku konkretnego zestawu i znaków przejazd ciężarówki UNVERIFIED.

GUGiK 2006, NMT 2025 PL-EVRF2007-NH, orto 2024. Bez ręcznej hali paszowej, ponieważ nie potwierdzono funkcji i lokalizacji wzorca 01. Zachowano obrysy generatora. Kamery i rozmiar okien QA WORKING_VALUE.

## Konsekwencje

Przed dopuszczeniem startu sprawdzić pokrycie szwów z 058-112 i 059-111 w obu LOD, zamknięcia S i E oraz trzy kadry High ponad 2 mln trójkątów. Wymagany odbiór Win64. Dowody w artifacts/tile-podlaskie-059-112-s25/WYNIKI.md.
