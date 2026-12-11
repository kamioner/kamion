# Przepis dla wykonawcy kafla Białegostoku

Sprawdzono kontrakt komend i plików w rewizji `8166da8af` oraz precedensy ADR 0206/0208 (szwy, dwa powiaty), 0314 (Krywlany), 0166/0174 (dane i biblioteka regionu). W tym zadaniu wykonano audyt, odczyt OSM/PRG i cztery testy regresji. Czasy budów pochodzą z ADR-ów. Próba pełnego przebiegu jest częścią zlecenia kafla.

## Wspólny start przygotowuje lider

1. Nadaj wykonawcy unikalny ADR i osobną gałąź od wspólnej bazy. Przenieś ten katalog dowodów do bazy zadaniowej. Dodaj do `tools/worldgen/regions.py` wyłącznie rekordy `Region` z tabeli i współrzędnych zleceń. `id`, `bbox`, `origin` i powiaty pochodzą ze zlecenia. Ustaw `candidate` na identyfikator kafla, `status` jako WORKING_ASSUMPTION, `min_route_margin_m=0.0` dla tras do szwu. `water` i `rail` wymagają lokalnych danych i odbioru. Trzy rekordy DW676 już istnieją. Rejestr jest wejściem ingest, więc worker potrzebuje tego commita **przed** pierwszym wywołaniem. Wzór rekordu i authored JSON-ów daje `tools/worldgen/qa/krywlany_tile_0278.py`.
2. Rozdziel zapis między własne worktree. Każdy worker otrzymuje prywatne, zwykłe katalogi `Data/raw/derived` i `Data/raw/gugik`, z kontrolowaną kopią potrzebnych paczek i cache. Skrypt tworzenia worktree standardowo zakłada junction do repo głównego. Lider przygotowuje prywatny staging przy tworzeniu worktree, z małą kopią wejść zamiast kopiowania całej bazy świata. `-CopyDerived` kopiuje pełny derived i wymaga osobnego pomiaru miejsca. Sprawdź `Get-Item Data/raw/derived,Data/raw/gugik | Select-Object FullName,LinkType,Target`. OSM może pozostać współdzielonym wejściem tylko z istniejącym przypiętym PBF o zweryfikowanym SHA. Narzędzia zapisują `derived/cache`, cache OSM i rozpakowane GPKG poza katalogiem kafla. Lokalny staging izoluje także te zapisy. Biblioteki CC0, Megascans, materiały i wejścia kabiny przygotuj z tej samej rewizji. Do porównań dostarcz tylko produkty wskazanych sąsiadów i dane bazowe czytane przez testy.
3. Dla arkuszy GUGiK wyznacz rocznik NMT z uwzględnieniem szwów: porównaj manifesty obu stron, potwierdź pełne pokrycie pola i uzgodnionego marginesu oraz brak NoData. Zapisz `sources.authored.json` z `pins.nmt_year` i uzasadnieniem. Powiaty z planu dotyczą rdzenia. Dla far field sprawdź osobno zasięg ±4200 m od kotwicy przez `tools/worldgen/powiaty.py` zgodnie z ADR 0219. Zachowaj numery arkuszy, daty, URL, licencje i SHA-256. Paczki współdzielone i przypięte manifesty dostarcza lider. Zgłoś rozbieżny SHA i brakujące arkusze przed startem.
4. Najpierw przygotuj źródła, potem odłącz dostęp sieciowy dla budowy albo użyj trybu z zaakceptowanym indeksem i `KAMION_OFFLINE=1`. Zlecenia wykluczają dostęp do innych worktree, pracę w tle, push i merge. Każdy etap kończ WIP i wpisem w lokalnym STATUS.md z następną komendą. Brak danych, dostępności szwu albo pokrycia oznacz `UNVERIFIED` z konkretną przyczyną.

## Przygotowanie źródeł i grafu

Aktualne uruchomienie dla tej partii jest w [raporcie przygotowawczym](../codex-bialystok-prep-s25/WYNIKI.md). Wykonawca korzysta z zaakceptowanego planu i prywatnego stagingu. Wspólną kolejkę brakujących arkuszy obsługuje lider.

