# 0366 — Białystok Piaski, pole (0, −2)

Stan proponowany do odbioru offline. EPSG:2180 [776971, 591103, 779019, 593151], kotwica [777995, 592127, 147.79], PL-EVRF2007-NH. Cały prostokąt 2048 × 2048 m. Pin NMT w wave-offline-nmt-bialystok-piaski.json. Braki po interpolacji 0.

## Wybór kierunku

Trasa kontrolna S → W prowadzi od 11 Listopada przez Zwierzyniecką i rondo Nowakowskiego do północnej jezdni Kopernika. Kontrola grafu przeszła dla 25 węzłów. W 61 relacjach z PBF nie znaleziono pasującego zakazu skrętu. Kierunek odwrotny wymaga obsługi buspasa na 561605180. Nie prowadzić ciężkiego zestawu dalej na wschód przez 236769918 i 355159744 ani przez 572651593 na Branickiego (OSM maxweight=8). Aktualne znaki i przejazd zestawem UNVERIFIED.

## Dostawa

Odrzucamy automatyczne zlecenie na poligonie 389182333. Na ortofoto widać zabudowę i wąski dojazd. Z drogi serwisowej 42993684 dojazd prowadzi do 389107264 i 389107253 z access=private według OSM API z 11.12.2026. Lokalny promień okręgu przez trzy punkty osi 389107253 spada do 4,00 m. Obwiednia zestawu i zgoda na wjazd UNVERIFIED. Bez ręcznego otwierania dostępu.

Dowody w artifacts/bialystok-piaski/ (osm-api-tags.json, route-audit.json, seams-raw.log, orto-graf). Szwy N i W wymagają ponownego pomiaru z sąsiadami. Integrację katalogu i przejazdy Win64 prowadzi lider.

## Wyjątek nawierzchni

OSM 679731791 od [778257.15, 591861.16] do [778255.77, 591870.04]. Wyłączono parę pasów, bo piasek pieszych daje None w paved.collect. Po poprawce generatora pozostawiającej sam asfalt DDR usunąć wyjątek i odbudować kafel.
