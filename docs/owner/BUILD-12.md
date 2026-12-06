# Build Windows #12

## Zakres

| Wariant | Wejście do builda | Oczekiwany zestaw | Sceny regionów |
|---|---|---|---:|
| Etap 1 | `-RegionsFile Data/build_regions.d67-etap1.json` | `d67-full` + 14 kafli DW669, S8 i DW671 = 68 | 272 |
| Etapy 1 i 2 | tokeny etapu 1 przez `-Regions` i `-RegionsFile Data/build_regions.d67-etap2.json` | etap 1 + 13 kafli DW678 = 81 | 324 |

Plik etapu 2 samodzielnie wybiera korytarz DW678 z kotwicą `dw669-wiadukt` i bazą `d67-full`. W #12 zachowujemy pozostałe drogi etapu 1. Unity łączy oba argumenty i usuwa powtórzenia. Po cztery sceny na region (Low, High, Low Tile, High Tile) plus sceny bazowe, w tym Boot i DrivingLab. Skład playera powstaje w pamięci na podstawie katalogu zarejestrowanego przez skrypty fal. Budujemy bez `-RegionsAllowMissing`, `-WorldLow` i `-Development`. Podział na paczki regionów pozostaje odroczony na PC zgodnie z ADR 0234 §9.

## Kolejność dla lidera

1. Dokończyć i odebrać `build12-redo`, opublikować jego wyniki jako bazę integracji i wykonać dogrywkę według sekcji poniżej. Etap 2 wymaga odebranej fali 20 (`final.ps1 -VisualAccepted` w jej projekcie), a po dogrywce wymaga ponownego odbioru na końcowych danych. Etapy 3–6 mają osobne bramki w `artifacts/lead-s25/w21-24-preflight.md`.
2. Po zintegrowaniu i zatwierdzeniu danych na main lider zakłada dedykowany worktree z tej rewizji, z junction do opublikowanych `Data/raw/derived`. Pracuje z **fizycznej ścieżki E:**. Reimport ustala wolumin z litery ścieżki, więc wejście przez alias na C: daje pomiar C:. Przed utworzeniem policzyć też rozmiar kopii `_Generated`, CC0, Megascans i kabiny. Poniższe `-NoLibrary` oznacza zimną bibliotekę, którą trzeba uwzględnić w zapasie.

   ```powershell
   $releaseSha = git rev-parse main
   pwsh scripts/new-agent-worktree.ps1 -Name build12-s25 -Base $releaseSha -Drive E -NoLibrary
   if ($LASTEXITCODE) { throw 'Nie utworzono worktree.' }
   Set-Location E:/kamion-wt/build12-s25
   Get-PSDrive C,E
   $stage = 2  # 1 dla wariantu z 68 kaflami po decyzji lidera
   uv run --no-project python -B scripts/build12-scope.py --stage $stage --mode reimport
   if ($LASTEXITCODE) { throw 'Brak wymaganych wejść reimportu.' }
   pwsh scripts/cab-lod0.ps1 -Require
   if ($LASTEXITCODE) { throw 'Brak kabiny LOD0.' }
   $phoneLock = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
   while (Test-Path -LiteralPath $phoneLock) { Start-Sleep -Seconds 60 }
   pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner build12-s25-truck
   if ($LASTEXITCODE) { throw 'Nie uzyskano slotu heavy.' }
   try {
       pwsh artifacts/build11-s25/measure.ps1 -Steps TruckBuild -SlotOwner build12-s25-truck
       if ($LASTEXITCODE) { throw 'TruckBuild nie przeszedł.' }
   }
   finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner build12-s25-truck }
   # Potwierdź obecność prefabów TRAKT, naczepy i odpowiadających .meta oraz czysty Git.
   $import = 'artifacts/regen-wave-18-s25/reimport-all.ps1'
   pwsh -NoProfile -File $import -Build12Stage $stage -Lanes 1 -WhatIf
   pwsh -NoProfile -File $import -Build12Stage $stage -Lanes 2 -WhatIf
   # Wybierz wariant po pozytywnej bramce miejsca, uruchom go na pierwszym planie.
   pwsh -NoProfile -File $import -Build12Stage $stage -Lanes 1
   pwsh scripts/build-12.ps1 -Stage $stage
   ```

   Użyć skryptu zapisanego w nowym worktree. Każdy worker sam bierze slot heavy. Przy wznowieniu użyć tej samej rewizji, etapu i liczby kolejek. Zachować katalog `artifacts/build12-s25/run/etapN/reimport/<pełny-HEAD>` oraz istniejące workery do wznowienia. Po zakończeniu ma być `reimport.complete` dla tego HEAD, komplet scen i brak nowych pominiętych prototypów. Potwierdzić czyste `game/ProjectSettings/`, `game/Packages/` i `.asmdef`. Gdy Unity zapisze różnicę w QualitySettings przy początkowo czystym drzewie, wykonać `git checkout -- game/ProjectSettings/QualitySettings.asset`. Każdy start Unity wymaga wolnego `PHONE_RUN` w głównym repo i jednego procesu na projekt. Sam wrapper buildu zajmuje slot heavy. Wszystkie polecenia wykonawcze prowadzić na pierwszym planie.