Z katalogu własnego worktree wykonaj blok po ustawieniu `$rid` ze zlecenia. `Run-Wg` zatrzymuje przebieg na pierwszym błędzie.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
function Run-Wg {
    & $wg -B @args
    if ($LASTEXITCODE) { throw "wgpy exit $($LASTEXITCODE): $args" }
}
$ev = "artifacts/$rid"
New-Item -ItemType Directory -Force $ev | Out-Null
$b = "Data/regions/$rid"
```

Dla nowego pola, gdy trzeba pobrać arkusze, lider uruchamia ingest z dostępem do sieci we własnym katalogu wejść. Ingest wymaga gotowego wpisu `Region`. Jego `--dry-run` może odpytać indeks oraz wywołać pobranie OSM, więc sprawdź PBF przed użyciem tej flagi. Wykonawca zaczyna od stagingu i trybu offline poniżej.

```powershell
Run-Wg tools/worldgen/ingest.py --region $rid
```

Dla wejść zaakceptowanych na wzór fali (trzy pola DW676 mają plany w `Data/Plans/d67-etap4`) użyj alternatywnej ścieżki. `wave_inputs.py` weryfikuje bajty i SHA i zapisuje indeksy tego kafla. `--offline-index` sprawdza dodatkowo margines NMT i raster. Kolejny przebieg z tym indeksem zaczyna się od build_region.

```powershell
$env:KAMION_OFFLINE = '1'
Run-Wg tools/worldgen/wave_inputs.py Data/Plans/d67-etap4 --tiles $rid --write
Run-Wg tools/worldgen/build_region.py --region $rid --offline-index
```

`region.yaml` jest generowany z rejestru, źródeł i NMT. Sprawdź po nim zgodność bbox z ORTO, kotwicę XY ze zleceniem i Z z NMT, pełny zakres 2049² oraz brak pustych próbek. Z wygenerowanego grafu wybierz i zapisz `route_endpoints.json` ze `start_epsg2180`, `end_epsg2180`, `description`, ewentualnie `via_epsg2180`. Sprawdź dopasowane ID węzłów i kierunek. OSM w zleceniu pokazuje nominalne osie. Przejazd ciężarówki wymaga weryfikacji znaków, dostępności, masy, wysokości i geometrii. Dla krótkich krańców z grafem trasę kontrolną prowadź po dostępnym fragmencie, a niezdatny start samodzielny zgłoś liderowi do konfiguracji katalogu. Gdy graf nie ma połączonej pary węzłów, obecne `control_route_path` i kamery mogą blokować eksport. Oddaj dane terenu z `build_region`, raport o grafie i dowód błędu. Lider rozstrzyga obsługę kafla kontekstowego w generatorze i streamingu. Nie twórz fikcyjnej drogi w celu zaliczenia QA.

## Generacja świata i odbiór offline

Przed build_world utwórz jawne `overrides.yaml` (dopuszczalne `overrides: []`) i `junction_checks.authored.json` z kluczami `id`, `center_2180`, `size_m`, `note` w tablicy `junctions`. Dodaj kamery na przejazdy i szwy w `control_cameras_place.authored.json` wg formatu sąsiada. Wszelkie korekty przebiegu, zapór lub grafu uzasadnij źródłem i zapisz jako authored overrides.

```powershell
Run-Wg tools/worldgen/roads/build_world.py --region $rid --check-route
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $rid
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    Measure-Command { Run-Wg tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions | Tee-Object "$ev/build_world.log" | Out-Host } |
        Select-Object TotalSeconds | Tee-Object "$ev/build_world-time.txt"
    Run-Wg scripts/export-route.py --region $rid
    Run-Wg tools/worldgen/qa_report.py --region $rid
    Run-Wg tools/worldgen/qa/junction_topview.py --region $rid --out "$ev/junctions"
    Run-Wg tools/worldgen/qa/edge_closures_check.py $rid
    Run-Wg tools/worldgen/qa/route_obstacles.py --tiles $rid --out "$ev/route_obstacles.json"
    Run-Wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $rid
}
```

Zachowaj raporty i logi w `$ev`. Pełne `Run-Wg -m pytest -q tests/gis` wykonaj pod slotem heavy w zatwierdzonej, prywatnej kopii danych bazowych. Część pełnego zestawu testów może generować produkty innych regionów. Zmierz również liczbę krawędzi i budynków, wielkość obu LOD, liczbę chunków i przekroczenia w `generated/streetscape_qa.json`. Progi odczytaj z repo dla stosowanego profilu. Obejrzyj zestawienia ortofoto–GLB dla ważnych rond, wjazdów i szwów.

Gdy produkty sąsiada są dostępne, np. po opublikowaniu jego wyniku przez lidera, wykonaj dla każdej pary:

```powershell
Run-Wg tools/worldgen/qa/seams.py --tiles "$rid,$neighbour" --json "$ev/seam-$neighbour.json" --md "$ev/seam-$neighbour.md"
```

Sprawdź w raporcie dopasowanie OSM ID, kierunków, pasów, przekroju i wysokości, niweletę, kolizje i ciągłość pobocza. Sama tolerancja XY nie obejmuje całego szwu. Prześledź utracone krawędzie, ograniczenia KRTG i zapory. Ślepy wjazd na ulicę główną, skok na jezdni albo przeszkoda na przejeździe blokują odbiór szwu. Dla sąsiadów planowanych worker oddaje koordynaty i żądane szwy z adnotacją `UNVERIFIED`. Lider robi test pary po imporcie w jednej rewizji. Połączenie przez narożnik wymaga rzeczywistych portali kardynalnych lub obsługi łącznika na wzór ADR 0314.

## Opcjonalny import Win64 i VQA

Wykonuj po zbudowaniu świata i przygotowaniu kabiny oraz PBR. Przed zmianą zachowaj bazowe High clear i overcast na tych samych kamerach w istniejącym sąsiedzie. Na nowym polu dostępny jest wyłącznie render po imporcie i porównanie do ortofoto. Poniższe wywołanie utrzymuje Python w `wgpy.cmd`, bo obecne `scripts/import-region.ps1` wywołuje wewnętrznie `uv run --project … python …`, nawet z gotowymi chunkami. Blok podstawia funkcję tylko na czas wywołania. Jej kontrakt obejmuje wywołania CC0/PBR, a brak GLB lub trasy jest błędem preflightu.

```powershell
if (!(Test-Path "Data/raw/derived/$rid/world/chunk_0_0.glb") -or
    !(Test-Path "$b/route_start.json")) { throw 'Brakuje lokalnych produktów eksportu' }
