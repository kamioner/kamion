# BUILD‑12 · bramki po build12-seamfix

**Werdykt wydania #12: FAIL.** Cztery usterki dogrywki przeszły kontrole punktowe. Pełny odbiór pozostaje otwarty. Zakres obejmuje 81 kafli na gałęzi **codex-build12-integ4-s25**, od bazy **2a5dd11a6b739195a32c9b26d9ad085a533d4b34**. Poniżej porównanie z integ3 i odnośniki do [dowodów §5–6](../build12-s25/integration-seamfix/).

| Bramka | Wynik | Integ3 → integ4 |
|---|---|---|
| Przejęcie produktów | PASS | Dwa tory dogrywki, 3 kafle, 88 śledzonych plików w audycie. Wszystkie 17 zmian już weszło przez lidera. 0 plików przekopiowanych w integ4, 0 nieśledzonych, 0 ignorowanych w zakresie. [Lista i SHA](branch-files.csv) |
| Publikacja i SHA‑256 | PASS | 3/3 znaczniki. 582/582 produkty manifestów i 223/223 pliki pomocnicze. 166 produktów manifestów i 5 plików pomocniczych różni się od kopii sprzed seamfix (Jeroniki 129 + 3, Mickiewicza 37 + 2, Mońki 0 + 0). 0 plików poza inwentarzem torów. [Produkty](../build12-s25/integration-seamfix/published-sha256.csv) · [Pliki pomocnicze](../build12-s25/integration-seamfix/published-auxiliary.csv) |
| Route links | PASS | 65 linków, 10 korytarzy, 129 połączeń, maksimum 1,454 m przy limicie 2 m. SHA jak w integ3. Trzy odtworzone trasy startowe zgodne z Git. [Log](../build12-s25/integration-seamfix/route-links.log) |
| Wave corridors | PASS | Etapy 1 i 2 zgodne z planem w obu odczytach. [Log](../build12-s25/integration-seamfix/wave-corridors.log) |
| Tile graph | PASS | 81 kafli, 68 portali, 11 korytarzy, ten sam SHA. [Log](../build12-s25/integration-seamfix/tile-graph.log) |
| Seams §5 | PASS | 89 szwów, 638 dróg, **fail_rows=0**, 0 ostrzeżeń i 209 przejść. Wszystkie liczniki jak w integ3. [Raport](../build12-s25/integration-seamfix/seams.md) · [Podsumowanie](../build12-s25/integration-seamfix/seams-summary.json) |
| Seam_z, pełny rejestr | **FAIL** | Te same 93 pary i 638 próbek. Pomiar podstawowy **594 → 596 PASS, 1 → 0 FAIL, 43 → 42 UNVERIFIED**. Po przekrojach po osi i pomiarze pomostu **64 → 65 par PASS, 2 → 0 FAIL, 23 → 24 UNVERIFIED, 4 → 4 styki narożne**. [Zmiany próbek](seam-z-status-changes.csv) · [Werdykty par](seam-z-coverage-with-focus.csv) · [Surowy JSON](../build12-s25/integration-seamfix/seam-z-registry.json) |
| Cztery usterki seamfix | PASS | 4/4 rozstrzygnięte po publikacji. Punkt w310634008 rozstrzygnięty przekrojem GLB pomostu i kolizji. [Log](../build12-s25/integration-seamfix/focus-published.log) |
| KRTG strict z PBF | PASS | 81/81 bajtowo zgodnych z Resources i integ3, 73 v2 i 8 v3. 0 lokalnych błędów, 26 tych samych ID i sekwencji via-way. Te same 39 niemapowanych wpisów, w tym 19 przycięć, 15 alejek i 5 źródłowych UNVERIFIED (3 niepełne, 2 warunkowe). [Log](../build12-s25/integration-seamfix/krtg.log) · [Powody](krtg-strict-reasons.csv) · [ID via-way](krtg-via-way-ids.csv) |
| KNAV v2 | PASS | 81/81 zgodnych z runnerami, odtworzeniem i formatem v2. Historyczny Douglas–Peucker dla 10 plików (integ3: 11). Zmienił się tylko SHA KNAV Mickiewicza. Wszystkie 162 SHA plików .meta zgodne. [Binarne SHA](navigation-81.csv) · [Pochodzenie 81](inventory-81.csv) |
| Preflight restrykcji i testy nawigacji | PASS | Porównanie z PBF etap 1 z kotwicami 19/19, etap 2 15/15. Testy **94/94 → 94/94** w 76,10 s. [Log testów](../build12-s25/integration-seamfix/nav-tests.log) · [SHA PBF](../build12-s25/integration-seamfix/pbf-sha256.csv) |
| Środowisko GIS | PASS | doctor-gis:ok. [Log](../build12-s25/integration-seamfix/gis-environment.log) |
| Walidator raportowy GIS | **FAIL** | 656 → **654** error. 1209 → 1210 warn, 11 884 info w obu odczytach. 54/81 raportów, w tym 53 z błędami. Te same 27 przerwań z powodu braku plot_canopy.json. Historyczny zestaw 20 kafli ma 174 → **173** error w 14 raportach i 6 tych samych braków wejścia. [Porównanie](gis-compare.log) · [Różnice](gis-differences.json) |
| Budżety GIS | PASS | 77/77 → **77/77** w 58,53 s. Wszystkie cztery zestawy testów. [Log](gis-budget.log) |
| §6 Resources i zakres | PASS | route_links.json, tile_graph.json i region_catalog.json już są na gałęzi i mają te same SHA co integ3. Sprawdzenie katalogu zwróciło 0. Scope 68 i 81, etap 2 identyczny z listą runnera. [SHA](runtime-files.csv) · [Etap 1](../build12-s25/integration-seamfix/scope-1.log) · [Etap 2](../build12-s25/integration-seamfix/scope-2.log) |
| Archiwalne VQA High | PASS | Obejrzano próbę 32 PNG z 3 kafli przed i po, w clear i overcast. W porównanych kadrach nie widać nowych uskoków. Zapory w kadrach granicznych Mońki i Mickiewicza występują w obu fazach. Odbiór przejezdności obu sąsiadów po reimporcie ma status UNVERIFIED. [Plansza 1](vqa-high-1.png) · [Plansza 2](vqa-high-2.png) · [PNG i SHA](vqa-sha256.csv) |

