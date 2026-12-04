# Odbiór partii 4 po publikacji #12

## Kolejność i wspólne wejścia

1. Zachowaj identyfikator buildu #12, migawki źródeł, manifesty, SHA-256 wybranych GLB i grafów oraz pozycje kamer. Pracuj w docelowym checkoucie lidera, po publikacji #12. Scalenie `git merge --no-ff codex-post12-integ4-s25`.
2. Sprawdź `artifacts/locks/PHONE_RUN` i zajmij `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner post12-integ4-odbior`. Zwolnij po całym przebiegu przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner post12-integ4-odbior`.
3. Na imporcie #12 wykonaj bazowe rendery dla każdej kamery. Po przebudowie z [listy kafli](kafle.csv) i imporcie powtórz dokładnie te same ustawienia. Dla każdej fazy i pogody użyj osobnego katalogu.

   ```powershell
   pwsh scripts/visual-qa.ps1 -Scene <scena> -Tier High -Pc -BuildTarget Win64 -Lighting clear -OutputDir <faza>/clear
   pwsh scripts/visual-qa.ps1 -Scene <scena> -Tier High -Pc -BuildTarget Win64 -Lighting overcast -OutputDir <faza>/overcast
   ```

4. Sprawdź cztery wymagane pakiety budżetowe, SHA manifestów/GLB/grafów i rzeczywiste czasy klatek w playerze Win64. Globalny hash Pythona w preflight zmienia stemple `world` i `tile`. Otwórz nową falę po #12 z jawnie przypiętymi parami planów, PNG/JSON CHM i kompletem plików Radul. Jeżeli używasz automatu `chain`, przekaż plany jawnie w tym etapie dla członków partii szwu. Zwykłe wywołanie `chain` nie podaje tych argumentów.

## Knyszyn — geometria przed normalnymi

Zachowaj te same wejścia terenu i opcje generatora przez trzy przebiegi. Gdy plan przesuwa wspólny narożnik, sprawdź sąsiadów z CSV. W razie rozbieżności rozszerz partię, zbierz ponownie oba zestawy migawek i porównaj nowy komplet danych.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$batch = 'artifacts/post12-integ4-odbior/seams'
$tiles = @('knyszyn-w', 'knyszyn')
function Invoke-WorldGen {
    & $wg -B @args
    if ($LASTEXITCODE -ne 0) { throw "Generator zwrócił $LASTEXITCODE" }
}
foreach ($tile in $tiles) {
    Invoke-WorldGen tools/worldgen/roads/build_world.py --region $tile --terrain-seam-snapshot "$batch/$tile-geometry.json"
}
$geometry = $tiles | ForEach-Object { "$batch/$_-geometry.json" }
Invoke-WorldGen -m tools.worldgen.terrain_mesh.seams --out "$batch/geometry.json" @geometry
foreach ($tile in $tiles) {
    Invoke-WorldGen tools/worldgen/roads/build_world.py --region $tile --terrain-seam-plan "$batch/geometry.json" --terrain-lighting-snapshot "$batch/$tile-light.json"
}
$lighting = $tiles | ForEach-Object { "$batch/$_-light.json" }
Invoke-WorldGen -m tools.worldgen.terrain_mesh.edge_lighting --out "$batch/light.json" @lighting
foreach ($tile in $tiles) {
    Invoke-WorldGen tools/worldgen/roads/build_world.py --region $tile --terrain-seam-plan "$batch/geometry.json" --terrain-lighting-plan "$batch/light.json"
}
```

Zestaw w obu manifestach `terrain_seam_plan_sha256` i `terrain_lighting_plan_sha256` z `Get-FileHash` dla planów. Obowiązuje jedna zgodna para. Gdy wystąpi jawny załom `terrain_crease`, dołącz jego JSON przez `--authored-overrides` podczas tworzenia planu normalnych. Zaimportuj oba kafle przez `pwsh scripts/import-region.ps1 -Region <kafel> -BuildTarget Win64`. Skontroluj `chunk_7_6` / `chunk_0_6` przy E 760587, N 612047, obie pogody i obie strony szwu podczas zmiany LOD. Zmierz geometrię i jasność terenu obok drogi, na jej podparciu i w czterech narożnikach.

