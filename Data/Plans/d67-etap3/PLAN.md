# Etap 3 · DK65 N od Moniek do Grajewa

Decyzja właściciela z 30.11.2026. Od zachodniej krawędzi kafla `monki` do Ełckiej w Grajewie oś DK65 mierzy 34 664,76 m. Przez Downary-Plac prowadzi do skrzyżowania z DW670 na Goniądz (km 8,62, węzeł OSM 1134812140), a dalej przez Osowiec-Twierdzę, Biebrzę, Rudę i Koszarówkę. Dojazd do centrum Goniądza należy do korytarza DW670. Synteza kończy pomiar przy skrzyżowaniu w Grajewie (34,43 km). W tym planie przyjęto dalszy punkt audytu północnego na Ełckiej, wewnątrz tej samej komórki.

Źródłami są `artifacts/codex-road-dk65-north-s25/{odcinki.csv,pomiary.json,bdot-lod2.json}` i `artifacts/codex-road-synthesis-s25/pomiary.json`. Geometria i tagi pochodzą z lokalnego PBF 2026-11-08, © OpenStreetMap contributors, ODbL 1.0. Pozycje podano w metrach EPSG:2180 (E, N). Status wszystkich nowych regionów to `definition_only`.

## Kolejność przejazdu i odbiór

1. Pilot obejmuje kafle 01–09 i 12,73 km do wyjścia za Kanałem Rudzkim. Na szwie z Mońkami way 98072434 przecina krawędź w (750347,000; 623683,951). Zapis istniejącej trasy zaokrągla północną współrzędną do 623684 m. Po imporcie uzgodnić punkty obu pasów i współrzędne grafu. Przy zjeździe na Goniądz sprawdzić skręt i miejsce na oczekującą naczepę. Zweryfikować przejazdy kolejowe w km 9,05 i 10,56, niweletę mostu na Biebrzy (way 58806560) i Kanału Rudzkiego (440562862).
2. Kafle 10–23 prowadzą do Grajewa. Skontrolować przeprawę w Rudzie (631865670), sygnalizację i rozdzielone wloty DW665. Ostatni punkt trasy jest końcem przejazdu kontrolnego wewnątrz miasta. Cztery narożne kafle z odcinkiem krótszym niż 173 m oznaczono `no_standalone_start` według ADR 0231. Sprawdzić po obu stronach zamknięcia, kolizje, wysokość i kierunek przejazdu.
3. Jedyny szew osi z dotychczasową siecią prowadzi przez Mońki. Etap 1 (DW669/S8 W) i etap 2 (DW678 na południe od Krywlan) łączą się pośrednio przez istniejącą sieć. [Kolejka budowy](queue.csv) · [Przecięcia osi z krawędziami i identyfikatory OSM](szwy.csv)
4. Po udostępnieniu danych i zakończeniu pomiarów #11 zająć slot heavy. Wykonać ingest i build_region, następnie build_world, eksport trasy i import Win64. Dla szwów, mostów, przejazdów i wlotu DW665 zapisać kadry z kabiny i z góry w High clear oraz High overcast przed poprawkami i po nich. Obejrzeć pary PNG. Przejechać każdy szew w obu kierunkach, wpisać potwierdzone route_links i dopiero po odbiorze dodać sceny do katalogu. Zestaw do próbnego buildu to `Data/build_regions.d67-etap3.json`.

### Odbiór narożnika 12–14 i przejazdów kolejowych 07–08

W kaflu 13 way OSM 23356619 ma 27,70 m osi. Oś mija narożnik (736011, 634111) o 8,80 m i przechodzi przez zachodni bok pod kątem 70,3° od normalnej. Po południowo-zachodniej stronie narożnika brakuje kafla. W próbie przesunięcia szwu 12→13 o 64 m na południe oś w 13 wydłuża się do 95,69 m, a rozmiary kafli 12 i 13 na osi północ–południe wynoszą odpowiednio 1984 m i 2112 m. Zmiana podzieliłaby też wspólną krawędź z 11. Zachowujemy siatkę ADR 0203 i tryb przejazdowy kafla 13 według ADR 0231. Odbiór wymaga jednoczesnego załadowania 12, 13 i 14. Na szwach (736020,354; 634111) i (736011; 634137,073) sprawdzić w obu kierunkach ciągłość pasów, kolizji, pobocza i rowu oraz brak zapór na otwartym połączeniu. Kadr z góry ma pokazać oba szwy i brakującą ćwiartkę. Szczelina w obrysie jezdni lub kolizji blokuje odbiór.

