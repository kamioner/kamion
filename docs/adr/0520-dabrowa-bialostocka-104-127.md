# ADR 0520 — Dąbrowa Białostocka, podlaskie-104-127

Status roboczy. Karta 135, plan 810, siatka ADR 0203 (4,27). Pierwszy kafel na tych krawędziach. Do potwierdzenia przez lidera wlot i odbiór Win64.

## Decyzja

Zgodnie z ADR 0166 eksportujemy roboczo DW673 S → N przez rondo 475464755. Trasa łączy dwa szwy jednej drogi wojewódzkiej bez korzystania z ograniczonej do 10 t Małyszówki Kolonii (736903112). DW670 wchodzi od W i ma wspólny odcinek z DW673 na N. Zachowujemy kierunki łącznic i ronda. Sześć uporządkowanych par wlotów przechodzi --check-route. OSM 261108 nie wykazał relacji zakazów ani budowy na trasie, aktualna legalność w terenie UNVERIFIED.

EPSG:2180 [785163,650495,787211,652543], kotwica [786187,651519,162.08], NMT 2025 PL-EVRF2007-NH, orto 2024, BDOT10k 2011 (powiat). Graf 109 węzłów i 128 krawędzi. Wloty S [786429.609,650495], N [786478.209,652543], W [785163,651805.671]. S → N 2468,22 m, N → S 2506,95 m. W obu kierunkach brak trafień przeszkód offline. Trzy próbki powrotne poza polem wymagają sąsiadów.

## Charakter miejsca

Otwarty wjazd między polami, zabudowa skupiona na wschodzie. Wzorzec o0/o1 ograniczony do potwierdzonego układu ulic z ogrodami i cofniętym kościołem. Orto i BDOT10k potwierdzają kościół przy [787155.325,651784.817]. Zachowano obrys i automatyczny wybór LoD1 18,52 m. LoD2 41,23 m wymaga sprawdzenia sylwety wieży. Bez ręcznej zmiany wysokości i szablonów zagród.

## Konsekwencje i odtworzenie

W prywatnym stagingu z manifestami prep3 użyć wgpy.cmd, build_region.py --region podlaskie-104-127 --offline-index, następnie pod heavy roads/build_world.py --region podlaskie-104-127 --context --refresh-restrictions i scripts/export-route.py --region podlaskie-104-127. Metadane generatora i GLB przekazane osobno w artefaktach zadania. Nie uruchamiać importu z samej gałęzi bez produktów. Sprawdzić cztery uwagi poza trasą, wschodnie zamknięcia, trzy próbki N/S oraz oba kierunki po integracji. Szczegóły w artifacts/tile-podlaskie-104-127-s25/WYNIKI.md.