3. Odebrać VQA zgodnie z tabelą poniżej i dopiero wtedy uruchomić player build.

   ```powershell
   $evidence = 'C:/Users/matma/Documents/Claude/kamion/artifacts/build12-s25'
   New-Item -ItemType Directory -Force $evidence | Out-Null
   pwsh scripts/build-12.ps1 -Stage $stage -Build
   if ($LASTEXITCODE) { throw 'Build Win64 nie przeszedł.' }
   # Przepisz rzeczywisty katalog z wiersza EXE:
   $buildDir = 'E:/kamion-wt/build12-s25/artifacts/build12-s25/etapN/win/kamion-<ver>-<sha>-regions'
   $meta = Get-Content -Raw (Join-Path $buildDir 'build.json') | ConvertFrom-Json
   uv run --no-project python -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log
   if ($LASTEXITCODE) { throw 'Sceny playera nie zgadzają się z zakresem.' }
   uv run --no-project python -B scripts/package-windows.py $buildDir --dry-run 2>&1 |
       Tee-Object "$evidence/package-build12-dry-run.txt"
   if ($LASTEXITCODE) { throw 'Paczka #12 nie przeszła suchej próby.' }
   ```

   Zachować `build.json`, `build-id.json`, `Kamion.content.json`, `Kamion.top.txt`, log scen i log suchej próby. Sprawdzić launchery zgodne z nowymi scenami, linię `ODbL` z SHA oraz `add kamion-nav-odbl.zip`. Identyfikować build po `gitSha` i `contentSha256`. Przed wydaniem publicznym obowiązuje przegląd ODbL przypięty do hashy playera i oferty (docs/12 §5). Po odbiorze paczkę testerską zapisać przez `--out-dir E:/kamion-wt/build12-s25/artifacts/build12-s25/etapN/dist`, zweryfikować ZIP i jego SHA i uruchomić grę z osobnego rozpakowania. Skorzystać z [listy odbioru #12](ODBIOR-12.md).

## Publikacja produktów runnera i bramki integracji

1. W głównym repo przypiąć `plan.json`, `progress.csv` i pełny SHA kodu integracji. Dla `build12-redo` baza to `57c73776ee99cafd82e36d3a0c71e3ff56d64069`. Sprawdzić 81 unikalnych kafli i 81 znaczników `.done`. Obejrzeć pary PNG High clear/overcast z katalogu przebiegu, zwłaszcza Monki, C, Starosielce/Wiadukt oraz DW678. Oznaczyć otwarte miejsca i przenieść je do kolejki poprawek. Wynik pierwszego przebiegu może stanowić bazę dogrywki po udokumentowaniu tych miejsc.
2. Wstrzymać innych zapisujących do głównego `Data/raw/derived`. Zachować manifesty i kopię nadpisywanych, nowszych produktów potrzebnych do odtworzenia stanu sprzed publikacji. Sprawdzić budżet C: na pełny koszt kopiowanych katalogów i rezerwę runnera. Wykonać publikację raz dla właściwego RunId. Po przerwaniu zweryfikować log i wznowić z tym samym RunId. Oczekiwane są 81 znaczników `.published`, kody robocopy 0–7 oraz zgodne SHA produktów zapisanych w manifestach. Kopia zachowuje starsze pliki dodatkowe. Porównać inwentarz z manifestami i rozstrzygnąć pliki spoza aktualnego eksportu przed importem.

   ```powershell
   $runner = 'artifacts/lead-s25/redo-runner/redo-runner.ps1'
   $run = 'artifacts/codex-redo-runner-s25/runs/build12-redo'
   pwsh -NoProfile -File $runner -Action Progress -RunId build12-redo
   pwsh -NoProfile -File $runner -Action Publish -RunId build12-redo
   ```

3. `Publish` kopiuje katalogi per kafel z właściwych torów. Lider przejmuje osobno zmiany generowane z `Data/Regions/<id>/` oraz KNAV/KRTG `<id>*.bytes` z odpowiadającymi `.meta` w `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Użyć mapy kafel → tor z planu. Sprawdzić diff toru (przypięty SHA ↔ stan plików toru, w tym pliki nieśledzone) i porównać z main. Zachować późniejsze `overrides.yaml`, kamery i inne dane autorskie. Gdy generator lub wejście się zmieniły, odtworzyć zależne produkty na końcowej rewizji. Przejąć pasujące biblioteki obiektów, znaki, atlas kukurydzy i materiały tych samych eksportów (dla C również biblioteki współdzielone, których kopia per kafel nie obejmuje). Worktree torów zachować do weryfikacji kopii i przejęcia plików.
4. Przed dogrywką zatwierdzić przejęte pliki pierwszej serii z zachowaniem nowszych danych autorskich. Dla dogrywki użyć nowego RunId i pełnego SHA tego commita wraz ze zmianami z tabeli poniżej. Po jej odbiorze wykonać ten sam cykl `Publish` i przejęcia plików dla rzeczywistej listy z planu dogrywki. Zachować wspólny inwentarz 81 par kafel → rewizja, manifest i SHA. W czasie reimportu i buildu wstrzymać podmianę współdzielonych produktów wejściowych.
5. Po obu publikacjach sprawdzić dane w projekcie integracyjnym. Dla zmienionych grafów i tras odtworzyć `scripts/export-route.py --region <id>` przez `wgpy.cmd`, przed odtworzeniem linków i grafu streamingu. Ścisły audyt KRTG wykonać dla pełnego zakresu #12 do katalogu dowodów, a KNAV v2 porównać z generatorem użytym przez runner. Sprawdzić zgodność SHA ze ścieżkami w Resources, z zachowaniem `.meta`. Jeśli KRTG się różni, ustalić przyczynę i opublikować wersję zgodną z grafem efektywnym. Dla KRTG v3 porównać liczbę i ID via-way z bazą. Raport Mistral P2 wykazał 26 sekwencji via-way i 39 niemapowanych relacji na porównywanych eksportach 81 kafli. Każdy nowy brak wymaga wyjaśnienia. Błąd lokalnej relacji blokuje publikację. Udokumentować przycięcia na granicy, odfiltrowane alejki i nierozwiązane via-way `UNVERIFIED`. v3 jest emitowane dla grafu z przynajmniej jedną zakodowaną sekwencją. W odcinkach z ograniczeniami sprawdzić oba kierunki, `no_*`, `only_*`, jednokierunkowość, zamknięte krawędzie i HGV. Zob. ADR 0150 i 0358.

   ```powershell
   $evidence = 'C:/Users/matma/Documents/Claude/kamion/artifacts/build12-s25/integration'
   New-Item -ItemType Directory -Force $evidence | Out-Null
   $wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
   $run = 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-redo-runner-s25/runs/build12-redo'
   $ids = @(Import-Csv "$run/progress.csv" | Select-Object -ExpandProperty tile)
   $plans = 1,2
   & $wg -m tools.worldgen.streaming.route_links --out "$evidence/route_links.json"
   if ($LASTEXITCODE) { throw 'Eksport linków nie przeszedł.' }
   & $wg -m tools.worldgen.wave_corridors --links "$evidence/route_links.json" --stages @plans
   if ($LASTEXITCODE) { throw 'Brak ciągłości korytarza.' }
   & $wg -m tools.worldgen.streaming.tile_graph --out "$evidence/tile_graph.json"
   if ($LASTEXITCODE) { throw 'Graf streamingu nie przeszedł.' }
   & $wg -m tools.worldgen.qa.seams --tiles ($ids -join ',') --json "$evidence/seams.json" --md "$evidence/seams.md"
   if ($LASTEXITCODE -or (Get-Content "$evidence/seams.json" -Raw | ConvertFrom-Json).main.summary.fail_rows -ne 0) {
       throw 'Audyt szwów nie przeszedł.'
   }
   $pairs = @(foreach ($n in $plans) {
       Import-Csv "Data/Plans/d67-etap$n/szwy.csv" | ForEach-Object { "$($_.z):$($_.do)" }
   })
   & $wg -m tools.worldgen.qa.seam_z @pairs --json "$evidence/seam-z.json"
   if ($LASTEXITCODE) { throw 'Niezgodne wysokości jezdni na szwach.' }
   $pbf = 'Data/raw/osm/podlaskie-261108.osm.pbf'
   $krtgRegions = @(foreach ($id in $ids) { '--region'; $id })
   & $wg tools/worldgen/navgraph/build_route_graph.py @krtgRegions --strict-restrictions --pbf $pbf --out-dir "$evidence/krtg" *>> "$evidence/krtg.log"
   if ($LASTEXITCODE) { throw 'Audyt KRTG nie przeszedł. Sprawdź lokalne relacje w krtg.log.' }
   & $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
   if ($LASTEXITCODE) { throw 'Bramki GIS nie przeszły.' }
   ```

   Sprawdzić, czy `seam-z.json` zawiera faktyczne próbki dla wszystkich audytowanych styków na wspólnych drogach. Pustą parę wyjaśnić osobno pomiarem GLB. Dla etapów 1 i 2 użyć też preflightu `tools.worldgen.wave_preflight restrictions Data/Plans/d67-etapN --tiles <kafle-i-kotwice-etapu> --compare` z właściwym przypiętym PBF dostępnym lokalnie. Zakres szwów to pełne 81 kafli, w tym 14 styków planu DW678 i styki pierwotnego `d67-full`. Zweryfikować obie orientacje playerem i VQA z importem obu stron szwu. Audyt korytarzy korzysta z pełnego zestawu planów zatwierdzonych w katalogu, a build z zakresu swojego etapu.
6. Po zielonych bramkach i obejrzeniu PNG opublikować razem sprawdzone `route_links.json`, `tile_graph.json` w `game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/`, zgodny katalog `game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json` oraz resztę przejętych plików. Zachować wpisy odebranych wcześniej etapów i uruchomić `& $wg scripts/export-region-catalog.py --check`. Potwierdzić 68 i 81 kafli poleceniem `scripts/build12-scope.py --stage N --mode scope` dla obu wariantów. Zatwierdzić ten stan na main i użyć tego commita do reimportu i buildu na E:. Warstwa wizualna wymaga dodatkowego sprawdzenia na scenach z tego samego reimportu.

## Dogrywka po bazie 57c73776e

Stan audytu na `main=d3b1ed946`. Pierwszy runner jest przypięty do starszego kodu także dla kafli, do których jeszcze nie doszedł. Zakres dogrywki to **77 z 81 kafli udokumentowanych w raportach**. To lista zawierająca wszystkie pozycje `build12-redo` z wyjątkiem `dk65-09`, `dk65-11`, `dw671-tykocin-05` i `dw678-11`. Dla tych czterech po pierwszej publikacji powtórzyć inwentaryzację znaków, aut i geometrii oraz sprawdzić zależny daleki plan, styki i nowe commity. Dodać każdy kafel z nowym wejściem wpływającym na eksport lub z niezaliczonym odbiorem. CSV z 81 wierszami i przyczynami w `artifacts/codex-build12-ready-s25/redo-build12-delta.csv` (główne repo).

| Zmiana | Zakres i kryterium odbioru | Dowód w głównym `artifacts/` |
|---|---|---|
| B-001 | 38 kafli z geometrią U-4a, T-1 lub Stop, 76 po uwzględnieniu folii i bibliotek. Sprawdzić wymiary, lica i odblask nocny z pozycji kierowcy. | `codex-b001-signs-s25/{WYNIKI.md,redo.json}` |
| B-002 | 12 kafli z P-21. `bialystok-industrial-c`, `dk65-01`, `dk8-s8-jeroniki`, `s8-01`, `s8-03`, `s8-05`, `s8-06`, `s8-07`, `s8-09`, `s8-10`, `s8-11`, `s8-12`. `s8-05` dodaje jedną pozycję poza B-001. | `codex-owner-dec-world-s25/{WYNIKI.md,kafle.csv}` |
| B-026 | 17 kafli z zielonym licem. `bialystok-{bojary,industrial-c,knyszynska,mickiewicza,wygoda}`, `dk65-06`, `dk8-wasilkow-03`, `dw669-{bacieczki,wiadukt}`, `dw678-{01,03,05,06}`, `knyszyn`, `s8-{07,11,12}`. Razem z B-002 jest 25 unikalnych kafli. | `codex-owner-dec-world-s25/{WYNIKI.md,kafle.csv}` |
| B-037 | 41 kafli z zapisanymi autami lub vanami, wszystkie już w liście. Odtworzyć regionalne biblioteki i wspólną bibliotekę C. Sprawdzić auta przy przejściu LOD. | `codex-b037-cars-s25/{WYNIKI.md,redo-biblioteki.csv}` |
| C | `bialystok-industrial-c`, wspólny eksport dla B-006/010/017/020b/022b/024/025/027/030/031/033/034/035/087/094 i kominów EC (zgodna liczba LOD w metadanych). Obejrzeć Putry, skarpę i przyziemia, oświetlenie, zebry i wyspy EC/Bieżeństwa, G3-B i horyzont. B-032 dodaje kontrolę ujęć SBS i kalibracji, bez kolejnej przebudowy. | `codex-b*-s25/WYNIKI.md` dla wymienionych zgłoszeń, `39c0df434` dla kominów |
| Dojlidy i Krywlany | `bialystok-dojlidy` dla B-042/043/044/047/052/055/056/056b/057/058/061 oraz `bialystok-krywlany` dla B-055. Zaimportować razem przy kontroli styku trawy i pasa. Obejrzeć hangary, halę Rosti, otwartą bramę, przyziemia, K2/K3 i linię lasu. | `codex-b*-s25/WYNIKI.md`, w tym `codex-b055-krywlany-s25` |
| Maczka | `bialystok-maczka` dla B-094, kontrola stóp słupów i oświetlenia po zmierzchu. B-028 jest audytem nasadzeń dla C/Maczka. | `codex-b094-lamps-s25/WYNIKI.md`, `codex-b028-trees-s25/WYNIKI.md` |

B-009 (skrajnia/HGV) i wdrożenie KRTG v3 weszły już do bazy runnera. B-038 wymaga ponownego importu scen z zamknięciami, objętego pełnym reimportem #12. B-004, B-029, B-039, B-046 i B-090 według raportów nie dodają kafli do przebudowy. Wspólny import i smoke w playerze obejmują też scalone zmiany kodu, materiałów runtime i pojazdów. Zmiany po `d3b1ed946` ocenić poleceniem `git log d3b1ed946..main -- tools/worldgen Data/Regions art-source/world` oraz osobno sprawdzić zmiany importerów i runtime.

```powershell
# W głównym repo po publikacji pierwszej serii. Dopisz potwierdzone zależności do $tiles.
$runner = 'artifacts/lead-s25/redo-runner/redo-runner.ps1'
$delta = 'artifacts/codex-build12-ready-s25/redo-build12-delta.csv'
$tiles = @((Import-Csv $delta | Where-Object redo -eq 1).tile)
$base = git rev-parse main
$lanes = 4
& $runner -Action Plan -RunId build12-delta -Base $base -Queue $delta -Tiles $tiles -Lanes $lanes
& $runner -Action Prepare -RunId build12-delta -Base $base -Queue $delta -Tiles $tiles -Lanes $lanes -WhatIf
# Po sprawdzeniu planu i miejsca uruchom Prepare bez -WhatIf.
# W oddzielnych terminalach na pierwszym planie uruchom Lane od 1 do $lanes i zachowaj ich logi.
pwsh -NoProfile -File $runner -Action Lane -RunId build12-delta -Lane 1
```

W C i na styku Dojlidy ↔ Krywlany włączyć również kamery z raportów zgłoszeń. Jeżeli domyślne kadry runnera ich nie obejmują, użyć zachowanego importu bazowego i końcowego w projekcie integracji. Kolejka wymusza kotwicę `monki`, uwzględnia zależności szwu i dalekiego planu, a kroki Unity runnera przechodzą wspólną blokadę. `Prepare -WhatIf` pozwala obejrzeć plan, sprawdzenie rozmiaru rzeczywistych kopii wykonuje właściwe `Prepare`. Przed startem zmierzyć osobne wymagania C: i E:. Historyczny plan trzech torów wymagał około 246,4 GiB na E: i 81,0 GiB na C:. Zachować pierwsze tory do publikacji i weryfikacji, a przed drugą serią zwolnić po nich miejsce dopiero po zabezpieczeniu potrzebnej bazy i dowodów.

**Czas dogrywki, WORKING_VALUE.** Plan dla 77 kafli sumuje 29,06 h estymat kolejki i podaje 13 h 20 min na czterech torach. Model pierwszej serii 81 kafli podawał 14,00 h. W praktyce między pierwszym a trzydziestym znacznikiem `.done` minęło 18 h 18 min. Mediana łącznego czasu udanych importów i VQA wyniosła 884,6 s na kafel. Sama serializowana faza Unity przy tej medianie daje ok. 19 h dla 77 kafli. Ekstrapolacja tempa pierwszych 30 kafli daje ok. 47 h, więc do planowania przyjąć **40–55 h na runner**, plus ręczny odbiór, szwy i publikację. Ponownie przeliczyć po pierwszych ukończonych kaflach dogrywki. Przy mniejszej liczbie torów, nowych poprawkach lub błędach czas pozostaje `UNVERIFIED`.

## Rozmiar i miejsce

- #11, `11a8220e84`, `contentHash=91cfc1d66955`: `BUILD_RESULT size=29 790 082 031 B` (~29,8 GB, 27,74 GiB). Katalog z dodatkami według logu to 28 415,4 MiB. Sucha próba zgłosiła 28 410,0 MiB danych do ZIP przed kompresją. Źródła w głównym repo to `artifacts/lead-s25/b11final-build.log` i `artifacts/codex-build12-prep-s25/package-build11-dry-run.txt`.
- `WORKING_VALUE` dla katalogu #12: **35 GiB** z etapem 1 i **42 GiB** z oboma etapami, po zaokrągleniu proporcji 68/54 i 81/54 dla zmierzonej bazy. To próg do sprawdzenia wzrostu, bo współdzielone materiały i wielkość kafli zmieniają koszt regionu. Przy przekroczeniu porównać bajty w raportach treści i największe zasoby z #11, zwłaszcza tekstury, siatki, kolizje i duplikaty między scenami. Rozmiar ZIP jest `UNVERIFIED` do rzeczywistego spakowania. Zapisać osobno bajty katalogu, payloadu, ZIP-u, oferty ODbL i szczyt użycia dysku.
- Na tym samym woluminie na sam player i roboczy ZIP założyć 70/84 GiB. Z dodatkową kopią do próbnego rozpakowania liczyć 105/126 GiB. Z rezerwą 40 GiB progi po imporcie wynoszą odpowiednio 110/124 GiB lub 145/166 GiB (WORKING_VALUE). Osobno zmierzyć przyrost `Library`, pliki tymczasowe Unity, ewentualny stary ZIP i wolne miejsce na systemowym TEMP.
- Reimport ma inny budżet. Liczy koszt największej kolejki i 12 GiB na robotnika, odejmuje zgodne checkouty, dolicza staging i 40 GiB rezerwy. Przed publikacją liczy też koszt kopiowania zmienionych scen. Dla #11 plan `-Lanes 2` wymagał **201,38 GiB** przy 215,32 GiB wolnych. W przygotowaniach etapu 1 #12 plan wyniósł **203,74 GiB** dla jednej kolejki i **215,74 GiB** dla dwóch. Na zasobach widocznych 03.12 etap 2 dla jednej kolejki wyliczył **230,07 GiB** z rezerwą (186,00 GiB koszt kolejki z robotnikiem + 4,07 GiB staging + 40 GiB). Podgląd z fizycznej ścieżki E: zatrzymał się przy **118,61 GiB wolnych**, czyli niedoborze **111,46 GiB**. Podgląd uruchomiony przez alias wskazywał miejsce na C:. Na fizycznej ścieżce E: przeliczyć `-WhatIf` po publikacji i ponownie przed reimportem.

## Odbiór wizualny i redo

Źródłowe `before` i `after` są w `artifacts/regen-wave-19-s25/vqa/`. Recenzja `artifacts/lead-s25/w19-visual-review.md` wykazała odłamki w Starosielcach już w bazie. To nadal bloker odbioru. Poniżej kolejność dla lidera po fali 20.

| Kafle | Zmiana lub weryfikacja | Kadry High do powtórzenia w obu pogodach |
|---|---|---|
| **`dw669-starosielce`, `dw669-wiadukt`** | Usunąć odłamki na skarpie, poprawić lico i styk muru z terenem po obu stronach szwu. Podejrzenie dotyczy siatki terenu lub muru, do potwierdzenia w GLB. Zachować oba kierunki DW669 i łączniki DW678. | Starosielce `route-s1834,route-s1427`; Wiadukt `route-s0525,route-s0875` |
| `dw671-jezewo-01`, `dw671-jezewo-02`, `dw671-jezewo-03`, `s8-08`, `s8-09`, `s8-11`, `s8-12` | Przebudować pola po integracji `fable-corn-s25`. Przyjąć razem nowy atlas regionalny i nowe siatki. Przy okazji poprawić stożki przy wiaduktach w 09/11 i uskok pola w 12. | `chase,edge-south` w Jeżewie i 08/11; 09 `edge-east,edge-south,route-s0491`; 12 `edge-east,roundabout-05-above`; 11 `route-s2000` |
| `s8-09` | Radule po wykonanym redo nadal wymaga dopracowania materiałów i detali. Dodać kamerę kościoła w danych authored i zachować stary kadr do porównania. | `cab-left,chase` i dedykowany kadr kościoła |
| `dw669-bacieczki`, `bialystok-knyszynska` | Poprawić teren przy DDR i barierę w Bacieczkach oraz pofałdowany płat kostki na Knyszyńskiej. | `route-s1149`, `seam-w-back-into-tile` |
| `dw669-paderewskiego`, `s8-06`, `s8-10`, `dw671-jezewo-01` | Sprawdzić rzeczywisty start Paderewskiego i kamerę. Zweryfikować pas rozdziału i brak barier S8 oraz pobocze DW671 na otwartych referencjach. Poprawić linię nachodzącą na P-10. Redo geometrii po potwierdzeniu błędu. | `chase`, Jeżewo `route-s0152,route-s0455` |

Do porównania użyć tych samych kamer, FOV i rozdzielczości co w bazie. Na szwach sprawdzić obraz lokalny (`-Neighbours none`) oraz z dostępnymi sąsiadami (`-Neighbours auto` albo jawna lista). Szwy DW678 w obu kierunkach, w tym Krywlany ↔ Wiadukt ↔ `dw678-01` i koniec `dw678-13`, odebrać wg procedury fali 20 i jej listy 14 szwów. Przykład po imporcie w projekcie integracyjnym, ze slotem heavy i przy wolnym PHONE_RUN.

```powershell
$evidence = 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-build12-prep-s25'
$owner = 'build12-s25-vqa'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Nie uzyskano slotu heavy.' }
try {
    foreach ($lighting in 'clear','overcast') {
        pwsh scripts/visual-qa.ps1 -Scene World_dw669-starosielce_High -BuildTarget Win64 -Pc -Tier High `
            -Width 1920 -Height 1080 -Lighting $lighting -Cameras 'route-s1834,route-s1427' `
            -OutputDir "$evidence/vqa/after/dw669-starosielce/$lighting"
        if ($LASTEXITCODE) { throw "VQA zakończone błędem ($lighting)." }
    }
}
finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
```

Obejrzeć PNG z obu faz, także zbliżenia styków w pełnej rozdzielczości. Zapis odbioru powinien wskazać scenę, kamerę, pogodę i SHA. Wcześniejsze kadry to baza do porównania po redo.

## Pomiary w playerze

- Powtórzyć 34 przebiegi #11 na tym samym sprzęcie i sterowniku, D3D11, 1920×1080, borderless, VSync 0, osobno Low/30 i High/60. Matryca zawiera 4 przebiegi 90 s na `knyszyn-w` i `dk65-07`, 18 przebiegów `qacam` po 45 s na ośmiu ciężkich kaflach i w C, 6 kabinowych po 45 s oraz 6 prób A/B lusterek II, kart liści i far ring. W kabinie zachować ustawienia lusterek klasy II i IV. Raport `artifacts/lead-s25/b11final-measure.log` ma 29 PASS i 5 FAIL w trybie `informational` (`gate_eligible=false`). Przebiegi do szczególnej kontroli pod kątem tris/DC to `cab-bojary-high60`, `cab-maczka-high60`, `cab-mickiewicza-high60`, `ab-mirror-floor-on` i `ab-mirror-floor-off`. Każdy miał p95 16,669–16,670 ms. Porównać do tych samych przebiegów i zapisać klasyfikację metadanych #12.

  ```powershell
  $exe = Join-Path $buildDir 'Kamion.exe'
  pwsh artifacts/build11-s25/measure.ps1 -Steps Measure,Summary -Exe $exe -SlotOwner build12-s25-metrics `
      -OutDir "artifacts/build12-s25/etap$stage/pc-baseline"
  ```

  Skrypt zachowuje historyczny tytuł „Build #11” w podsumowaniu. Tożsamość bieżącego pomiaru brać z EXE, `build-id.json` i metadanych. Do porównań zapisać p50/p95/p99 klatek, GPU i CPU, piki przy streamingu, tris/DC, RAM/VRAM, start sceny oraz logi wyjątków i zamknięć szwów.
- Dodać przejazdy z kabiny i pomiary z aktywnym streamingiem na DW669 (Starosielce/Wiadukt/Krywlany), S8 (kontynuacja z `s8-05` i łącznice `s8-11 ↔ s8-12`) i DW671 (Jeżewo–Tykocin). Sprawdzić przejazd w obu kierunkach, naczepę, styk kolizji, doczytanie kafla, zapory, nawigację oraz spawn Paderewskiego. Dla etapu 2 przejechać też od Krywlan do końca DW678 i w drugą stronę, z kontrolą właściwych łącznic i ograniczeń zestawu z `Data/Plans/d67-etap2/hgv.csv`. Użyć tego samego punktu startu, trasy i prędkości między powtórkami. Sprawdzić w logu, czy mierzony szew faktycznie został przekroczony.
- W Boot sprawdzić dostępność nowych grup, uruchamianie nowych startów i stan kafli przejazdowych. Powtórzyć smoke testy lusterek, sterowania, dźwięku i nawigacji z procedury #11. Po udanym odbiorze uzupełnić `CO-NOWEGO-12.md`.
