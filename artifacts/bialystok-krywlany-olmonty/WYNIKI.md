# Kafel 16 — Krywlany i Olmonty, ADR 0376

**Wygenerowany offline. Odbiór przejazdu otwarty.** Gałąź tile-bialystok-krywlany-olmonty-s25, produkty d92d5a9a1 i ab0ecb837. Poprzednia blokada stagingu rozwiązana po scaleniu main. Nie usuwać prywatnego worktree przed odebraniem Data/raw/derived/bialystok-krywlany-olmonty (949 596 074 B, poza Git).

## Dane i wyniki

- Z samego pinu NMT do kompletnego Data/Regions/bialystok-krywlany-olmonty z grafem, budynkami, terenem, ORTO, manifestem, trasą, trzema relacjami ograniczeń, kontrolami i generated. Ponadto manifest far-field, KRTG i meta w CabDisplay/Nav, ADR 0376, STATUS.md i dowody. Brak ręcznych korekt dróg.
- Prywatny staging 15 plików, 601 339 221 B. Wszystkie 6 SHA build_manifest zgodne. EPSG:2180 [776971,587007,779019,589055], kotwica [777995,588031,145.66]. GUGiK NMT 2025 PL-EVRF2007-NH 2049², 136,40–161,50 m, 0 luk, ORTO 8192². © OpenStreetMap contributors ODbL, podlaskie-261108.osm.pbf.
- 146 węzłów, 154 krawędzie, 755 budynków. High 64 GLB 575 827 644 B, Low 64 GLB 267 932 976 B. build_world 983,62 s → 923,36 s. W 18 końcowych kadrach max High 1 407 477, Low 452 830 trójkątów. Zero powyżej 2 mln High (próg porównawczy ADR 0327). Pierwszy przebieg High max 2 468 223. Zmienione kamery trasy, brak pomiaru FPS. Pięć lane_blind_end poza trasą, zero podejrzanych par zapór.
- N–E 1779 m, 890 punktów. Na 1610–1614 m dach przy lokalnym [857.7,-109.4] przecina obrys, 1 kolizja i 2 grupy wizualne (before/route_obstacles.json). **Nie udostępniać N–E bez korekty**. Zmiana kierunku nie usuwa budynku.
- Po przebudowie E–N od Olmont przez Nadrzeczną, Ordynacką i Wiosenną, 17 węzłów, 881 punktów, 1760,7 m. Zero kolizji i trafień wizualnych. Jedyna próbka bez nawierzchni [777936.78,589055.479] już poza N. Żadna z trzech zabronionych par nie występuje na trasie. Minimalny promień okręgu przez trzy kolejne próbki 5,07 m przy [778672.711,587906.584] na rondzie. To przybliżenie toru. Przejazd zestawu, znaki, aktualne ograniczenia, działka i wjazd UNVERIFIED.
- Obejrzano pięć zestawień ORTO–GLB i mapy QA (views.jpg, qa-views.jpg). Widać obieg ronda i wyloty, las przy Wiosennej, otwarte pola na południu. Ciągłość otwartej przestrzeni lotniska wymaga wspólnego kadru z Krywlanami. Szwy N 1 droga, W 7 dróg, po 0 FAIL i UWAGA. Z na granicy niepełne, np. Wiosenna 152,53 m i brak próbki sąsiada. Niweleta GLB i pobocza UNVERIFIED. E brak region.yaml sąsiada, S poza planem.
- Cztery zestawy bazowo 77 passed, końcowo 75 passed i 2 skipped z powodu braku instancji i chunków bazowych w prywatnym derived (budget-after.log). GIS szwy, zwężenia i ograniczenia 251 passed. Pełne tests/gis wymaga kopii bazowej i możliwości zapisu innych kafli. Brak Unity, Win64 i VQA High clear/overcast. Brak sceny bazowej, kontrola PBR Medium wykazała 245 brakujących plików poza zakresem zapisu.

## Odtworzenie i odbiór lidera

W tym worktree po przygotowaniu wejść. worker.ps1 zawiera polecenia QA oraz commit WIP. run.txt podaje czasy i kody obu przebiegów, ostatnie 12 wywołań zakończyło się kodem 0. sha256.txt obejmuje region i prywatne produkty. Pierwsze błędy drukowania szwów w cp1250 usunięto przez PYTHONUTF8.

~~~powershell
$rid='bialystok-krywlany-olmonty'
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD
$env:KAMION_OFFLINE='1'
& $wg -B tools/worldgen/wave_inputs.py artifacts/codex-bialystok-prep-s25/wejscia --tiles $rid --write
& $wg -B tools/worldgen/build_region.py --region $rid --offline-index
$owner="tile-$rid-s25"
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'Brak slotu'}
try { & "./artifacts/$rid/worker.ps1" } finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
~~~

Lider odbiera derived i sprawdza SHA, naprawia konflikt dachu z jezdnią po weryfikacji obrysu, powtarza obie trasy i GIS z bazą. Następnie PBR, import Win64 i VQA wg PRZEPIS pod heavy po PHONE_RUN, przejazd N/W/E z sąsiadami. Po odbiorze uzgodnić region_menu, region_catalog, build_regions, route_links i tile_graph.
