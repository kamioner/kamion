# Pieczurki–Grabówka · DO POPRAWY

13.12.2026 • ADR 0373 • Win64, Unity 6000.3.28f1 • PC High 1920 × 1080

**Brak odbioru przejazdu przez szwy.** W prywatnym projekcie zaimportowano tylko ten kafel. Nie wykonano jazdy w playerze, pomiaru kontaktu kół ani testu ograniczeń. Zapory w scenie pojedynczej nie przesądzają o stanie po załadowaniu sąsiadów.

| Kontrola | Poprzedni WIP | Po scaleniu main |
|---|---|---|
| GIS kafla i cztery zestawy budżetowe | 6/6 i 76/77 | [83/83](retest.log), w tym 0238 |
| build_world | przerwany po eksporcie | [ukończony](world2.log), 64 × 2 GLB, High 664 MiB, Low 296 MiB |
| Trasa | 2752,61 m, 1377 punktów | [eksport](export2.log) identyczny po parsowaniu JSON |
| Import Win64 | brak potwierdzenia | [64 fragmenty, 35 w korytarzu](import3.log), High 338,5 MB, Low 157,3 MB |
| VQA | brak kompletnego przebiegu | [clear](clear.log) i [overcast](overcast.log), po 60 PNG |

Pierwszy import uległ awarii przy błędach długich ścieżek. Powtórka z krótkim mapowaniem stagingu i świeżą Library przeszła. Sloty zwolnione, mapowanie odłączone. Brak zmian wizualnych w źródłach, więc jest jedna seria bazowa w dwóch pogodach. Oględziny wszystkich ujęć na arkuszach. Pełne PNG lokalnie w clear/ i overcast/ w tym worktree.

## Szwy dla codex-bialystok-integ2-s25

[Pomiar grafów](gis.log) potwierdza zgodność E, N, wysokości NMT i szerokości na 3/3 portalach. To nie jest pomiar styków siatek kolizji. Kafel występuje w region_catalog.json. Brak wpisu kafla w Data/Streaming/route_links.yaml. Nie zmieniano katalogu, menu ani połączeń.

| Portal | Szerokość / z terenu | Działanie integratora |
|---|---|---|
| W · Ciołkowskiego 614216220 | 6 / 163,94 m | Obie trasy startują na granicy. Doprowadzić trasę z bialystok-pieczurki do wjazdu na kafel w kierunku wschodnim. |
| W · 1453402568 | 6,5 / 155,88 m | Poza końcami trasy kontrolnej. Dodać osobny przebieg testowy przez wlot. |
| N · Przemysłowa 81710303 | 6 / 162,07 m | Sprawdzić automatyczną kontynuację do bialystok-bagnowka-sowlany. Różnica końca i startu po przesunięciu o 2048 m wynosi 0,003 m E i 0,047 m N co do wartości bezwzględnej. |

Uruchomić trzy sceny strumieniowane razem. Sprawdzić zanik zapór, przejazd zestawu w obu kierunkach, kolizje i ciągłość prowadzenia. Południe 430998458 poza zakresem sąsiadów ADR. Generator wykazał 0 ścian terenu powyżej 0,15 m, 25 lane_blind_end, w tym 2 na trasie przy 444265038 (lokalne E/N −1024,02/−531,47 i −1005,78/−524,68). Sprawdzić te miejsca przed zmianą oznakowania. Graf ma 10 węzłów poza główną składową i jedną niezmapowaną relację OSM.

## Obrazy i uwagi

Kolejność na arkuszach według nazw PNG od dojazd-przemyslowa do szew-w-tertiary. Znak w edge-north zasłania drogę. Do ponownego ujęcia po dograniu sąsiada. W szew-w-ciolkowskiego i szew-n-przemyslowa widoczne zapory.

![High clear](clear.jpg)
![High overcast](overcast.jpg)

Pary przedstawiają ten sam rejon z różnych kierunków. Azymuty obu zdjęć naziemnych UNVERIFIED. Sprawdzono SHA-256 źródeł z [manifestem](../../research/refs-bialystok-pieczurki-grabowka/manifest.csv). Zdjęcia wyłącznie w dokumentacji.

**Przemysłowa, route-s2582** · Rakoon, CC0, 148498776. Jest ogrodzenie i wjazd, ale jasna powtarzalna elewacja nie oddaje żółto-grafitowych podziałów i pasa okien. Zweryfikować przypisanie budynku przed korektą authored. [Overcast](148498776-overcast.jpg)

![Hala i dojazd](148498776-clear.jpg)

**Północ, szew-n-przemyslowa** · Rakoon, CC0, 148498772. W grze widoczny skręt w lewo i ogrodzenie. Bramy ze stężeniami ani dwóch niezależnych wjazdów nie można potwierdzić z tej kamery. [Clear](148498772-clear.jpg)

![Plac i szew](148498772-overcast.jpg)

**Białostocka, szew-s-bialostocka** · GUGiK, ORTO 2024 O10, art. 40a ust. 2 pkt 1 PGiK. Widoczne rozszerzenie przy bocznej ulicy, zapora ogranicza ocenę ukośnego dojazdu. [Overcast](O10-overcast.jpg)

![Południe](O10-clear.jpg)

[Pozostałe ujęcia clear](clear-cab.jpg) · [overcast](overcast-cab.jpg). Zmiany odbiorowe ograniczone do katalogu tego raportu. Brak lokalnych overrides.
