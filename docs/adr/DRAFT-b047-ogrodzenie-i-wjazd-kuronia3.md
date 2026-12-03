# B-047 — Ogrodzenie i wjazd Kuronia 3

Status: propozycja do odbioru po eksporcie Dojlid.

Wyciąg OSM z 8.11.2026 pokazuje ogrodzenie frontowe jako way 1302100366. Linia biegnie przez węzeł bramy 5499951769. Ślad przejazdu i ościeża odniesiono do ortofoto GUGiK 2024 (0,25 m) oraz istniejącego obrysu `kuronia3-gate-driveway`. W warstwie BDOT10k OT_BUUO_L brak linii w tym miejscu. Rozdzielenie kostki i asfaltu DDR wynika z ADR 0188 i kadru P11-001.

`fence_style` przyjmuje opcjonalną wysokość przęsła i materiał słupków. Dla frontu K3 zastosowano grafit oraz wysokość 1,65 m (WORKING_VALUE z zakresu 1,5–1,8 m na podstawie P11-001). Przy hali w P11-094 stal malowana na szaro zastępuje jasny ocynk na słupkach OSM 702465389.

`open_sliding_gate` wiąże węzeł bramy z ogrodzeniem i parami punktów ościeży w EPSG:2180. Generator rzutuje ościeża na linię OSM, tnie w tym miejscu render i kolizję płotu oraz pomija zamknięty prototyp tego węzła. Skrzydło stoi w stałej pozycji otwartej po wschodniej stronie, za linią płotu. Strona parkowania, odsunięcie, szczeliny i przekroje są WORKING_VALUE. Brama używa istniejącego materiału grafitowego. Raport `furniture.fences` podaje szerokość otworu i wskazuje niedopasowane źródła w `gate_stale`.

Odbiór integracji obejmuje P11-001 i P11-094 w High clear i overcast oraz próbę wjazdu zestawem w scenie Dojlid. P11-001 pokazuje bramę w pozycji zamkniętej. Otwarta pozycja w grze zapewnia przejazd przez wjazd bez sterowania bramą.