## Cztery naprawy z integ3

| Punkt | Integ3 → seamfix po publikacji |
|---|---|
| **w1525885356, Dojlidy–Mickiewicza**, (780924,717; 591103,000) | Uskok LOD0 i kolizji **+0,115 / +0,115 m → −0,007 / −0,007 m**. Profil Mickiewicza **13,39% → 11,73%** przy limicie 12%. |
| **w310634008, DK65–Jeroniki**, zachodni skraj E 768847,2–768847,4 | Maksimum przekroju LOD0 i kolizji **0,10668 / 0,10691 m → 0,08408 / 0,08449 m**. 80 wspólnych pozycji, w tym wszystkie 3 na dawnym skraju przekroczenia. Próbka osi przy E 768854,500 nadal ma status podstawowy UNVERIFIED, ponieważ filtr oczekuje warstwy drogi, a DK65 ma tam pomost. Na tej konkretnej osi przekrój GLB daje +0,00505 m w LOD0 i +0,00509 m w kolizji przy progu 0,10 m. [Oś pomostu](bridge-axis-focus.csv) |
| **w1151531629, DK65–Jeroniki**, (769368,977; 595199,000) | Nakładka **0,3543 m → jedna powierzchnia** w 8 sondach punktowych. Przekroje z 1198 trafieniami asfaltu i 1197 kolizji także bez nakładki. Różnica na szwie po publikacji **+0,006 / +0,004 m**. |
| **w1178788226, Porosły–Jeroniki**, (770827,000; 594414,042) | Profil QA **27,30% → 5,98%** przy limicie 12%. Szew LOD0 i kolizji **+0,001 / +0,001 m → 0 / 0 m**. |