Etap kolei ADR 0217 jest włączony w 07 i 08. Odczyt przypiętego PBF oraz kilometraż z audytu DK65 wskazują poniższe punkty do odbioru. Identyfikatory OSM służą do kontroli wygenerowanych płyt i wyposażenia. W kaflu 08 oba węzły na DK65 mają ten sam ref OSM i dzieli je 34,3 m, więc trzeba obejrzeć całą strefę przejazdu oraz bliskie skrzyżowanie przed szwem z 09. W kaflu 07 osobno odebrać DW670, przyszłą kotwicę fali 24.

| Kafel | Droga | Węzeł OSM | E, N (EPSG:2180) | Położenie na DK65 |
|---|---|---:|---|---|
| 07 | DK65 | 3466269513 | 742994,26 · 628886,85 | km 9,051 |
| 07 | DW670 | 2296357504 | 743364,64 · 628653,65 | — |
| 08 | DK65 | 1134826743 | 741934,27 · 629896,10 | km 10,528 |
| 08 | DK65 | 1124808606 | 741933,88 · 629930,36 | km 10,562 |

Przed pilotem odtworzyć źródła torów przez `build_region` dla 07 i 08, następnie sprawdzić `rail.json`, zgodność płyt z niweletą jezdni i wyposażenia z referencją oraz ciągłość torów na szwie 07→08.

### Powiązanie torów z mostem na Biebrzy (B-207)

[Profil przecięć](rail-profile-b207.csv) zawiera 10 punktów na 07→08 (9 way, w339429573 przecina krawędź dwa razy) oraz 1 punkt na 08→09. Azymut jest liczony od północy do wnętrza kafla docelowego. Znak kierunku OSM oznacza zgodność z kolejnością węzłów (+) albo ruch w odwrotnej kolejności (−). Offset jest mierzony po krawędzi od punktu DK65 z [rejestru szwów](szwy.csv), dodatnio na północ dla 07→08 i na wschód dla 08→09. Odległość do mostu oznacza odległość do końca od strony 08 czynnego przęsła w97087559, w linii prostej i po najkrótszym połączeniu wspólnych węzłów OSM. Graf obejmuje pełne way przecinające obwiednię 07–09. Połączenia grafowe opisują geometrię, a dopuszczalne relacje ruchu kolejowego są `UNVERIFIED`.

Na szwie 07→08 wszystkie 10 przecięć ma odpowiadające osie pamięciowego `rail.Plan` z obu stron. Największa odległość punktu OSM do osi jednego z kafli to 0,007 m. Na 08→09 w1529391757 przecina granicę w (741821,558; 630015,000), 106,56 m na zachód od DK65. Wcześniejszy audyt dawał 106,55 m z uproszczonego wycinka ekstraktora. W 09 etap `rail` jest wyłączony. Współrzędne (741334,240; 630288,990) końca podejścia B-153 wypadają 559,387 m od szwu po osi w1529391757. Rzut końca ma odchylenie poprzeczne 0,001 m i różnicę azymutów 0,009°. Dalej do początku czynnego przęsła pozostaje 23,996 m wzdłuż tej samej osi. Odcinek od szwu do końca podejścia jest pomiarem zakresu przyszłego powiązania.

**Odbiór 09.** Zachować obie kratownice `osowiec-biebrza-rail` w obecnych położeniach, z dotychczasowymi obrysami, materiałami i LOD. Po włączeniu B-153 zachować także jego szyny, podsypkę, słupy i przewody na czynnym przęśle oraz podejściach. Przyszłe powiązanie ma dojść do końca podejścia B-153 z jedną parą szyn, bez szczeliny, uskoku główek, nakładania podsypki, zdublowanego osprzętu i geometrii na historycznym przęśle. Nadpisanie powinno określać granicę własności geometrii na aktywnym torze w kaflu 09. Przed akceptacją porównać obie kratownice w tych samych kadrach High clear i overcast, sprawdzić High/Low i porównać profil główek szyn, skrajnię oraz cienie kontaktowe po obu stronach obu szwów. Rzędne główek, skrajnia i faktyczne styki siatek pozostają `UNVERIFIED` do pełnego odbioru.

Odtworzenie pomiaru z lokalnego PBF oraz nadpisania B-153 z rewizji `c1969ae90`: `wgpy.cmd Data/Plans/d67-etap3/rail_profile.py artifacts/codex-b207-s25`. CSV zapisuje także odległość do osi `rail.Plan` po stronie każdego kafla. Puste pole dla 09 oznacza wyłączony etap.

## Dane lokalne i dalsza weryfikacja