$phoneLock = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $rid
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    while (Test-Path -LiteralPath $phoneLock) { Start-Sleep -Seconds 60 }
    & {
        function uv {
            if ($args.Count -lt 5 -or $args[0] -ne 'run' -or
                $args[1] -ne '--project' -or $args[3] -ne 'python') {
                throw "Nieobsługiwane wywołanie uv: $args"
            }
            $pyArguments = $args[4..($args.Count - 1)]
            & $wg -B @pyArguments
        }
        & ./scripts/import-region.ps1 -Region $rid -BuildTarget Win64
        if ($LASTEXITCODE) { throw "Import $rid zakończył się błędem" }
    }
    foreach ($light in @('clear', 'overcast')) {
        while (Test-Path -LiteralPath $phoneLock) { Start-Sleep -Seconds 60 }
        pwsh scripts/visual-qa.ps1 -Scene "World_$rid" -Tier High -Lighting $light -BuildTarget Win64 -Neighbours none -OutputDir "$ev/po-$light"
        if ($LASTEXITCODE) { throw "Visual QA $light zakończyło się błędem" }
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $rid
}
```

Po imporcie sprawdź `IMPORT_RESULT: OK`, bibliotekę własnego regionu, sceny Low/High i warianty Tile wymagane do integracji. Obejrzyj każde wygenerowane PNG. Powtórz kadry szwu z odpowiednim `-Neighbours` po włączeniu sąsiada. Sprawdź status Gita. Gdy Unity zmieniło QualitySettings przy początkowo czystym pliku, wykonaj `git checkout -- game/ProjectSettings/QualitySettings.asset`. Zachowaj .meta, a zmiany plików wspólnych zgłoś liderowi. Warunek odbioru grywalności to przejazd ciężarówką w Windows po udostępnionych szwach w obu dozwolonych kierunkach, z czytelnymi liniami i oznakowaniem oraz bez błędów streamingu, utraty kolizji lub aktywnej zapory wewnętrznej.

## Szacunek pojemności i czasu

| Pomiar lub analog | Krywlany | Kleeberga |
|---|---:|---:|
| Ingest, z paczkami powiatu już na dysku | 8 plików, 339 074 329 B (ADR 0314) | czas i transfer UNVERIFIED |
| `build_region` | czas UNVERIFIED | czas UNVERIFIED |
| `build_world` | 1061 s (ADR 0314) | 2608–2913 s (ADR 0206) |
| Import Win64 / import w ADR | czas UNVERIFIED, 64 chunki | 540–620 s, 64 chunki |
| `ortho_0p25m.tif` 8192², pomiar z dysku | 17 468 222 B | 17 205 769 B |
| `heightmap_2049.r16`, pomiar z dysku | 8 396 802 B | 8 396 802 B |
| Katalog derived, pomiar z dysku | 789 618 158 B | 1 168 347 560 B |

Raster RGB8 8192² to 192 MiB po dekompresji. Dodatkowe analogi z dysku to Dojlidy 0,707 GB derived i Bojary 1,724 GB derived. Dla 25 zleceń **WORKING_VALUE** 25 × (0,707–1,724 GB derived + 0,339 GB nowych arkuszy) daje ok. 26–52 GB w jednym komplecie, zależnie od współdzielenia danych. Kopie stagingu, cache, paczki powiatów, Library, import i zrzuty to dodatkowe koszty, które trzeba osobno zmierzyć. Sam budżet czasu `build_world` z tych analogów wynosi 18–49 min/kafel (WORKING_VALUE) oraz 7,4–20,2 godziny pracy szeregowej dla 25 pól. Współbieżność zmienia oba wyniki.
