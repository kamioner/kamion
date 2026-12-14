# ADR 0451 — Wiercień Duży, DK19 między 093-065 i 093-063

Status GIS sprawdzony, odbiór Win64 oczekuje. Siatka ADR 0203, pipeline ADR 0166. Pole (-7, -36) w EPSG:2180 ma kotwicę (763659, 522495, 173.74) i NMT 2025 PL-EVRF2007-NH.

Prowadzimy trasę po OSM 311317147 od północy do południa przez węzeł 353335085. Zachowujemy oba asfaltowe wloty 31581455 i 395688132 oraz przerwy między zagrodami na zachodzie. Orto 2024 potwierdza skrzyżowanie, ale poprzedza układ dróg przy budowie S19 na wschodzie. Nie otwieramy jezdni construction i nie korygujemy tam sieci ręcznie. Dziewięć relacji poza DK19 pozostaje poza KRTG. Wymagają kontroli po aktualizacji budowy.

Oba kierunki spójne, szwy N i S bez odchyłek osi i Z. Brak potwierdzenia skrajni i DMC. W playerze sprawdzić nawierzchnię poza końcami trasy oraz kadr route_s0468 (2 068 425 trójkątów High w estymacji). Odtworzenie przez stage-podlasie, build_region --offline-index, build_world --context --refresh-restrictions i export-route. Dowody i ograniczenia w artifacts/tile-podlaskie-093-064-s25/WYNIKI.md.