## Kamery i kryteria

| Obszar | Kryterium w Unity i playerze Win64 |
|---|---|
| C, Dojlidy i Radule | Przy Andersa sprawdź jedną instancję remizy, zgodność kotwy, obecność obu obrysów i bramę w `fire_station_route`, `fire_station_abeam`, `fire_station_ref7197`. W `s8-09) sprawdź przyleganie cokołu, kolizję i powrót bryły regułowej po odrzuceniu assetu. W Dojlidach przygotuj CHM v2 po udostępnieniu zgodnego NMPT i NMT. Na `photo_P11-056` obejrzyj krawędź koron i HLOD. B-271 to audyt dojść do zebr w C i Dojlidach, kamery są w [raporcie B-271](../codex-b271-s25/WYNIKI.md). |
| DK65-04/05 | Obejrzyj skraj i otwarcie lasu z drogi oraz podczas przejścia LOD do HLOD i dalszego pierścienia. Zestaw raport ważności próbek, zachowane polany i triangulację. Pierścień sąsiadów odśwież wtedy, gdy zmienił się odczyt CHM lub geometria. |
| Woda | Dla Tykocina odśwież też `water_banks.json` przez `wgpy.cmd -B tools/worldgen/streetscape/water_banks.py --region tykocin`. Obejrzyj kontakt i pas szuwarów tam, gdzie przyjęto i odcięto OSM, oraz ciągłość tafli na narożnikach. Dla DK65-02/03 powtórz `water-deck-west`, `top-water-seam` i [kamerę uzupełnienia osi](../codex-b263-s25/WYNIKI.md). Sprawdź brzegi i prześwit pod mostami przy wąskich taflach rezerwowych. |
| Bokiny i Biebrza | Obejrzyj kapy, dylatacje, najazdy i korpusy przyczółków z obu stron. Zweryfikuj cztery podstawy, skosy i skrzydła w siatkach High i Low oraz kolizji. W `dw678-09` zachowaj układ asymetrycznych kap przy odwróceniu kierunku osi w próbie. |
| DW671 i Osowiec | W `dw671-tykocin-01` skontroluj przejazd, żłobki, szyny, rogatki i światła, z obu stron oraz z góry. Osobno nałóż pilota trakcji na chunki `0_5`, `1_5`, `1_6` i sprawdź migotanie przewodów, zapas siatki oraz przejścia dzielonego mesha. Dla `dk65-grajewo-07` użyj kamer `b272_south,b272_north,b272_above` i sprawdź profil na czterech główkach szyn, dwa styki dojść i obecność wpisu `pedestrian_crossings` w `rail.json`. [Pilot i kamery](../codex-b272-s25/WYNIKI.md) |
| Shader | Na istniejących danych C i Kleebergi przejdź cykl dnia o `+3°`, `−1°`, `−6°`, `−16°`. Na D3D11 porównaj udział świateł, przejście atlas → pierścień i stabilność okien przy ruchu oraz przesunięciu origin. Obejrzyj High clear i overcast, następnie nocne przejścia. B-269 i B-270 wdraża nowy player Win64 ze skompilowanymi shaderami. |
| Telemetria | W nowym katalogu uruchom poprawnie wskazaną scenę i sprawdź indeks startowy, zmiany scen, początek okna QPC i zgodność czasu oraz próbek. Drugi przebieg z uciętym oknem powinien dać `INVALID`, choć scena jest poprawna. Zestaw kod wyjścia playera z danymi wrappera. |

Dla pozostałych produkcyjnych kafli buduj `wgpy.cmd -B tools/worldgen/roads/build_world.py --region <kafel>` na wejściach fali po #12 i importuj `pwsh scripts/import-region.ps1 -Region <kafel> -BuildTarget Win64`. Dla KRTG v4 z poprzedniej partii najpierw przygotuj właściwy graf drogowy i potwierdź zgodność czytnika w playerze.