## Zmiany, dług i zakres odbioru

- Tor 1 przekazał już **11 plików** przez 92f00827986051c3ce2d426b1773b3265f3e5444, tor 2 **6 plików** przez db4a4968ebc7173d0abe2f6f5695c893e20ebcaa. [17 plików przekazanych przez lidera wraz z SHA](seamfix-17-files.csv). W 3 z tych 17 plików SHA surowych bajtów różni się przez LF/CRLF. Pozostałe 14 jest identycznych bajtowo. Po stronie integ4 doszły STATUS.md, raport, skrypty i dowody audytu w katalogu zadania.
- W GIS pozostały 343 nakładania budynku na jezdnię, 256 zgłoszeń kierunku znaku, 22 obiekty na jezdni, 21 przekroczeń pochylenia i 12 drzew w budynkach. Zniknęły dwa błędy profilu, drugi w Mickiewicza poza historyczną grupą 20. Nie ma nowych error. Jedno nowe warn dotyczy w1178788226 w Jeronikach: po wyrównaniu wysokości odchylenie profilu od NMT wynosi 0,55 m RMS przy progu 0,50 m. [Nowe ostrzeżenie](../build12-s25/integration-seamfix/gis-jeroniki-warning-diff.json) Surowe profile bez filtrów walidatora mają 43 → 41 przekroczeń. [Raport GIS](../build12-s25/integration-seamfix/gis-errors.json) · [Profile](../build12-s25/integration-seamfix/roads-qa-grade-check.log)
- Pełny seam_z zwrócił kod 2 ze względu na próbki UNVERIFIED i cztery styki ze wspólnym narożnikiem bez krawędzi. Przekroje po wygenerowanej osi odzyskały Krywlany–Wiadukt w1387403118. Przekrój pomostu rozstrzygnął w310634008. Pozostało **tych samych 40 nierozstrzygniętych próbek co w integ3**, bez nowych identyfikatorów ani współrzędnych. W 37 brakuje trafień blisko krawędzi. W 3 zakres nakładających się rzędnych przecina próg: w563649678 (DW678-02/03), w286988943 (DK65-Mońki-07/Mońki-E) i w244403508 (DK65-04/05). Dojlidy–Mickiewicza ma jeszcze dwie starsze próbki UNVERIFIED, dlatego po usunięciu FAIL para weszła do tej grupy. [Otwarte próbki](seam-z-open-40.csv) · [Porównanie](../build12-s25/integration-seamfix/seam-z-open-vs-integ3.log)
- Pomiar z 6 grudnia, 18:12 CET, wykazał **258,25 GiB wolnych na C:** i **242,52 GiB na E:**. Katalogi startowe kopii poza Git bez Library to **1 186 671 612 B**. Źródło PBR integ3 ma **731/731** zgodnych plików, razem **648 785 751 B**. Na C: brak tych 731 wyjść. Zużycie reimportu i zapas dla playera liczy ponownie lider z E:. [Woluminy](../build12-s25/integration-seamfix/release-disk.json) · [PBR](../build12-s25/integration-seamfix/pbr-source-check.csv)
- Unity, reimport-all, build i przejazdy w playerze pozostają do wykonania przez lidera. Nie zapisano ProjectSettings, Packages, asmdef, Data/raw/derived, Data/Regions/*/generated, torów i kopii zapasowych. W integ4 nie przełączano ani nie scalano main i nie wykonano push.

## Polecenia dla lidera

Najpierw rozstrzygnij otwarte próbki seam_z i bramkę GIS. Przed etapem 2 potwierdź ponowny odbiór fali 20 na ostatecznych danych. Wstrzymaj zapisy do wspólnych wejść od zatwierdzenia rewizji do końca buildu. Polecenia niżej są dla lidera po decyzji o dopuszczeniu aktualnego zestawu przez §5–6. Zachowaj HEAD, etap i liczbę kolejek przy wznowieniu. Uruchamiaj polecenia w tym samym terminalu na pierwszym planie.

Podgląd planu wykonaj na fizycznej ścieżce E:. Po reimporcie zachowaj reimport.complete dla pełnego HEAD, komplet scen i logi prototypów. Przed buildem powtórz i odbierz VQA także dla Jeroniki ↔ Porosły i Dojlidy ↔ Mickiewicza oraz reszty list BUILD-12 i ODBIOR-12. W obu pogodach skontroluj przejazd z obu stron. Wykonuj kolejne części osobno, po potwierdzeniu wolnego miejsca, prefabów, importu i PNG.

```powershell
$repo = 'C:/Users/matma/Documents/Claude/kamion'
Set-Location $repo
git switch main
if ($LASTEXITCODE -or (git status --porcelain)) { throw 'Wymagany czysty main.' }
git merge --no-ff codex-build12-integ4-s25
if ($LASTEXITCODE) {
    git status --short
    throw 'Połącz równoległe wpisy STATUS.md, następnie git add STATUS.md i git merge --continue.'
}
# Przypnij rewizję po dopuszczeniu aktualnego zestawu przez §5–6.
$releaseSha = git rev-parse HEAD
if ($LASTEXITCODE -or (git status --porcelain)) { throw 'Wymagany czysty snapshot Git.' }
Get-PSDrive C,E
pwsh scripts/new-agent-worktree.ps1 -Name build12-s25 -Base $releaseSha -Drive E -NoLibrary
if ($LASTEXITCODE) { throw 'Nie utworzono worktree.' }
Set-Location E:/kamion-wt/build12-s25
if ((Get-Item Data/raw/derived).LinkType -ne 'Junction') { throw 'Sprawdź połączenie z publikacją.' }
$stage = 2  # 1 po decyzji o wariancie 68 kafli
$wg = "$repo/scripts/cli-jobs/wgpy.cmd"
& $wg -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport
if ($LASTEXITCODE) { throw 'Niekompletne wejścia reimportu.' }
pwsh scripts/cab-lod0.ps1 -Require
if ($LASTEXITCODE) { throw 'Brak wymaganej kabiny LOD0.' }

# Uzupełnij 731 wyjść PBR ze sprawdzonej kopii integ3.
$integration = "$repo/.claude/worktrees/codex-build12-integ3-s25"
foreach ($asset in Import-Csv "$repo/artifacts/codex-build12-integ3-s25/shared-assets.csv") {
    $from = Join-Path $integration $asset.path
    $dest = Join-Path (Get-Location).Path $asset.path
    if ((Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash -ine $asset.lane_1) {
        throw "Niezgodne źródło: $($asset.path)"
    }
    if (Test-Path -LiteralPath $dest) {
        if ((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ine $asset.lane_1) {
            throw "Inna wersja PBR: $($asset.path)"
        }
    } else {
        New-Item -ItemType Directory -Force (Split-Path -Parent $dest) | Out-Null
        Copy-Item -LiteralPath $from -Destination $dest
        if ((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ine $asset.lane_1) {
            throw "Błąd kopii PBR: $($asset.path)"
        }
    }
}

$phoneLock = "$repo/artifacts/locks/PHONE_RUN"
if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
$import = 'artifacts/regen-wave-18-s25/reimport-all.ps1'
foreach ($candidate in 1,2) {
    pwsh -NoProfile -File $import -Build12Stage $stage -Lanes $candidate -WhatIf
    "Podgląd $candidate torów, exit=$LASTEXITCODE"
}
$lanes = 1  # wybierz 2 wyłącznie po sprawdzeniu podglądu

# Przejrzyj wyliczony budżet. Uruchom dalsze polecenia po potwierdzeniu miejsca.

$owner = 'build12-s25-truck'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy dla TruckBuild.' }
try {
    pwsh artifacts/build11-s25/measure.ps1 -Steps TruckBuild -SlotOwner $owner
    if ($LASTEXITCODE) { throw 'TruckBuild nie przeszedł.' }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
# Potwierdź prefaby TRAKT i naczepy wraz z .meta i przejrzyj git status --short.
if (git diff --name-only -- game/ProjectSettings/QualitySettings.asset) {
    git checkout -- game/ProjectSettings/QualitySettings.asset
}
if (git status --porcelain) { throw 'Sprawdź zmiany po TruckBuild.' }
if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
pwsh -NoProfile -File $import -Build12Stage $stage -Lanes $lanes
if ($LASTEXITCODE) { throw 'Reimport nie przeszedł.' }
if (-not (Test-Path "artifacts/build12-s25/run/etap$stage/reimport/$releaseSha/reimport.complete")) {
    throw 'Brak stempla reimportu dla bieżącego HEAD.'
}
pwsh scripts/build-12.ps1 -Stage $stage
if ($LASTEXITCODE) { throw 'Preflight scen nie przeszedł.' }

# Przykładowe kadry dla czterech punktów. Dodaj ujęcia dokładnych przekrojów
# i pozostałe pozycje według BUILD-12 i ODBIOR-12.
$checks = @(
    @{tile='dk65-01'; other='dk8-s8-jeroniki'; cameras='edge-south,s8-corner-eye'}
    @{tile='dk8-s8-jeroniki'; other='dk65-01'; cameras='edge-north,route-s0159'}
    @{tile='dk8-s8-jeroniki'; other='bialystok-porosly'; cameras='edge-east,route-s1428'}
    @{tile='bialystok-porosly'; other='dk8-s8-jeroniki'; cameras='edge-west,route-s0159'}
    @{tile='bialystok-dojlidy'; other='bialystok-mickiewicza'; cameras='edge-north,route-s0152'}
    @{tile='bialystok-mickiewicza'; other='bialystok-dojlidy'; cameras='edge-south,dw678-seam-dojlidy'}
)
$owner = 'build12-s25-vqa'
if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy dla VQA.' }
try {
    foreach ($light in 'clear','overcast') {
        foreach ($check in $checks) {
            foreach ($neighbours in 'none',$check.other) {
                if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
                $dir = "$repo/artifacts/build12-s25/etap$stage/vqa/$($check.tile)/$neighbours/$light"
                $qa = @('-Scene',"World_$($check.tile)_High",'-Tier','High','-Pc','-BuildTarget','Win64',
                        '-Width','1920','-Height','1080','-Lighting',$light,'-Neighbours',$neighbours,
                        '-Cameras',$check.cameras,'-OutputDir',$dir)
                pwsh scripts/visual-qa.ps1 @qa
                if ($LASTEXITCODE) { throw "VQA nie przeszło: $dir" }
            }
        }
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}

# Po obejrzeniu PNG i adekwatnej kontroli obu kierunków.
if (git diff --name-only -- game/ProjectSettings/QualitySettings.asset) {
    git checkout -- game/ProjectSettings/QualitySettings.asset
}
if (git status --porcelain) { throw 'Zapis Unity wymaga przeglądu przed buildem.' }
if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
pwsh scripts/build-12.ps1 -Stage $stage -Build
if ($LASTEXITCODE) { throw 'Build Win64 zakończył się błędem.' }

# Przepisz rzeczywisty katalog z wiersza EXE.
$buildDir = '<katalog z wiersza EXE>'
$meta = Get-Content -Raw (Join-Path $buildDir 'build.json') | ConvertFrom-Json
& $wg -X utf8 -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log
if ($LASTEXITCODE) { throw 'Sceny playera nie zgadzają się z zakresem.' }
& $wg -X utf8 -B scripts/package-windows.py $buildDir --dry-run 2>&1 |
    Tee-Object "$repo/artifacts/build12-s25/package-build12-dry-run.txt"
if ($LASTEXITCODE) { throw 'Sucha próba paczki #12 nie przeszła.' }
```
