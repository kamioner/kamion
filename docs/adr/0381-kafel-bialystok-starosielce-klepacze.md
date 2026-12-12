# ADR 0381 — Kafel Białystok Starosielce / Klepacze

Propozycja do integracji, 12.12.2026. Powiązane ADR 0203, 0208, 0209, 0212, 0275.

## Decyzja

Generujemy całe pole (-3,-3) EPSG:2180 [770827,589055,772875,591103] dla 2061 i 2002. Granica PRG przecina tylko 0,004535 km² według karty. Nie obcinamy dróg. Kotwica (771851,590079,128,90 m PL-EVRF2007-NH). Zachowujemy NMT 2022 i uzupełniamy wyłącznie braki z 2025. Ten sam identyfikator nmt_fallback_manifest musi być w pins dla stage-tile i w korzeniu dla build_region. Usunięcie drugiego wpisu odtwarza błąd 12 próbek w pasie drogowym. Po ujednoliceniu czytników przez lidera wystarczy jeden wpis.

Trasa kontrolna prowadzi od północnego szwu Wodociągową przez skrzyżowanie z Niewodnicką do wschodniego szwu Kolejowej. Obejście odcinków maxweight=15 nie potwierdza dopuszczalności zestawu. Obie relacje no_left_turn dotyczą innych par dróg. Nie ustanawiamy celu dostaw. Reguła facade_rules włącza roof_weathering zgodnie z testem dla Białegostoku.

## Konsekwencje

Przed dopuszczeniem przejazdu potrzebne są odbiór północnego szwu, kontrola oznakowania i przejazd zestawem w Win64. Połączenie z DW669 wymaga wpisów integratora. Wyniki i ograniczenia w [raporcie](../../artifacts/bialystok-starosielce-klepacze/WYNIKI.md).
