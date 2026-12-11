# Białystok 1:1 — wspólny start 25 wykonawców

Gałąź `codex-bialystok-prep-s25`, baza `bdc76a220`. Wszystkie zmiany przygotowawcze są w jednym commicie WIP.

## Wynik

- Rejestr urósł z **197 do 218** rekordów. Wszystkie **22 pozycje miejskie** mają ID, bbox, kotwicę, powiaty i `candidate` zgodne z kartami. Trzy rekordy DW676 zachowują dotychczasowe definicje. Kontrola wszystkich par pól wykazała **0 przecięć wnętrz**.
- Geometria PRG przecięta z rejestrem z tej gałęzi ma **20 → 41 pól** i **59,456008 → 102,178559 km²** pokrycia. Luka spadła z **42,722550 km² do 0**. Pomiar opisuje prostokąty w rejestrze. Stan wyeksportowanych światów i przejazdów pozostaje do odbioru. [Pomiar PRG](prg-przed-po.csv)
- Karty mają **25 unikalnych numerów ADR 0361–0385**, w kolejności `plan.csv`, z trzema DW676 na końcu. Najwyższy numer zajęty w `docs/adr/` na tej gałęzi to **0360**.
- W bazie istniał już roboczy rekord `bialystok-dojlidy-gorne` dla pola `(2,-3)`. To pole wraz z `overrides.yaml`, `route_endpoints.json` i `sources.authored.json` nosi teraz zgodne z kartą ID `bialystok-dojlidy-kolonia`. Pole `(2,-4)` używa `bialystok-dojlidy-gorne`. Źródłowe ID w historycznych danych ADR 0278 zostaje punktem odniesienia dla raportu. Generator plików autorskich ADR 0278 kieruje je do Dojlid-Kolonii. W teście 0278 uwzględniono też istniejący wyjątek `carriageway_priority` z Jeronik.
- `stage-tile.ps1 -CheckOnly` zweryfikował **57 rekordów wejściowych**, po 15 plików dla trzech DW676 i 12 dla Bagnówki. Bagnówka ma lokalny plan `wejscia/` i pin NMT 2025, zgodny z Wygodą i planem DW676 Supraśl 02. Maska ORTO ma 0 braków w 67 108 864 pikselach, a NMT z marginesem 32 m ma 0 braków w 4 464 769 próbkach. Dla pozostałych 21 kart potrzebna jest zaakceptowana lista wejść lidera. Wstępny audyt obrysów lokalnych arkuszy `N-34-107-*` dla NMT 2025 i ORTO RGB 0,25 m z 2024 r. daje komplet obu obrysów dla **1 z 22** pól (Bagnówka), z marginesem 32 m dla NMT. Dla Skorup brakuje nominalnie 1,884 km² NMT i 1,760 km² ORTO, dla Antoniuka 1,746 km² NMT i 1,661 km² ORTO. Audyt używa nagłówków rastrów i zgodności rozmiaru z manifestem, a status kompletności źródeł poza DW676 i Bagnówką pozostaje `UNVERIFIED` do kontroli SHA, maski NoData i szwów.
- Testy rejestru, CRS, katalogu i DW676 **227/227**, cztery bramki budżetowe **77/77**. Szczegóły w `pytest-rejestr.log`, `pytest-budzety.log`, `rejestr.txt`, `stage.csv`, `cache-pokrycie.csv` i `dysk.csv`.

## Wspólny cache GUGiK i prywatny staging