Kontrola PRG i paczek powiatowych przechodzi dla wszystkich 23 rdzeni i pierścieni ±4200 m. W kaflach 22–23 rdzeń leży w powiecie grajewskim (2004), a pierścienie sięgają powiatu ełckiego (2805). Wspólny wycinek PRG WFS dla tych dwóch pierścieni usuwa luki na styku granic z osobnych paczek BDOT10k. Pilot wymaga również przywrócenia dwóch przypiętych plików NMT 2025, `N-34-94-D-a-3-3` i `N-34-94-D-c-1-1`. Są zapisane w [cache.csv](cache.csv) pod `Data/raw/nmt-grajewo-2025`.

- [Godła 1:5000 według produktu i kafla](arkusze.csv) · [Pokrycie rdzenia według obwiedni lokalnych rastrów](pokrycie.csv). W obu produktach wszystkie 44 godła są lokalnie. Obwiednie rastrów pokrywają 100% każdego z 23 rdzeni. Obliczenia obejmują margines 32 m i tolerancję nominalnych arkuszy 2 m (WORKING_VALUE etapu 1). Metodę porównano z 98 lokalnymi godłami. Roczniki arkuszy zapisano w rejestrze. Audyt ORTO z przypiętych plików GUGiK potwierdził 0 braków w 1 543 503 872 pikselach rdzeni na siatce 0,25 m. Wybór roczników dalej na północ pozostaje UNVERIFIED. [Pokrycie masek ORTO](pokrycie-masek-orto.csv)
- [Paczki BDOT10k i budynków według TERYT](paczki-powiatowe.csv). BDOT10k GPKG, LoD1 2024 i LoD2 2017 są dostępne dla powiatów 2008, 2004 i 2805. Tabela obejmuje powiaty z rdzenia, rejestru kafla i pierścienia. Paczki 2805 są przypięte w manifestach pod `Data/raw/gugik-wave21`.
- Przed generacją potwierdzić, że lokalny PBF pokrywa pełne obwiednie nowych kafli. NMPT w dolinie i na nasypach przyda się do odbioru.

## Kotwica `monki` przed falą 21

W rdzeniu Moniek 979 węzłów ma wartość `-9999` w każdym obejmującym je ASC z NMT 2022. Cztery przypięte pliki obejmują wszystkie brakujące współrzędne. Luki tworzą 110 składowych 8-spójnych po 2–10 próbek, w tym po jednej próbce na zachodnim i wschodnim brzegu. Bezpośrednie IDW rdzenia odpada na tych krawędziach.

[Authored override](../../Regions/monki/sources.authored.json) zachowuje NMT 2022 jako źródło podstawowe. [Manifest uzupełniający](../../SourceManifests/gugik-nmt-2025-monki-gap-fill.json) przypina adresy GUGiK i SHA-256 dwóch ASC NMT 1 m PL-EVRF2007-NH z 2025 r. Arkusz `N-34-94-D-a-3-3` dostarcza 414 brakujących próbek, a `N-34-94-D-a-3-4` pozostałe 565. Istniejące próbki pozostają identyczne. Audyt rdzenia w pamięci daje 0 NoData i 0 IDW. Na szwie z `dk65-grajewo-01` liczba wspólnych próbek rośnie z 2048 do 2049. Uzupełniony węzeł (750347, 623462) jest identyczny po obu stronach. Surowa różnica na przecięciu DK65 wynosi nadal 0,097 m (p95 całego szwu 0,406 m, maksimum 2,180 m). Na wschodniej krawędzi zmienia się jeden węzeł (752395, 623571). W odbiorze uwzględnić styk z `monki-e`, którego zastane metadane zawierają 199 NoData.

### Redo po odebraniu fali 20

Po integracji poprawki uruchomić poniższe polecenia z katalogu worktree na gałęzi `regen-wave-21-s25`. Kopia arkusza `83334_1748311_N-34-94-D-a-3-4.asc` jest w dowodach integracji. Można ją odtworzyć z URL z manifestu po sprawdzeniu SHA-256 i rozmiaru. Drugi arkusz korzysta z cache `Data/raw/nmt-grajewo-2025`.

