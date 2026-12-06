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

# Render próbny dla obu stron szwu. Powtórz z -Neighbours none, kamerami dokładnych punktów,
# oraz dla pozostałych pozycji według BUILD-12 i ODBIOR-12.
$owner = 'build12-s25-vqa'
if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy dla VQA.' }
try {
    foreach ($light in 'clear','overcast') {
        if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
        pwsh scripts/visual-qa.ps1 -Scene World_dk65-01_High -Tier High -Pc -BuildTarget Win64 `
            -Width 1920 -Height 1080 -Lighting $light -Neighbours dk8-s8-jeroniki `
            -Cameras 'edge-south,s8-corner-eye' -OutputDir "$repo/artifacts/build12-s25/etap$stage/vqa/dk65-01/$light"
        if ($LASTEXITCODE) { throw "VQA DK65 nie przeszło ($light)." }
        if (Test-Path -LiteralPath $phoneLock) { throw 'Unity czeka na zwolnienie PHONE_RUN.' }
        pwsh scripts/visual-qa.ps1 -Scene World_dk8-s8-jeroniki_High -Tier High -Pc -BuildTarget Win64 `
            -Width 1920 -Height 1080 -Lighting $light -Neighbours dk65-01 `
            -Cameras 'edge-north,route-s0159' -OutputDir "$repo/artifacts/build12-s25/etap$stage/vqa/dk8-s8-jeroniki/$light"
        if ($LASTEXITCODE) { throw "VQA Jeronik nie przeszło ($light)." }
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