1. Lider zestawia wybrane arkusze w formacie `Data/Plans/d67-etap4`. Katalog planu zawiera `queue.csv`, `arkusze.csv`, `cache.csv` oraz `paczki-powiatowe.csv`. W `queue.csv` użyj `tile`, w `arkusze.csv` pól `region,produkt,godło_1_5000,status`, w `cache.csv` pól `manifest,godlo,local_path,sha256`, a w `paczki-powiatowe.csv` pól `region,teryt,paczka,status`. Wpis `LOKALNIE` oznacza odebraną pozycję. Na dany produkt i godło plan wskazuje jeden plik. Jeśli sąsiednie pola wymagają różnych wersji, użyj osobnych katalogów planu i jawnie uzgodnij szew. Ustal paczki rdzenia i zasięgu ±4200 m według ADR 0219. Manifesty wymienione w CSV muszą być dostępne w `Data/SourceManifests/` worktree. Przypnij rocznik w `Data/Regions/<id>/sources.authored.json` po porównaniu obu stron szwu.
2. Klucz współdzielonego transferu to dokładny URL z identyfikatorem produktu i wydania. Po poznaniu SHA-256 deduplikuj według zawartości. Lider prowadzi jedną kolejkę ingest. Jeżeli kolejkę obsługuje więcej procesów, każdy najpierw otwiera tę samą blokadę dla skrótu klucza przez `[IO.File]::Open($lock, 'OpenOrCreate', 'ReadWrite', 'None')` w jednym współdzielonym katalogu `artifacts/locks/gugik-city/`. Po przejęciu uchwytu ponownie sprawdza istniejący plik i manifest. W razie braku pobiera do pliku tymczasowego na woluminie cache i publikuje plik wraz z rozmiarem i SHA po zakończonej weryfikacji. Zwalnia uchwyt w `finally`. Ponowna próba po błędzie zastaje stan cache pod tą samą blokadą. Blokada per arkusz usuwa powtórki, a jedna kolejka/pacer kontroluje łączny ruch do GUGiK. `Downloader` repo ma **1,5 s** odstępu wewnątrz procesu. Równoległe pobieranie różnych arkuszy wymaga wspólnego pacera.
3. Wykonawca uruchamia staging po zatwierdzeniu planu. Skrypt czyta główny cache, dopasowuje pliki do SHA i rozmiaru oraz w razie potrzeby szuka tego samego SHA pod inną ścieżką z manifestu cache. Weryfikuje zestaw przed zmianą katalogów. Na fizycznej ścieżce zarejestrowanego worktree poza C: i D: odpina junctiony `derived`, `gugik` i `osm` bez rekurencji, zakłada własne katalogi i kopiuje pliki atomowo. `Data/raw/derived/<id>` zaczyna pusty. SHA jest sprawdzane ponownie na kopii. Ponowienie zachowuje zgodne kopie i zatrzymuje się na konflikcie. `-CheckOnly` działa także z obecnej gałęzi na C: i weryfikuje cache bez zapisu. Zapis na E: oraz pełny przebieg `wave_inputs` z lokalnej kopii są bramką pierwszego workera.

## Miejsce i współbieżność

| Składnik | Pomiar |
| --- | ---: |
| Dane wejściowe GUGiK + OSM na kafel DW676 | 0,592–0,617 GB |
| `derived` czterech znanych kafli miejskich | 0,707–1,724 GB |
| GPKG dwóch powiatów + zastany cache `derived/cache` | 0,299 GB |
| Stałe kopie launchera z Library | 3,278 GB |
| Suma na kafel z tych analogów | 4,88–5,92 GB (4,54–5,51 GiB) |
| Pomiar E: początek → koniec | 202,28 → 182,56 GB (188,39 → 170,02 GiB) wolnego |

**Limit dyskowy `WORKING_VALUE` to 18 jednocześnie utrzymywanych worktree**, przy 8 GiB na worktree i 24 GiB rezerwy na E:. Przelicz `floor((wolne GiB − 24) / 8)` przed każdą falą. W pomiarze bazowym nie było wygenerowanych PNG materiałów w głównym checkoucie. Miejsce na nie, przyrost Library, import i chwilowy szczyt podczas generacji są `UNVERIFIED`. Zmierz szczyt w pilotażach przed otwarciem pozostałych pól. Domyślna pula heavy to **5** współdzielonych slotów. Dostępny limit aktywnych ciężkich procesów to minimum z wolnych slotów i limitu dyskowego. Przy uruchomieniach Unity uwzględnij także bieżące buildy, GPU i PHONE_RUN. Zarchiwizuj produkty przed zwolnieniem miejsca na kolejną falę.

## Bloki do wklejenia

**Lider, start pojedynczego worktree z gałęzi przygotowawczej**

```powershell
$ErrorActionPreference = 'Stop'
$rid = 'dw676-suprasl-01'  # wstaw ID z nazwy karty
$name = "tile-$rid-s25"
pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name $name -Base codex-bialystok-prep-s25 -Drive E
if ($LASTEXITCODE) { throw 'Tworzenie worktree nie powiodło się' }
$root = "E:\kamion-wt\$name"
Set-Location -LiteralPath $root
$card = "artifacts/codex-bialystok-plan-s25/zadania/$rid.md"
# Uruchom w oddzielnym terminalu na pierwszym planie, po odebraniu planu wejść.
Get-Content -LiteralPath $card -Raw -Encoding utf8 | codex exec -m gpt-6.2-sol -C $root -
```

