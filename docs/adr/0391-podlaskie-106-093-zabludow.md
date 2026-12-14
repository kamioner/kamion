# ADR 0391 — Zabłudów, DK19 i włączenie DW685

Propozycja z 14.12.2026. Odbiór Win64 oczekuje.

W polu (6, −7) ADR 0203 zachowujemy oba kierunki ruchu z OSM 261108. Trasa QA biegnie od w1266303325 na zachodzie do w673598361 na południu. Powrót zaczyna się na w880754509. Rozdzielone jezdnie i rondo wymagają osobnego sprawdzenia powrotu. Relacja 11977119 ma węzeł pośredni 839151432 w 106-092. Przy integracji sprawdzić zakaz zawracania w połączonym KRTG.

W world_edge.authored.json przyjmujemy dla w1353329162 odsunięcie 9 m (WORKING_VALUE, ADR 0295). Domyślne 60 m powoduje przecięcie z zaporą w429041137 pod kątem 52°. Przy 10 m odstęp 0,14 m pozostaje poniżej tolerancji 0,5 m. Przy 9 m para znika z raportu. Zmiana dotyczy tylko zapory importera. Trzy pozostałe pary i przejazd przez oba szwy wymagają testu w playerze.

Źródła i odtworzenie opisano w sources.authored.json, build_manifest.json i raporcie artifacts/tile-podlaskie-106-093-s25/WYNIKI.md. Stosować staging scripts/stage-podlasie.ps1 z -DetachDerived, build_region --offline-index oraz build_world --context --refresh-restrictions.
