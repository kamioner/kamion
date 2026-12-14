# Antoniuk · DO POPRAWY

Stan wejściowy 1c61679c0, ADR 0363. Prywatny staging zweryfikował 15 plików (614 182 637 B). Brak zgody na odbiór przejazdu Win64.

## Granice i integracja

[Kontrola geometryczna](seams.md) · [Dane](seams.json). Względem [wcześniejszego odbioru](../bialystok-antoniuk/WYNIKI.md) zakres wzrósł z 2 do 4 szwów i z 38 do 77 dróg. Nadal 0 FAIL i 2 UWAGA. JSON zawiera 29 wpisów PRZEJŚCIE. Po zapisie obu plików drukowanie Δ w CP1250 zakończyło się błędem. Do powtórki ustawić PYTHONIOENCODING=utf-8.

| Sąsiad | Drogi | Na trasie | UWAGA | PRZEJŚCIE |
|---|---:|---:|---:|---:|
| Bema | 24 | 0 | 0 | 10 |
| Maczka | 23 | 0 | 2 | 6 |
| Sienkiewicza | 15 | 1 | 0 | 7 |
| DW669 Bacieczki | 15 | 0 | 0 | 6 |

Na w25899430 przy Maczka różnice osi 0,101 i 0,144 m na krótkim odcinku 5,1 m wymagają kontroli w grze. Start na Hetmańskiej leży już za granicą Bema. Sama trasa kontrolna nie sprawdza wjazdu od południa.

Dla codex-bialystok-integ2-s25. W region_menu.authored.csv kafel ma etap 0. W region_catalog jest tylko w candidates, poza aktywnym regions. Po odbiorze przenieść go do aktywnego katalogu, sprawdzić menu i build_regions. Odświeżyć route_links.bialystok-candidates.csv (4 nieaktualne wpisy missing_graphs), połączyć kierunki jezdni w route_links.yaml i wyeksportować runtime route_links.json. Oba pliki połączeń mają 0 wpisów Antoniuka. Przejazd przez streaming pozostaje UNVERIFIED. Sprawdzić zwłaszcza wjazd od Bema oraz wyjazd w623784294 na wschodzie. Bez zmian plików wspólnych.

## Porównanie GIS

Po lewej ortofoto GUGiK z 27.05.2024, po prawej ten sam wycinek 120 × 120 m z grafem dróg (błękit) i trasą (pomarańcz). [Źródła](../../research/refs-bialystok-antoniuk/README.md) · © OpenStreetMap contributors, ODbL 1.0 · [generator](pairs.py). Obejrzano 12 par. Na 0 i 3 trasa biegnie wschodnią jezdnią Hetmańskiej. Na 4 pokrywa się w planie z wiaduktem, bez potwierdzenia prześwitu. Na 1 brakuje części alejek między garażami. W 11 dojazd przy torach nie daje podstaw do otwarcia zleceń HGV.

![Okna 0–2](gis-0.png)
![Okna 3–5](gis-1.png)
![Okna 6–8](gis-2.png)
![Okna 9–11](gis-3.png)

## Testy i produkty

- [Testy GIS i cztery wymagane pliki](tests.txt) dały 77 zaliczeń, w tym 2 regionalne. Dwa pominięcia w world_v31 i hero_bridge z powodu braku instancji i chunków bazowych. Typologia 0238 bez błędu. 24/24 przecięcia z szwy.csv zgodne z końcami krawędzi do 0,005 m.
- [Budżet miejski przed przebudową](before.txt). Selekcja po nazwie pominęła kandydata, dlatego [test lokalny](test_antoniuk.py) wywołuje test_tile_frame_budget bezpośrednio. High 3 281 689 / 3 600 000, Low 1 583 421 / 1 550 000. Oba maksima na route_s0148. Low przekracza limit o 33 421. Po pełnej regeneracji powtórzyć pomiar i w razie utrzymania przekroczenia zoptymalizować Low. Wynik po przebudowie UNVERIFIED.
- [build_region](region.txt) odtworzył wysokości i orto. Przed i po 1307 węzłów, 1558 krawędzi i 2464 budynki. Jedna różnica grafu, dodatkowy maxspeed:backward 20 z OSM na w166604066:1780430418-1780430413. Do odbioru przywrócono wejściowy graf i manifest. [Eksport trasy](export.txt) po próbie budowy zgodny z wejściem po odczycie JSON, 27 węzłów, 1034 próbki, 2067,72 m. Brak zmian danych kafla.
- [build_world](world.txt) przerwany po komunikacie 6819,8 s o 64 chunkach dróg. Errno 28 podczas zapisu chunk_3_1.low.glb, na C wolne 0 B. [Spis plików](partial.csv) obejmuje 51 GLB z długością zgodną z nagłówkiem oraz jeden pusty. Usunięto tylko te własne niekompletne produkty GLB z prywatnego stagingu. Slot heavy zwolniony. Pozostałe pliki pośrednie nie stanowią zestawu do importu.
- **Nie wykonano** importu Win64, VQA High clear/overcast przed i po, porównania renderów z fotografiami ani przejazdu zestawem. Brakuje pełnych GLB, Library i połączeń runtime. Załączone obrazy są wyłącznie dowodem GIS. Bez ingerencji w ProjectSettings, Packages i wspólne dane.

## Wznowienie przez lidera

Zapewnić przestrzeń na kompletny świat i Unity Library w prywatnym worktree. [Poprzedni pełny świat](../bialystok-antoniuk/WYNIKI.md) zajmował 1 428 624 664 B samych GLB. Poniższe polecenia dotyczą bieżącego prywatnego stagingu na C. W nowym worktree najpierw powtórzyć stage-tile.ps1 i build_region.py --offline-index. Po udanym imporcie pod slotem heavy wykonać visual-qa dla obu warunków i przejazd po integracji route_links. Przed startem Unity sprawdzić PHONE_RUN i zajętość projektu.

~~~powershell
$owner = 'odbior-bialystok-antoniuk-s25'
$wg = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$env:PYTHONIOENCODING = 'utf-8'
$env:KAMION_OFFLINE = '1'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu' }
try {
    cmd /c $wg tools/worldgen/roads/build_world.py --region bialystok-antoniuk --context --refresh-restrictions
    if ($LASTEXITCODE) { throw 'build_world' }
    cmd /c $wg scripts/export-route.py --region bialystok-antoniuk
    if ($LASTEXITCODE) { throw 'export-route' }
    cmd /c $wg -m pytest -q -s artifacts/odbior-bialystok-antoniuk-s25/test_antoniuk.py
    while (Test-Path 'C:\Users\matma\Documents\Claude\kamion\artifacts\locks\PHONE_RUN') { Start-Sleep 60 }
    pwsh scripts/import-region.ps1 -Region bialystok-antoniuk -BuildTarget Win64 -MaterialTier High
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
~~~