**Worker, prywatne wejścia i build regionu**

```powershell
$ErrorActionPreference = 'Stop'
$rid = 'dw676-suprasl-01'  # wstaw ID z karty
$root = (Get-Location).Path  # uruchom w fizycznym worktree na E:
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
function Run-Wg {
    & $wg -B @args
    if ($LASTEXITCODE) { throw "wgpy zakończył się kodem $LASTEXITCODE dla $args" }
}
$prep = 'artifacts/codex-bialystok-prep-s25'
$plan = if ($rid -in 'dw676-suprasl-01','dw676-suprasl-02','dw676-suprasl-03') {
    'Data/Plans/d67-etap4'
} elseif ($rid -eq 'bialystok-bagnowka') {
    "$prep/wejscia"
} else {
    'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-bialystok-prep-s25/wejscia'
}
$ev = "artifacts/$rid"
New-Item -ItemType Directory -Force $ev | Out-Null
& "./$prep/stage-tile.ps1" -Region $rid -Root $root -Plan $plan | Tee-Object "$ev/stage.txt"
$env:KAMION_OFFLINE = '1'
Run-Wg tools/worldgen/wave_inputs.py $plan --tiles $rid --write
Run-Wg tools/worldgen/build_region.py --region $rid --offline-index
```

Po sprawdzeniu bbox, próbek wysokości i autorskich końców trasy dopisz `STATUS.md` z następną komendą i zrób commit WIP. Następnie wykonaj z katalogu worktree poniższy blok. Rozszerzony zestaw GIS, szwy, import i VQA są opisane z komendami w [PRZEPIS.md](../codex-bialystok-plan-s25/PRZEPIS.md). Do importu weź ponownie slot heavy, sprawdź PHONE_RUN i wykonaj High clear/overcast przed i po tam, gdzie jest scena bazowa. Dla nowego pola zapisz po imporcie oba zestawy PNG i porównaj je z ortofoto. Obejrzyj PNG, a dowody skopiuj do `C:/Users/matma/Documents/Claude/kamion/artifacts/<ID>/`.

```powershell
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $rid
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    Run-Wg tools/worldgen/roads/build_world.py --region $rid --check-route
    Run-Wg tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions | Tee-Object "$ev/build_world.log"
    Run-Wg scripts/export-route.py --region $rid
    Run-Wg tools/worldgen/qa_report.py --region $rid
    Run-Wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $rid
}
```

## Pliki i przekazanie liderowi

- W commicie są `tools/worldgen/regions.py`, trzy autorskie pliki przeniesione pod `Data/Regions/bialystok-dojlidy-kolonia/`, pin `Data/Regions/bialystok-bagnowka/sources.authored.json`, adapter starego planu w `tools/worldgen/qa/map_plan_0278.py`, jego test i `docs/reports/map/map_plan_0278.json`, 25 kart `zadania/*.md`, aktualizacja `PRZEPIS.md`, skrypt, plan Bagnówki, raport, dowody oraz `STATUS.md`.
- Lider przejmuje `Data/Plans/region_menu.authored.csv`, `game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json`, `Data/build_regions.json` i nowy wariant miejski `Data/build_regions*.json`. Lider koordynuje `Data/Streaming/route_links.yaml`, wygenerowane `game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/{route_links,tile_graph}.json`, wspólne `Data/SourceManifests/`, `docs/LICENSES.md`, KRTG/KNAV i odbiór szwów w playerze Win64. Etapów `Data/build_regions.d67-etap*.json` używa zgodnie z kontraktem danego builda.
- Świat, import Unity, VQA High clear/overcast i przejazdy zostają do wykonania w zadaniach kafli. Następny krok lidera to uruchomić preflight `pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region bialystok-bagnowka -Root (Get-Location).Path -CheckOnly`, otworzyć pilota na E: z Bagnówką i jednym DW676 oraz skompletować brakujące przypięte wejścia Skorup i Antoniuka.
