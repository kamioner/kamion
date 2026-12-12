# ADR 0373 — kafel Białystok Pieczurki–Grabówka

Status: proponowany. Siatka (3, −1), pole 13, fala miejska 2.

Generujemy pełne pole 2048 × 2048 m w EPSG:2180 od (783115, 593151) do (785163, 595199). Kotwica pozioma (784139, 594175), wysokość z NMT w PL-EVRF2007-NH. Karta planu podaje przecięcie z PRG 0,018376 km². Granica administracyjna nie przecina geometrii gry. Powiaty 2061 i 2002 dostarczają dane rdzenia.

Źródła to przypięty PBF Geofabrik, indywidualne manifesty offline GUGiK dla NMT 2025 i ORTO RGB 2024 oraz paczki BDOT10k, LoD1 i LoD2 obu powiatów. Staging odizolowany w worktree, z weryfikacją SHA-256 na wejściu i na kopii. Pin NMT 2025 odpowiada planowi zachodniego i północnego sąsiada. Zgodność powierzchni szwu wymaga pomiaru na obu gotowych produktach.

Portale do odbioru to Ciołkowskiego 614216220 i wlot 1453402568 na zachodzie oraz Przemysłowa 81710303 na północy. Białostocka 430998458 przecina południową krawędź poza obecnym zakresem sąsiadów. Pełny odbiór po imporcie wymaga potwierdzenia przejazdu, kolizji i ograniczeń w Win64.
