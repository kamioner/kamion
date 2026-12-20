# ADR 0967 — Przęsła linii napowietrznych w laboratorium KTL

19.12.2026, zlecenie `codex-ktl-q4-07-s25`. Luka D104 / ADR 0546 po rundzie jakości 3 i q4-01: na `dk65_polna` wróciły słupy i pylon, bez przewodów. Scena etapu 1–2 pokazuje linię napowietrzną.

## Decyzja

Laboratorium KTL (`tools/tilelab/wires`) składa przęsła z punktów KTL (`power_pole`, `pylon`) i grafu linii BDOT10k `OT_SULN_L` oraz OSM `power=line|minor_line`. Format kafla KTLR zostaje bez zmian, więc wersja generatora w manifeście nie rośnie i nie ma ponownego eksportu kafli. Sidecar `wires.bin` leży w `artifacts/` i nie wchodzi do budżetu 2 MB/kafel bez biblioteki.

Kolejność podpór: istniejące punkty KTL w promieniu `SUPPORT_SNAP_M` od linii, posortowane wzdłuż osi. Kolejne podpory dostają przęsło także powyżej `SPAN_MAX_M` — ten próg wstawia brakujące słupy w scenie, a w kaflu nie może zostawić dziury między dwoma słupami. Każdy koniec przęsła leży na podporze KTL (snap 0,05 m WORKING_VALUE). Łańcuchowa i zwis 0,015 jak `furniture.catenary_span`. SN: trzy przewody na poprzeczniku słupa 12 m. WN: sześć faz i odgromowy jak `furniture.power_lines`.

Skrajnia nad koroną drogi: 5,00 m WORKING_VALUE (PTB2022 § 80 dla A/S; klasa DK65 w tej karcie UNVERIFIED). Przęsło poniżej progu nie jest rysowane. W knyszyn-w najmniejszy zmierzony prześwit nad koroną wyniósł 9,653 m.

Shader laboratorium (`Lab/Wire`) powtarza wstęgę ≥ 1,2 px z `Kamion/World Wire`, w potoku built-in laboratorium. To nie jest player URP.

## Pomiar knyszyn-w

Kafel `detail.ktl` 1 940 119 B, SHA256 `ba695506e2936302048a7ff149915997f3f1e8cd751c2fb4124fb859d0e8d27a`. 260 słupów, 9 pylonów, 262 przęsła (7 WN, 255 SN), 0 zerwanych końców. Dwie krótkie linie BDOT przy południowym szwie mają mniej niż dwie podpory w kaflu i zostają bez przęsła.
