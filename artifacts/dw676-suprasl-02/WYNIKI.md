# DW676-02 · odbiór offline 12.12.2026

**Świat i trasa wygenerowane. Odbiór warunkowy.** Do zamknięcia pozostają budżet profilu, integracja rejestru, przejazd między kaflami i Win64. Zachowano priorytet przejazdu. Działka, wjazd, promień skrętu zestawu i aktualne znaki pozostają UNVERIFIED. Źródła i ograniczenia opisuje ADR 0384.

## Wynik

- Pełny kwadrat EPSG:2180 [781067, 597247, 783115, 599295], kotwica [782091, 598271, 152,28] w PL-EVRF2007-NH. NMT 2025, 2049² bez luk, ORTO 8192² bez luk. 15 wejść, 609 259 243 B. Graf ma 424 węzły i 455 krawędzi, budynków 1268.
- Przed zmianą via było 5912,504 m z pętlą. Po zmianie W→E ma w grafie 2755,001 m i 20 węzłów. Eksport ma 2754,69 m i 1378 punktów. E→W sprawdzono w grafie na 2779,183 m. Pliki audit-region-before.json i audit-region.json dokumentują pomiar.
- Po przerwanym buildzie brakowało manifestu. Po wznowieniu potwierdzono SHA i rozmiary 64 High (710 267 196 B), 64 Low (344 087 296 B) i 64 plików instancji (23 145 356 B). Prywatny produkt poza Gitem w staging/Data/raw/derived/dw676-suprasl-02/ ma 265 plików, 1 158 190 139 B. Sumy w derived-sha256.csv oraz input-sha256.csv. Zgodnie z zakazem zapisu do wspólnego derived i poza worktree lider przejmuje produkt z tego katalogu przed usunięciem worktree.
- route_obstacles.log wykazuje 0 kolizji i 0 przeszkód wizualnych. Punkt 1377 jest 1,086 m za E (lokalnie 1025,086 i 608,08), jedyny bez powierzchni. audit-built.json podaje 27 378 próbek opon, 0 zdarzeń i 9 pominiętych przy szwie. edge_closures.log podaje 0 podejrzanych par. Poza trasą 15 lane_blind_end. Węzeł n5018571163 ma dwa uskoki 0,408 i 0,193 m do oceny w grze.

## Szwy i kadry

seams-source.json potwierdza zgodne portale źródłowe W 12/12, E 7/7 i S 14/14 z kierunkami. Na N są 2 residential i 2 service. W→E łączy 1328547583 z 518601635, E→W 674080046 z 249686131. Obejrzano zestawienie pięciu kadrów junctions w review.png. Na E obie jezdnie dochodzą do granicy. Na W ortofoto pokazuje starsze skrzyżowanie z przejściami, GLB ma rondo Kochana. Na Niemeńskiej i wschodnim rondzie widać odpowiadające sobie wloty i rozdzielenie jezdni. Nie skorygowano geometrii na podstawie starszego zdjęcia. Promień osi ronda Kochana 15,722 m nie wyznacza promienia toru zestawu. Brak manifestów i GLB sąsiadów 01, 03 oraz Bagnówki w worktree. Różnice Z, przejazd łącznicami w obu kierunkach i ciągłość na styku z 03 wymagają odbioru.

## Testy i wyjątki

- Pierwsze uruchomienie miało niekompletną kopię danych testowych. Po uzupełnieniu 77/77 w czterech zadanych plikach (pytest-budzety.log). Etap 4 i CRS dały 16 zaliczeń i 1 błąd kolejności powiatów. Karta i prywatny staging mają 2061, 2002. Rejestr i powiaty_for_bbox wymagają 2002, 2061.
- Pełny GIS w stagingu trwał 5025,08 s. 4975 zaliczonych, 157 pominiętych, 1 xfailed, 57 niezaliczonych, 2 błędy przygotowania, 6 ostrzeżeń. Pełna lista w pytest-gis.log. Wśród 59 wyjątków są 32 FileNotFoundError i 27 AssertionError. Kafla dotyczą m.in. TERYT oraz brak w katalogu i niezgodność zbioru wygenerowanych kafli. Pozostałe obejmują m.in. nieaktualny tile_graph, brak zasobów w kopii, DK65 i budżety dk8-wasilkow-02, dw671-jezewo-02 oraz dw678-01. Bez identycznego przebiegu kontrolnego na bazie ich status bazowy pozostaje UNVERIFIED.
- Kafel poza katalogiem nie wchodzi do parametryzacji test_tile_frame_budget. Osobny odczyt 20 kamer z streetscape_qa.json wg test_city_budget_s25.py i classify_tile daje rural_corridor. High przekracza próg w 1 kadrze, Low w 4. Maksima route_s0172 wynoszą 2 074 673 / 2 000 000 i 823 387 / 700 000 trójkątów. Wymaga optymalizacji generatora, szczególnie terenu. Nie zmieniano progów.

## Powtórzenie i przekazanie

Z katalogu worktree w PowerShell 7. Skrypty używają wgpy.cmd, world i review zajmują i zwalniają heavy. build_region trwał 89,17 s, check-route 31,90 s, build_world 2691,13 s, export-route 77,92 s. Polecenia szczegółowe w logach. Przy wznowieniu odświeżono w stagingu city_ingest.py, roads/junctions.py, roads/markings.py i streetscape/furniture.py z połączonej bazy.

~~~powershell
$rid='dw676-suprasl-02'
$a="artifacts/$rid"
pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD.Path -CheckOnly
# Tylko przy tworzeniu nowego stagingu
pwsh -File $a/stage-private.ps1
pwsh -File $a/run-offline.ps1 -Step world
pwsh -File $a/retest.ps1
~~~

Lider uzgadnia kolejność powiatów w regions.py i teście etapu 4, uzupełnia region_menu, region_catalog, build_regions, route_links i tile_graph, przejmuje KRTG z prywatnego stagingu i przygotowuje KNAV. Po udostępnieniu produktów w jednym prywatnym katalogu integracyjnym należy wykonać poniższą komendę dla trzech sąsiadów, a następnie import Win64 pod heavy po kontroli PHONE_RUN i VQA High clear/overcast. Nie wykonano importu, VQA Unity ani jazdy w playerze.

~~~powershell
foreach ($n in 'dw676-suprasl-01','dw676-suprasl-03','bialystok-bagnowka') {
  & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/qa/seams.py --tiles "$rid,$n" --json "$a/seam-$n.json" --md "$a/seam-$n.md"
}
~~~
