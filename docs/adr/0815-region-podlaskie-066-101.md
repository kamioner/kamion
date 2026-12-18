# ADR 0815 — Podlaskie 066-101, karta 429

Status proponowany do odbioru GIS. Odbiór Win64 oczekuje.

Zgodnie z ADR 0166 i 0203 zachowujemy siatkę (-34, 1), EPSG:2180 [707339,597247,709387,599295] i kotwicę (708363,598271,122.86). Pin PL-EVRF2007-NH 2025 jest wspólny z W i S. Nie potrzeba fallbacku. Orto 2024 pokazuje budowę, dlatego nie przesuwamy osi OSM 261108 na przebieg tymczasowy. Nie przypisujemy typologii na podstawie przecięcia ADMS_A.

Trasa kontrolna DK64 wjeżdża z W (707339,598954.560), przechodzi rondem 1417881628 i wychodzi na S (708750.026,597247). Powrót używa osobnego wylotu W (707339,598944.341). DW668 łączy S (708588.294,597247) z E (709387,597910.551). Graf po wyłączeniu dróg 616113185 i 616113187 z access=no łączy te osie w obu kierunkach. Nie wprowadzamy skrótów do osiedli ani nowych zapór. Przejazd zestawu i zgodność z oznakowaniem wymagają weryfikacji.

Odtworzenie po stagingu z manifestów wymaga build_region.py --offline-index, następnie pod slotem heavy build_world.py --check-route oraz --context --refresh-restrictions, na końcu export-route.py, za każdym razem z --region podlaskie-066-101 przez wgpy.cmd. Dowody w artifacts/tile-podlaskie-066-101-s25/WYNIKI.md.
