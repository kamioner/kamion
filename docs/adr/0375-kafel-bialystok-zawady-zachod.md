# ADR 0375 — Białystok, Zawady Zachód

Status proponowany do integracji offline. Pole 15 (−1, 1), EPSG:2180 [774923, 597247, 776971, 599295]. Kotwica (775947, 598271, 120,39) w PL-EVRF2007-NH, NMT 2025. Pełny prostokąt z powiatów 2061 i 2002 zachowuje dojazdy poza PRG.

## Decyzja

Trasa testowa prowadzi od pierwszego węzła za zachodnim wlotem do way 1220009817 na szwie DK8. Lodowa (145631564) łączy południe z zachodem w odrębnej składowej 12 węzłów. Nie dodajemy łącznika bez źródła. Przejazd z Maczka wymaga sprawdzenia przez Bacieczki Północ po integracji. Bez zlecenia na działce.

Zapory 204927487 i 99899724 przecinały się przy domyślnym odsunięciu 60 m. Zgodnie z ADR 0295 world_edge.authored.json wybiera południową łącznicę promieniem 2 m (WORKING_VALUE) przy odległości wylotów 6,83 m. Próby 35, 20 i 12 m zostawiały konflikt. Przy 8 m test daje zero par. Sprawdzić w Win64 otwieranie po załadowaniu sąsiada. Zmiana dotyczy zapory importera, geometria grafu bez zmian.

## Konsekwencje

Końcowa próbka pasa ruchu przekracza granicę o 0,481 m. Sprawdzić ciągłość kolizji z sąsiadem oraz trzy przejścia przekroju. Odbiór ciężarówki, legalność manewrów i działka UNVERIFIED. Pomiary i logi w [raporcie](../../artifacts/bialystok-zawady-zachod/WYNIKI.md).
