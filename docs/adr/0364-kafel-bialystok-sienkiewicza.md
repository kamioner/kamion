# 0364 — Kafel Białystok Sienkiewicza

Status roboczy. Odbiór importu zablokowany.

Generujemy pełne pole (0, −1) EPSG:2180 [776971,593151,779019,595199] z pinem NMT 2025 według wspólnego indeksu. Kotwica (777995,594175,127.44) w PL-EVRF2007-NH. Trasa kontrolna zaczyna się na dwukierunkowej Bitwy Białostockiej na szwie C i kończy na wschodniej jezdni al. Piłsudskiego. Obejmuje al. Tysiąclecia PP. Wybór potwierdza graf i eksport. Legalność HGV i przejazd w silniku pozostają UNVERIFIED.

Zachowujemy topologię południowego szwu. Odcinki 207923556 i 261468665 do wspólnego węzła mają 4,198 i 7,816 m. Planowanie zapór ogranicza cofnięcie do 80% długości, poniżej minimum 8 m dla authored override w obu przypadkach. Potrzebna obsługa wspólnego węzła przez lidera w WorldEdgeBuilder oraz zgodny test GIS. Nie wyłączamy zapór. Szczegóły w artifacts/bialystok-sienkiewicza/WYNIKI.md.