```powershell
$ErrorActionPreference = 'Stop'
$wave = './artifacts/regen-wave-21-s25'
. "$wave/common.ps1"
$guard = Enter-RegionalWave
try {
    $log = "$evidenceDir/logs/redo-monki.log"
    $asc = 'Data/raw/nmt-monki-2025/83334_1748311_N-34-94-D-a-3-4.asc'
    if (!(Test-Path -LiteralPath $asc)) {
        New-Item -ItemType Directory -Force (Split-Path $asc) | Out-Null
        Copy-Item -LiteralPath "$mainRoot/artifacts/codex-gen-integration-s25/nmt-monki-2025/83334_1748311_N-34-94-D-a-3-4.asc" -Destination $asc
    }
    Invoke-WaveStep 'Audyt NMT kotwicy' $python @('-m','tools.worldgen.qa.monki_nmt_audit') $log
    Render-WaveTile 'monki' 'anchor-before'
    Invoke-WithHeavySlot $waveName $log {
        Invoke-WaveStep 'build_region' $python @('tools/worldgen/build_region.py','--region','monki') $log
        Assert-WaveTerrain @('monki')
        Invoke-WaveStep 'kontekst szwów' $python @('tools/worldgen/roads/build_world.py','--region','monki','--context-only') $log
        Invoke-WaveStep 'check-route' $python @('tools/worldgen/roads/build_world.py','--region','monki','--check-route') $log
        Invoke-WaveStep 'build_world' $python @('-u','tools/worldgen/roads/build_world.py','--region','monki') $log
        Invoke-WaveStep 'export-route' $python @('scripts/export-route.py','--region','monki') $log
        Invoke-WaveStep 'KRTG i audyt OSM' $python @('tools/worldgen/navgraph/build_route_graph.py','--region','monki','--strict-restrictions') $log
        Invoke-WaveNavMap 'monki' $log
        Invoke-WaveFidelity 'monki' $log
    }
    Import-Tile 'monki'
    Render-WaveTile 'monki' 'anchor-after'
} finally {
    Exit-RegionalWave $guard
}
```

W `terrain.json` sprawdzić `missing_samples = 0` i `nmt_fallback.samples = 979` dla rdzenia. `nmt_fallback.margin_samples` podaje osobno wypełnienia z arkuszy 2025 poza rdzeniem. Porównać PNG przed/po w High clear i overcast, następnie odebrać pierwszy szew pilota:

```powershell
Invoke-WaveStep 'prepare' pwsh @('-File',"$wave/prepare.ps1",'-Wave20Accepted') $log
Invoke-WaveStep 'chain pilot' pwsh @('-File',"$wave/chain.ps1",'-Pilot') $log
$guard = Enter-RegionalWave
try {
    Invoke-WaveStep 'QA szwu DK65' $python @('-m','tools.worldgen.qa.seams','--tiles','monki,dk65-grajewo-01',
        '--json',"$evidenceDir/seam-monki-01.json",'--md',"$evidenceDir/seam-monki-01.md") $log
    $seam = Get-Content -Raw "$evidenceDir/seam-monki-01.json" | ConvertFrom-Json
    if ($seam.main.summary.seams -ne 1 -or $seam.main.summary.fail_rows -ne 0) {
        throw "Sprawdź $evidenceDir/seam-monki-01.md"
    }
    Render-WaveTile 'monki' 'anchor-after-pilot' 'dk65-grajewo-01'
    Render-WaveTile 'dk65-grajewo-01' 'anchor-after-pilot' 'monki'
} finally {
    Exit-RegionalWave $guard
}
```

Obejrzeć PNG z obu stron szwu w High clear i overcast i wykonać przejazd kontrolny DK65 w obu kierunkach.

## Ograniczenia i punkty zleceń

[Tagi wszystkich 414 odcinków DK65 z kilometrażem i way ID](hgv.csv). Na całej osi występuje `maxaxleload=10` (t/oś). W audycie dróg brak wartości maxweight, maxheight i hgv na osi. Oznakowanie aktualne, ograniczenia węzłowe, skręty i dojazdy do bram są UNVERIFIED. Przed wystawieniem oferty sprawdzić nacisk każdej osi, masę całkowitą, wysokość, relacje skrętów i legalny powrót. Blokować ofertę przekraczającą potwierdzony limit.

| Propozycja | Punkt odniesienia | Warunek uruchomienia |
|---|---|---|
| Mońki → Downary-Plac, dostawa zaopatrzenia | Rejon stacji przy (746545, 626408), OSM n5249550306 | Wybrać bazę startową w Mońkach i zmierzyć wjazd dostawczy, miejsce rozładunku i skręt powrotny. |
| Mońki → magazyn na podejściu do Grajewa | OSM w815479019, (733146, 642830) | Potwierdzić bramę z drogi publicznej i przejazd zestawu bez cofania na DK65. |
| Grajewo → Mońki, ładunek powrotny | OSM w1137716825, (729479, 646524) | Zmierzyć promień przy bramie, plac manewrowy i trasę powrotu przez węzeł DW665. |

Współrzędne POI z syntezy wskazują obiekt do rozpoznania. Pozycje bram, profil ładunku i dostępność dla HGV pozostają UNVERIFIED.
