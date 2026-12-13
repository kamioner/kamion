# DW676 Supraśl 03 – przekazanie offline

**Świat i trasa wygenerowane. Odbiór warunkowy.** Wymagana integracja rejestru, katalogu i szwów oraz odbiór Win64. Baza wznowienia 6de225885, scalenie 56b56fec6, pomiary na d016d8cf4.

| Pomiar | Przed wznowieniem | Po |
|---|---|---|
| Graf i budynki | 163 węzły, 169 krawędzi, 728 budynków | bez zmian |
| Eksport DW676 W → N | brak route_start | 12 węzłów, 11 krawędzi, 386 punktów, 771,27 m |
| Chunks High / Low | brak manifestu świata | 64 / 64, 551 229 752 / 248 748 320 B |
| Maksimum z 18 kamer High / Low | brak pomiaru | 1 619 288 / 367 755 trójkątów, 0 przekroczeń progów rural_corridor 2 000 000 / 700 000 |
| Kolizje / przeszkody wizualne / brak powierzchni | brak pomiaru | 0 / 0 / 0 na trasie |

Pełne EPSG:2180 [783115,597247,785163,599295], kotwica [784139,598271,147.95], PL-EVRF2007-NH. NMT 2025, 2049², 8 396 802 B RAW, 0 braków, 129,37–166,14 m. ORTO 2024 8192². CheckOnly 15 wejść, 592 062 413 B. Ponowna kontrola 7/7 SHA w region-sha256.csv zgodna. metrics.json zawiera SHA i rozmiary derived, współrzędne at_point_en są lokalne względem kotwicy.

## Przejazd i szwy

Zachodni wjazd na jezdnię DW676 (783115,598880.289), wyjazd północny (783745.408,599295). Asfalt, 1–2 pasy wg PBF podlaskie-261108. Relacja 19826926 zakazuje zawracania z 672186803 na 640897811, trasa jedzie na 350968544. Minimalny promień polilinii 15,04 m dla próbek co 10 m. Wjazd na działkę, obwiednia zestawu, lokalne znaki i dopuszczenie HGV UNVERIFIED. Źródła PZDW w ADR 0385. Bez działki i marki.

Obejrzano GIS.png, GLB.png i plansze orto–graf. Wyspa ronda, wloty i dwie jezdnie na zachodzie mają odpowiedniki na orto. Na północy Karakul sprawdzić zachodnią krawędź. Automatyczne mediany przesunięć na sześciu odcinkach od −5,75 do +8,88 m (gis/*qa.json) wymagają oceny przekrojów. Nie przesuwano osi na podstawie samego detektora. Poza trasą lane_blind_end przy n4467989587. edge-closures exit 1 przy NE, 305162238 × 453383219, 0 m, 90°. Narzędzie przewiduje przycięcie przez ResolveClosures, do kontroli w playerze.

Szwy N/E/S/W mają 10/4/2/7 przejść (szwy.md, seam-graph.csv). Po scaleniu pin S również 2025. Brak wygenerowanych światów sąsiadów w tym worktree. Lider uruchamia dla dw676-suprasl-02, dw676-suprasl-04 i bialystok-bagnowka-sowlany:

    wgpy.cmd tools/worldgen/qa/seams.py --tiles "dw676-suprasl-03,$neighbour" --json "$ev/seam-$neighbour.json" --md "$ev/seam-$neighbour.md"

## Testy i integracja

- Cztery pliki budżetowe exit 0, 75 zaliczonych, 2 pominięte z powodu braku produktów innych światów w kopii. Pełny GIS 5000 zaliczonych, 168 pominiętych, 1 xfailed, 28 błędów. Szczegóły pytest-gis.log i compare.csv. Spośród 27 powtórzonych testów 19 zawiodło również na bazie (base.log, te same identyfikatory, przyczyny mogą się różnić).
- Z 8 przechodzących na bazie 4 dotyczą katalogu, 2 zgodności powiatów, 1 świeżości tile_graph, 1 atlasu pojazdu (Errno 28, ponowić na gałęzi). Osobny niepowtórzony test_d67_etap4 wymaga zgodności z rejestrem i powiaty_for_bbox. Karta wymaga 2061 + 2002, rejestr ma 2002 + 2061. Lider uzgadnia obie definicje przed regeneracją. Lokalny adapter build-region.py zachowuje kolejność karty.
- Lider uzupełnia region_menu, region_catalog, build_regions i route_links oraz regeneruje tile_graph. Import Unity, PHONE_RUN, Win64, High clear/overcast i przejazdy po szwach oczekują na lidera. Brak VQA Unity i pomiarów FPS.
- Zmienione Data/Regions/dw676-suprasl-03 wraz z generated, manifesty per ID, Nav/dw676-suprasl-03_route.bytes i .meta, ADR 0385, STATUS.md oraz dowody. Data/raw/derived/dw676-suprasl-03 pozostaje lokalnie poza Git.

## Odtworzenie

Z katalogu worktree przez scripts/cli-jobs/wgpy.cmd lidera. Staging i build-region.py według stage-check.txt i build_region.log (153,27 s). Polecenia kontroli, budowy i eksportu wraz z czasami w timings.txt, pod slotem heavy. Uruchomienie metrics.py po eksporcie. Testy przez pwsh -File artifacts/dw676-suprasl-03/qa.ps1 -All z prywatną kopią .qa-repo ustawioną na commit z produktami. Pierwsze wywołanie qa-report nie przeszło przez cytowanie cmd. Ponowiono skutecznie przez wgpy.cmd -B artifacts/dw676-suprasl-03/report.py --region dw676-suprasl-03. Skrypt QA używa już tej wersji.