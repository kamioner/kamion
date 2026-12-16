# ADR 0642 — Siemiatycze i Baciki, podlaskie-094-061

Karta 256, plan 505. Stosujemy ADR 0203 i 0166. Wybieramy trasę DW693 S–E po way 31581381. Droga 1754B na zachodzie łączy się z kartą 116 i pozostaje w grafie. Obie drogi są w składowej 42 węzłów. Nie łączymy sztucznie odciętej granicą sieci 837581663/664.

EPSG:2180, bbox [764683,515327,766731,517375], kotwica [765707,516351]. NMT 2025 PL-EVRF2007-NH, orto 2024, powiat 2010. Pin w sources.authored.json. Użyto build_region --offline-index oraz build_world --context --refresh-restrictions i export-route. Bez ręcznej zmiany obrysów i funkcji budynków.

Produkty generated i derived są prywatne w artifacts/tile-podlaskie-094-061-s25/private pod katalogiem dowodów lidera. Przed importem trzeba je uwzględnić w integracji. Szwy W i S zgodne geometrycznie, E i N oczekują. Odbiór Win64 oczekuje. Pomiary i odstępstwa w WYNIKI.md.
