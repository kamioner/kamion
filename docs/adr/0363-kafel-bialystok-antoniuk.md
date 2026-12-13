# 0363. Kafel Białystok – Antoniuk

Status proponowany do integracji offline. Odbiór Win64 pozostaje otwarty.

## Decyzja

Pole (-1,-1) obejmuje pełny kwadrat EPSG:2180 [774923,593151,776971,595199]. Kotwica [775947,594175,123.72] ma wysokość PL-EVRF2007-NH z NMT 2025. Zachowujemy pin lidera i granice grafu. Wejścia i sumy podają region.yaml i build_manifest.json.

Start kontrolny przypada na pierwszy węzeł jezdni północnej Hetmańskiej za granicą Bema. Start na linii cięcia po przesunięciu na pas wypadał 0,759 m poza terenem. Trzy punkty via w route_endpoints.json prowadzą przez Zwycięstwa i aleję Solidarności do Dąbrowskiego. Bez nich algorytm skracał drogę przez ulice lokalne. Graniczne węzły pozostają dostępne do łączenia kafli. Punkty porównania ortofoto zawiera junction_checks.authored.json.

## Konsekwencje

Przejazd kontrolny nie uprawnia do otwarcia zleceń na prywatnych placach. Nie dodajemy fikcyjnych wjazdów. Lider integruje katalog, graf kafli i połączenia, sprawdza oznakowanie oraz próg Low opisany w artifacts/bialystok-antoniuk/WYNIKI.md. Przed włączeniem ruchu potrzebny przejazd przez oba końce trasy w Win64.
