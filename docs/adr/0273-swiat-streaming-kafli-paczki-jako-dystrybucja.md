# ADR 0273 — jeden model świata: ciągły streaming kafli, paczka regionu = jednostka dystrybucji (PC główny, A16 Low drugorzędny)

Status: Proposed (chmura D r4, zadanie D12, gałęzie `regionpacks-0234` = PR #112 i `streaming-0235` = zamknięty PR #114),
2026-11-15. Kod C# **nieskompilowany w Unity** (czysta logika uruchomiona pod .NET 8 + NUnit, patrz „Testy”). Do weryfikacji
i scalenia przez lidera. Rozstrzyga konflikt koncepcyjny z recenzji `docs/reports/REVIEW-2026-11-15-s22-code-112.md` i `-114.md`.
Powiązane: D67 (korytarz, docelowo paczki), D73 (Windows = platforma główna, ADR 0260), D74 (wymagania PC jak w dwóch
symulatorach ciężarówek SCS, ADR 0260 uzup.), ADR 0234 (paczki, AssetBundles), ADR 0235 (streaming kafli, floating origin),
ADR 0229 (`-Regions`, menu), ADR 0261 (build Windows), ADR 0082 (safety net), `docs/10` §3 (Core + Region Packs, regiony
spinane przez punkty wejścia).

## Kontekst
- #112 zakładał „jeden region naraz, pełna scena, szwy zamknięte”: `Prepare` robił globalne `UnloadAll(true)`, paczka
  zawierała tylko `World_<id>[_High]`. #114 zakładał „kilka regionów naraz, sceny `World_<id>[_High]_Tile` addytywnie”, ale
  tylko z buildu. Razem: streamer uznałby sąsiada z paczki za „nie w buildzie”, a przygotowanie sąsiada z paczki
  zniszczyłoby bieżący region.
- D73: platformą główną jest Windows; D74: wymagania jak w ETS2/ATS (minimalne 8 GB RAM, GPU 2 GB VRAM, tier Low 30 fps;
  zalecane 12 GB RAM, tier High 60 fps; dysk ≤ 25 GB — WORKING_VALUE). Gracz takiej klasy gier jedzie setki kilometrów
  bez ekranów ładowania.
- Jak robią to symulatory ciężarówek z otwartą mapą (opis ogólny, bez cudzego kodu): mapa jest podzielona na sektory
  wczytywane w tle wokół pojazdu w promieniu zależnym od prędkości; świat bazowy i dodatki mapowe to archiwa danych
  montowane przy starcie, a system streamingu nie rozróżnia, z którego archiwum pochodzi sektor — dodatek „dokleja” sektory
  na granicy mapy bazowej. Ekran ładowania jest tylko przy starcie / wczytaniu zapisu.
- Dane w gicie: kafle korytarza 2048 m (`tile_graph.json`, 21 kafli, korytarz D67 = 17), `WORLD_MEMORY` Low/High każdego
  regionu z logów importu cytowanych w ADR regionów (tabela ADR 0234 §7; C 124,2 / 267,0 MB, Maczka 153,2 / 420,4 MB …).

## Rozważone warianty
| wariant | ocena |
|---|---|
| A. tylko paczki, jeden region naraz (#112 bez zmian) | **odrzucony**: na PC nie ma powodu pamięciowego, żeby zatrzymywać jazdę na szwie co ~2 km; korytarz D67 = 16 ekranów ładowania; sprzeczne z D74 |
| B. tylko streaming, cały świat w buildzie (#114 bez paczek) | dobry na start PC (korytarz High ≈ 2,4–3,4 GB ESTIMATED wobec 25 GB), ale bez ścieżki dodatków (docs/10 §3), poprawek pojedynczego kafla i bez wersji telefonowej (APK ≤ 2 GB, D67) |
| **C. połączenie (wybrany)** | jeden runtime (streaming), dwa źródła treści (build lub paczka), paczka niesie dokładnie te sceny, które streaming otwiera |

## Decyzja
1. **Region = jednostka treści** o scenach {pełna `World_<id>`, kafel `World_<id>_Tile`} × tier treści {Low, High}
   (`RegionScenes`). Pełna scena służy tylko startowi z menu (ciężarówka, kamera, światło, bootstrap); każdy inny region
   w trakcie jazdy przychodzi jako scena kafla (ADR 0235 §2).
2. **Runtime = ciągły addytywny streaming kafli** (ADR 0235) nad sumą regionów dostępnych w danej instalacji. Region
   niedostępny (brak w buildzie i brak paczki) = szew zamknięty jak dziś (bariera + zamknięcie 60 m przed krawędzią) —
   zawsze bezpieczny fallback, nigdy dziura.
3. **Źródła treści** (`ITileSceneSource`, kolejność): (a) build gracza (`-Regions`, `RegionBuildList` dokłada `_Tile`),
   (b) zainstalowana paczka (AssetBundle). Paczka zawiera **pełną scenę i scenę kafla w jednym bundlu** (wspólne zasoby
   regionu zapisane raz; `RegionPackCommands`, manifest `scenes[]` = obie). Streamer przed `LoadSceneAsync` kafla z paczki
   woła `IRegionPackProvider.Acquire(region, tier)`, po zakończonym `UnloadSceneAsync` — `Release`.
4. **Liczenie referencji zamiast globalnego zwalniania** (`RegionPackLeases`): każdy bundel ma licznik dzierżaw kluczy
   `<region>|<tier>`; `common` (ciężarówka, PBR, shadery) zwalniany dopiero, gdy nie jest trzymany żaden region. Menu ma
   własną dzierżawę (zwalnianą, gdy aktywna scena opuści region), streamer — po jednej na kafel. Brak `UnloadAll` w ścieżce
   ładowania.
5. **Dystrybucja per platforma:**
   - **PC (główna):** gra bazowa = build Windows z regionami bazowymi w `-Regions` (bez pobierania, bez hashowania przy
     starcie, najkrótsze ładowanie). Paczki `-Target Win64` (`build-region-packs.ps1 -Target Win64 -InstallLocal`) to
     dodatki mapowe (kolejne regiony/kraje, docs/10 §3) i poprawki pojedynczych regionów. Pakowanie instalatora PC — H9
     (ADR 0271) bierze build + opcjonalny katalog paczek.
   - **Android (drugorzędny, tier Low):** APK z C (224 MB) + paczki Low przez `adb push` (ADR 0234 §5); streaming na A16
     dopiero po pomiarze (pkt 7).
6. **Budżety pamięci świata per tier** — suma `WORLD_MEMORY` kafli rezydentnych, tier treści High liczony wartościami High
   (`tile_graph.json` dostaje `worldMemoryHighMB`). Najgorsze zestawy z danych (`tile_graph.json` × tabela ADR 0234 §7):
   2 kafle Low 309,9 / High 777,2 MB (Maczka + Kleeberga); 3 kafle Low 434,1 / High 1044,2 MB (C + Maczka + Kleeberga).
   Budżet = najgorsze 3 kafle + przypięty kafel odrodzenia (pkt 8, w najgorszym razie C) + zapas ~10 %, zaokrąglone:

   | platforma / tier | treść | budżet świata (WORKING_VALUE) | wyprowadzenie |
   |---|---|---|---|
   | PC Low (min. 8 GB RAM, 2 GB VRAM) | Low | **640 MB** | 434,1 + 124,2 = 558,3 → +10 % ≈ 615 → 640 |
   | PC Medium | Low | **800 MB** | jak Low + jeden kafel narożny DK65 (≤ 76,1) i zapas |
   | PC High (zal. 12 GB RAM) | High | **1450 MB** | 1044,2 + 267,0 = 1311,2 → +10 % ≈ 1442 → 1450 |
   | PC Ultra | High | **2000 MB** | 4 kafle High w narożniku + przypięty; pod dłuższy look-ahead po pomiarze |
   | A16 Low / Medium / tel. High | Low / Low / High | **200 / 400 / 600 MB** | bez zmian, ADR 0235 §4 |

   Cel procesu na PC (WORKING_VALUE, do pomiaru): working set ≤ **4 GB** przy klasie 8 GB RAM (Low), ≤ **6 GB** przy 12 GB
   (High); baza procesu bez świata NIEZMIERZONA na Windows — pierwszy przejazd `-stream 1` ją poda (log `[STREAM]` + próbki
   pamięci procesu). VRAM 2 GB klasy minimalnej: tekstury świata są częścią `WORLD_MEMORY` — ryzyko do pomiaru na iGPU (D74).
7. **Streaming opt-in** do czasu pomiaru: launch argument `stream=1` (Windows `-stream 1`, Android `adb … -e stream 1`).
   Kryterium włączenia domyślnego na danej platformie/tierze (lider, z logów):
   przejazd korytarza C → Knyszyn autopilotem 90 km/h: **0 resetów safety net**, **0 kafli gotowych za późno**
   (`[STREAM] ready …, vehicle 0 m from the tile` = pojazd już w kaflu), klatki: PC ≤ **12 klatek > 33,3 ms** na przejazd przy celu 60 fps (analogia D69
   dla A16: ≤ 12 klatek > 40 ms) — WORKING_VALUE; pamięć: szczyt working set ≤ cel z pkt 6 (PC), PSS ≤ 1000 MB (A16 Low).
   Obie bramki w `scripts/stream-report.py` wymagają spójnego logu i co najmniej jednego wpisu
   `[STREAM] ready` z `vehicle > 0 m` (B-336). Samo `[STREAM] on` bez `ready` daje kod 1.
   Pełny odbiór Windows (B-452) używa `--full-gate` z `--frames` i `--memory` z tego samego przejazdu oraz
   `--memory-limit-mb` dla badanej klasy PC. Pełna bramka (B-459) odmawia odbioru po odrzuceniu dowolnej próbki
   `frame_ms` lub `working_set_mb`. Raport nadal podaje statystyki poprawnych próbek i liczbę odrzuconych.
   Błąd składni wykryty podczas ścisłego odczytu CSV unieważnia cały ślad (B-496).
   Raport wskazuje plik oraz fizyczną linię, do której dotarł parser.
   Rozbieżność liczby pól rekordu i nagłówka unieważnia cały ślad klatek lub pamięci (B-502).
   Raport podaje plik, fizyczną linię początku rekordu oraz oczekiwaną i odczytaną liczbę pól.
   Pełna bramka wymaga kolumny `frame` z całkowitymi numerami i przyrostem o jeden między kolejnymi rekordami (B-522).
   Pierwszy rekord może mieć dowolny numer całkowity. Raport wskazuje brak dowodu ciągłości lub fizyczną linię
   pierwszego błędu numeracji i zachowuje statystyki poprawnych czasów klatek.
   Opcjonalne `--expect-first-frame N` (B-664) i `--expect-last-frame N` (B-541) w pełnej bramce porównują
   granice ciągłego CSV z niezależnymi metadanymi tego samego przejazdu lub scenariusza kontrolnego.
   Rozbieżność na zadanym brzegu ma stan `MISMATCH` i daje kod 1. Raport tekstowy i pola JSON
   `frame_start` oraz `frame_end` wskazują stan oraz oczekiwany i odczytany numer.
   Bez niezależnej wartości dany brzeg ma stan `UNVERIFIED`, a pozostałe kryteria nadal wyznaczają kod wyjścia.
   Gdy ciągłości śladu nie da się potwierdzić, oba brzegi mają stan `UNVERIFIED`.
   W pełnej bramce `--max-memory-gap-s SECONDS` pozwala zadeklarować maksymalny odstęp według użytego samplera (B-546).
   Wymaga co najmniej dwóch skończonych, nieujemnych, ściśle rosnących wartości `t_s`. Przekroczenie limitu odrzuca odbiór
   i wskazuje oba czasy na krańcach przerwy. W JSON `memory_coverage` oraz w raporcie tekstowym podawany jest maksymalny
   zmierzony odstęp. Szczyt working set pozostaje dostępny do diagnostyki. Bez limitu pokrycie ma stan `UNVERIFIED`.
   B-610 porównuje odstępy na podstawie dziesiętnych zapisów `t_s` i limitu. Odstęp równy limitowi spełnia warunek.
   B-646 dodaje opcjonalne `--expect-memory-start-s` oraz `--expect-memory-end-s`. Każdy czas pochodzi z niezależnych
   metadanych tego samego przejazdu, w zegarze samplera pamięci. Podany brzeg wymaga `--max-memory-gap-s`.
   Pełna bramka stosuje ten sam limit (włącznie) od oczekiwanego początku do pierwszej próbki i od ostatniej próbki do
   oczekiwanego końca. Próbki sięgające poza dany brzeg oznaczają odstęp 0. Podane razem granice muszą wyznaczać rosnące okno.
   Tekst oraz JSON `memory_edges` pokazują status każdego brzegu, oczekiwany czas, odczytany czas i brakujący odstęp.
   Czasy w `memory_edges` są zapisami dziesiętnymi w sekundach, a `memory_coverage` nadal rozlicza odstępy wewnętrzne.
   Przekroczony limit na zadanym brzegu daje kod 1. Brzeg bez niezależnej granicy ma status `UNVERIFIED` i nie zmienia
   wyniku bramki. Dla syntetycznej sondy odbioru B-546 użyto 2 s (`WORKING_VALUE`).
   W pełnej bramce lider może wskazać sceny ładowane na trasie, powtarzając `--expect-ready-scene World_<id>_High_Tile`
   (B-479). Każda wskazana scena wymaga wpisu `[STREAM] ready` z odległością pojazdu większą od 0 m w wybranej sesji.
   Braki są wypisywane z nazwami scen w raporcie tekstowym i tablicy JSON `gate_failures`. Filtr zamknięć szwów i odrzuceń
   `--required-scene` jest odrębnym kryterium.
   Od B-766 każdy zalogowany `[STREAM] load` sceny z `--expect-ready-scene` wymaga własnego wyniku
   przed wyładowaniem, kolejną próbą tej sceny lub końcem wybranej sesji. `ready` i jawne odrzucenie
   zamykają próbę. Odrzucenie podlega dotychczasowemu filtrowi. Brak wyniku daje kod 1 oraz nazwę sceny
   i numer linii `load` w pełnym logu. JSON zawiera również `log.unfinished_loads` z polami `scene` i `line`.
   Log z samymi wpisami `ready` nadal podlega ocenie terminowej gotowości.
   Próbki opcjonalnego `private_mb` służą do diagnostyki. `--gate` ocenia log i dostarczoną telemetrię w trybie częściowym.
   Bez obu przełączników skrypt wypisuje ocenę diagnostyczną i po odczycie wejść kończy kodem 0.
8. **Odrodzenie nigdy nad pustką** (recenzja #114 P1-2) — warunek tylko po stronie streamera, bez zmian spawn/route_start:
   `StreamingPolicy` ma **kafel przypięty**, którego nie wyładowuje ani nie eksmituje (pamięć liczy się do budżetu). Streamer
   przypina kafel, w którym leży punkt, do którego safety net może dziś przywrócić zestaw: najnowsza bezpieczna poza starsza
   niż `safeMinAge` (`WorldSafetyNet.SafePoses`), a gdy takiej nie ma — kafel startowy (scena spawnu). Bezpieczna poza jest
   zapisywana co ~1 s na utwardzonej drodze, więc w normalnej jeździe przypięty jest bieżący lub poprzedni kafel (koszt 0);
   kafel startowy zostaje w pamięci tylko dopóty, dopóki nie ma bezpiecznej pozy.
9. **Czas wczytania** `t_load = 8 s` (A16, UNVERIFIED) zostaje na wszystkich platformach (promień 400 m, zachowawczo);
   po pierwszym pomiarze `[STREAM] ready … load … ms` na PC — osobne ustawienie per platforma (nowy ADR nie jest potrzebny,
   wartość w `StreamingSettings` z komentarzem pomiaru).

## Kolejność scalania
**#112 → #114 (nowy PR / ponowne otwarcie).** #112 nie zmienia gry (serwis nie jest tworzony, menu bez załącznika A) i
wnosi kontrakt `Acquire/Release` + `RegionScenes.TileSceneNameFor` (hunk identyczny z #114 — scalenie bez konfliktu).
Gałąź `streaming-0235` ma scalone `regionpacks-0234` i `origin/main`; po scaleniu #112 jej diff względem main to sam
streaming. Załącznik A ADR 0234 (menu) — po obu, osobnym commitem lidera.

## Konsekwencje
- Jeden model na PC i telefon; telefon różni się tylko budżetem i źródłem treści (paczki zamiast buildu).
- `common` w paczkach dubluje zasoby obecne w buildzie (ciężarówka, PBR) — na PC (gra bazowa w buildzie, paczki tylko jako
  dodatki) to +44–74 MB dysku i pamięci przy pierwszym regionie z paczki (ESTIMATED, ADR 0234 §7); na A16 do pomiaru.
- Kafel przypięty bez bezpiecznej pozy może zatrzymać C w pamięci na A16 Low (124,2 MB z 200) — wtedy polityka wczyta
  jeszcze jeden kafel ponad budżet i zamknie dalsze szwy; ujawni się w logu `[STREAM] pinned … over budget`.
- Wymaga reimportu regionów (sceny `_Tile`, `Apron_*`) przed budową paczek z kaflami; paczka bez sceny kafla działa
  tylko z menu (ostrzeżenie `[PACKS] … no tile scene`).

## Testy
- EditMode `RegionPackTests` (+7: dzierżawy dwóch regionów, ta sama paczka menu + streamer, plan z kaflem w jednym bundlu,
  kopie z `Resources/`, nazwy przez `RegionScenes`, cel Win64/Android) — 50/50 pod .NET 8 z zaślepką `JsonUtility`.
- EditMode `WorldStreamingPolicyTests` (+8: przypięty kafel, budżety PC z danych, pamięć High, korytarz D67 przy 90 km/h dla
  PC Low…Ultra z przypiętym C — 0 decyzji ponad budżet, maks. 434,1 MB Low / 1044,2 MB High; źródło build/paczka) —
  24/25 pod .NET 8 (`Decide_AllocatesNothing`: 24 B jednorazowo w runtime .NET także na kodzie sprzed FIX, 0 B na wywołanie).
- Python `tests/gis/test_tile_graph_0235.py` (świeżość + `worldMemoryHighMB`), `tests/gis/test_stream_report_0273.py`.

## Komendy dla lidera (Windows = główny pomiar, A16 Low = drugi)
```powershell
pwsh scripts/test.ps1 -Platform EditMode
uv run --project tools/worldgen python tools/worldgen/streaming/tile_graph.py --check
# import korytarza (sceny _Tile) — dla każdego regionu D67:
pwsh scripts/import-region.ps1 -Region bialystok-maczka   # ... kleeberga, knyszynska, dk65-01..11, knyszyn-s, knyszyn (Tiers Low,High)
pwsh scripts/build-windows.ps1 -Regions 'd67' -Slot
pwsh scripts/build-windows.ps1 -SkipBuild -Run -Tier High -Scene bialystok-industrial-c -Autopilot route -Speed 90 -Fps 60 -RunSeconds 1500 -ShotSeconds 60 -ExtraPlayerArgs '-stream','1'
# w drugim oknie pwsh, w trakcie przejazdu (próbki pamięci procesu co 1 s):
$o='artifacts/win/mem.csv'; 't_s,working_set_mb,private_mb' | Set-Content $o; $t0=Get-Date; while ($p = Get-Process Kamion -ErrorAction SilentlyContinue) { '{0:F0},{1:F1},{2:F1}' -f ((Get-Date)-$t0).TotalSeconds,($p.WorkingSet64/1MB),($p.PrivateMemorySize64/1MB) | Add-Content $o; Start-Sleep 1 }
uv run python scripts/stream-report.py --log artifacts/logs/win-run-<ts>.log --frames "$env:USERPROFILE/AppData/LocalLow/woogitsugames/Kamion/diag/frametimes.csv" --memory artifacts/win/mem.csv --threshold-ms 33.3 --memory-limit-mb 6144 --full-gate
# paczki PC (dodatek): pwsh scripts/build-region-packs.ps1 -Target Win64 -Regions dk65-06,dk65-07 -Tiers Both -InstallLocal
# A16 Low:
pwsh scripts/build-android.ps1 -Regions 'bialystok-industrial-c,bialystok-maczka,bialystok-kleeberga' -Install -Serial RFGL34SJYDZ
pwsh scripts/device-metrics.ps1 -Serial RFGL34SJYDZ -Launch -DurationSeconds 180 -Tier Low -Scene WorldC -Autopilot route -Speed 50 -Extra 'stream=1'
```

## §10 Uzupełnienie s23 (D30, chmura D r8): wdrożenie na PC — streaming opt-in, kontrakt paczek tylko w teście, jeden hak
Podstawa: `docs/reports/ANALYSIS-2026-11-16-regionpacks-pc.md` §5 (sesja P): na PC paczki nie są potrzebne do dystrybucji
(build d67 + 4 = 4 923 MB, ADR 0261, przy celu ≤ 25 GB z D74), streaming jest. Gałąź `streaming-pc-s23` = `streaming-0235`
+ merge `origin/main` (16.11). Zastępuje zamknięty #114; wchłania z #112 tylko kontrakt. Kod **nieskompilowany w Unity**.

1. **Pkt 5 (PC) zmieniony:** paczki na PC **odroczone do decyzji właściciela z `docs/10` §3a** (model DLC, kanał).
   `build-region-packs.ps1` nie wchodzi do procesu wydania PC; `package-windows.py` (ADR 0271) pakuje sam build.
   Pkt 3 i 4 obowiązują jako **kontrakt** przyszłego źródła paczek, nie jako kod w grze.
2. **Kontrakt paczek tylko w teście.** W grze zostaje interfejs `ITileSceneSource` (`IsAvailable`, `Acquire` z jednym
   wywołaniem `done`, `Release`, `FromPack`) i jedyna implementacja `BuildTileSource` (sceny `_Tile` z buildu, `-Regions`).
   Obsługa dzierżaw w `WorldStreamer` (korutyna `Acquire` → `LoadSceneAsync`, `Release` po `UnloadSceneAsync`/`OnDestroy`)
   zostaje — to punkt podpięcia przyszłej paczki. `TileSceneSourceContractTests` (EditMode) sprawdza kontrakt na
   `BuildTileSource` i na dublerze paczki (`PackDouble`: licznik dzierżaw jak `RegionPackLeases` z #112): nazwy
   `World_<id>[_High]_Tile`, niedostępny kafel = `done(false)` bez dzierżawy, dokładnie jedno `done`, liczenie referencji
   (menu + streamer), odmowa paczki bez sceny kafla i nieudanego wczytania bez dzierżawy, scena z buildu nigdy z paczki.
   **Poza grą** (zostaje na gałęzi `regionpacks-0234`, PR #112 do zamknięcia jako wchłonięty): `Game.World.Packs`
   (manifest `regionpacks.json`, SHA-256, instalacja z `incoming/`, ścieżki, serwis, resolver, etykiety, `RegionPackLeases`),
   `RegionPackCommands`/`RegionPackPlanner` (build AssetBundles Win64/Android), `build-region-packs.ps1`,
   `estimate-region-packs.py`, `RegionPackTests`, załącznik A ADR 0234 (menu). Przywrócenie = cherry-pick z tej gałęzi +
   implementacja `ITileSceneSource` przechodząca `TileSceneSourceContractTests`.
3. **Jeden hak w `DrivingLabBootstrap.cs`** (plik w lokalnej integracji lidera int-h3 / PR chmury H; +2 linie, jedna
   instrukcja, w bloku tworzenia `WorldSafetyNet`):
   ```csharp
   Game.World.Streaming.WorldStreamer.TryInstallFromLaunch(gameObject, regionRoot, vehicle.transform, vehicle.Body,
       platform.GetLaunchArgument("stream"), SafetyNet.SafePoses, SafetyNet.safeMinAge, RouteDriver.Offset);
   ```
   Bez `stream=1` (lub `WorldStreamer.EnabledOverride`) zwraca null i niczego nie dodaje — scena jak dziś. Wszystko, co
   wcześniejsza wersja gałęzi dopisywała w bootstrapie i w `WorldSafetyNet.cs`, robi teraz streamer (`Game.World`):
   tier treści z nazwy sceny, budżet z `QualityTiers`, przypięty kafel z `SafePoseBuffer` (pkt 8), przesunięcie bufora póz
   i ścieżki autopilota przy rebase (subskrypcja na czas życia streamera). `WorldSafetyNet.cs` = **main bez zmian**;
   poza hakiem nie ma zmian w `game/Assets/_Project/{UI,Gameplay}/**`. Właściwość `DrivingLabBootstrap.Streamer` usunięta —
   test PlayMode bierze `WorldStreamer.Active`.
4. **Sieć bezpieczeństwa bez zmiany `WorldSafetyNet`.** `WorldSafetyNet` (main) czyta prostokąt `WorldBoundary` regionu
   startowego raz, w `Start`, który wykona się po haku. Hak poszerza ten prostokąt (`WorldStreamer.WidenStartBoundary`,
   `TileGraph.LocalUnionBounds`) do sumy kafli **dostępnych i połączonych** z kaflem startowym, każdy pomniejszony o wcięcie
   kafla startowego (prostokąt kafla → prostokąt jezdny). Skutki do czasu poprawki z pkt 5:
   - otwarty szew nie jest „poza mapą” (0 resetów `OutOfBounds` na szwie — kryterium pkt 7 bez zmian);
   - na zewnętrznych krawędziach korytarza wewnątrz prostokąta nie ma ostrzeżenia „Koniec mapy za ok. 250 m”; zamknięcia
     (bariery + kolider, ADR 0169) stoją; wyjazd w pustkę łapie detekcja spadku / braku podłoża (`WorldExitMonitor`) i reset
     na przypiętą bezpieczną pozę;
   - po wyładowaniu regionu startowego (`region == null`) sieć działa jak dziś bez granic (tylko spadek / brak podłoża).
5. **WDROŻONE w s23 (D36, PR stacked na #157 — patrz §11).** Pierwotny opis: dokładna krawędź sumy gotowych kafli w `WorldSafetyNet.Check`:
   ```csharp
   var streamer = Game.World.Streaming.WorldStreamer.Active;
   if (streamer != null && streamer.TryInsideDistance(p, out float streamed)) inside = streamed;
   else if (m_HasBounds && region != null) { /* jak dziś */ }
   ```
   **Bez** subskrypcji `SafePoses.Offset` do `FloatingOrigin.Moved` w `WorldSafetyNet` — bufor przesuwa streamer
   (podwójne przesunięcie = reset w złe miejsce).
6. **Zero GC w pętli jazdy** (CLAUDE.md; wzór ADR 0244 / PR #118 — `GcAllocCounter`, Recorder „GC.Alloc”, bo
   `GC.GetAllocatedBytesForCurrentThread` pod Mono w edytorze zwraca 0): `Decide_AllocatesNothing` przepisany na
   `GcAllocCounter.AssertZero`; nowy `WorldStreamerHook0273Tests.SteadyFrameLoop_UpdateAndSafetyQueries_AllocateNothing`
   (600 klatek `WorldStreamer.Update` z decyzją w każdej klatce + `TryInsideDistance` + punkt odrodzenia, po rozgrzewce).
   Zdarzenia kafla (wczytanie, aktywacja, rebase, log) alokują raz z założenia (ADR 0235). Test PlayMode dk65-03→04 mierzy
   „GC Allocated In Frame” w przejeździe.
7. **Budżet:** streaming domyślnie wyłączony, brak zmian w `generated/*`, scenach i danych regionów → kamery regionu C bez
   zmian (0 tris). Przy `-stream 1` na szwie widać dwa kafle (recenzja #114 P1-1) — pomiar lidera (pkt 7), nie szacunek.

### Testy (s23, chmura)
- .NET 8 + NUnit (harness bez Unity, zaślepki `JsonUtility`/`SceneUtility`, `GcAllocCounter` na
  `GC.GetAllocatedBytesForCurrentThread`): `WorldStreamingPolicyTests` 23 (bez 2 testów z `GameObject`/`RegionBuildList`),
  `TileSceneSourceContractTests` 8, `LocalUnionBounds` 1 — **32/32**, w tym `Decide_AllocatesNothing` = 0 B.
- pytest `tests/gis -k "tile_graph or stream or 0235 or 0273"` — **11 passed**.
- NIEuruchomione (lider): EditMode (`WorldStreamerHook0273Tests` 5 testów z `GameObject`, kontrakt i polityka w Unity),
  PlayMode `WorldStreamingPlayModeTests`, build Windows `-stream 1`, A16.

### Komendy dla lidera (s23; zastępują linię „paczki PC (dodatek)” powyżej)
```powershell
pwsh scripts/test.ps1 -Platform EditMode -Filter 'Game.Tests.WorldStreamingPolicyTests;Game.Tests.TileSceneSourceContractTests;Game.Tests.WorldStreamerHook0273Tests'
pwsh scripts/test.ps1 -Platform EditMode
pwsh scripts/import-region.ps1 -Region dk65-03 ; pwsh scripts/import-region.ps1 -Region dk65-04   # sceny _Tile
pwsh scripts/test.ps1 -Platform PlayMode -Filter 'Game.Tests.WorldStreamingPlayModeTests'                      # scenariusz dk65-03 → 04
pwsh scripts/build-windows.ps1 -Regions 'd67' -Slot
pwsh scripts/build-windows.ps1 -SkipBuild -Run -Tier High -Scene bialystok-industrial-c -Autopilot route -Speed 90 -Fps 60 -RunSeconds 1500 -ShotSeconds 60 -ExtraPlayerArgs '-stream','1'
uv run python scripts/stream-report.py --log artifacts/logs/win-run-<ts>.log --frames "$env:USERPROFILE/AppData/LocalLow/woogitsugames/Kamion/diag/frametimes.csv" --memory artifacts/win/mem.csv --threshold-ms 33.3 --memory-limit-mb 6144 --full-gate
# A16 (opcjonalnie, drugi pomiar):
pwsh scripts/build-android.ps1 -Regions 'bialystok-industrial-c,bialystok-maczka,bialystok-kleeberga' -Install -Serial RFGL34SJYDZ
pwsh scripts/device-metrics.ps1 -Serial RFGL34SJYDZ -Launch -DurationSeconds 180 -Tier Low -Scene WorldC -Autopilot route -Speed 50 -Extra 'stream=1'
```
W logu przy `-stream 1`: `[STREAM] on: …`, `[STREAM] safety-net rectangle of … widened …`, `[STREAM] pinned …`.

## §11 Uzupełnienie s23 (D36, chmura D r9): §10 pkt 5 wdrożone — „Koniec mapy” na zewnętrznej krawędzi korytarza
Gałąź `safetynet-corridor-s23` = `streaming-pc-s23` (#157) + merge `origin/main` (16.11); PR stacked na #157. Kod
**nieskompilowany w Unity**.

1. **Problem (§10 pkt 4):** prostokąt `WorldBoundary` regionu startowego poszerzony do obwiedni kafli dostępnych
   (`LocalUnionBounds`) obejmuje zewnętrzne krawędzie korytarza leżące wewnątrz obwiedni (np. krawędź S `dk65-03`:
   `dk65-01` sięga dalej na S) — tam nie było ostrzeżenia ani zatrzymania `OutOfBounds`.
2. **Reguła krawędzi** (`Game.World.Streaming.CorridorEdge`, czysta logika, zero alokacji): świat jezdny = suma
   prostokątów jezdnych kafli **Ready**. Bok kafla jest krawędzią zewnętrzną („Koniec mapy” + stop przy 3 m), chyba że
   jest szwem z sąsiadem kardynalnym z `tile_graph.json` w stanie **Ready, Loading albo Activating**. Sąsiad w drodze
   (streamer go wczytuje, zamknięcia wciąż stoją) to zator wczytywania, nie koniec mapy — bez ostrzeżenia; jego obszar
   nie należy jednak do świata, póki nie jest Ready. Sąsiad **Unloaded / Unloading** (zostawiony za plecami, spoza
   buildu, ponad budżet) przywraca krawędź. Narożnik z dwoma otwartymi bokami i brakującym/nieotwartym kaflem po
   przekątnej (wewnętrzny narożnik litery L) liczy się jako punkt (narożnik prostokąta kafla). Otwarty bok sięga do
   krawędzi prostokąta kafla + 0,5 m (`SeamToleranceM`, WORKING_VALUE), więc szczelina między prostokątami jezdnymi
   wciętymi względem kafli nie jest „poza mapą”. Szwy cząstkowe (kafle różnej wielkości) nie występują w grafie
   (wszystkie kafle 2048 m w siatce) — reguła ich nie obsługuje.
3. **Start sceny:** przed pierwszą decyzją streamera dostępny kafel Unloaded liczy się jak Loading (spawn trasy
   `dk65-03` stoi ~1 m od szwu z `dk65-02`; pierwsza decyzja i tak go wczyta). Bez tego pierwszy `Check` mógłby dać
   `OutOfBounds` na spawnie.
4. **Kod:** `WorldStreamer.TryInsideDistance` deleguje do `CorridorEdge` (bufory stanów i prostokątów alokowane raz
   w `Init`, flaga `m_Decided`); `WorldSafetyNet.Check` (jedyny plik Gameplay, +3 linie) bierze odległość ze
   `WorldStreamer.Active.TryInsideDistance`, a prostokąt `WorldBoundary` zostaje rezerwą (brak streamera / brak kafla
   Ready). `WidenStartBoundary` zostaje bez zmian (rezerwa). Bez subskrypcji `SafePoses.Offset` w `WorldSafetyNet`
   (bufor przesuwa streamer, §10 pkt 5). `DrivingLabBootstrap.cs` bez zmian.
5. **Budżet:** brak zmian w `generated/*`, scenach i danych → 0 tris. Koszt zapytania: pętla po kaflach grafu (21)
   co 0,1 s czasu fizyki, bez alokacji.

### Testy (D36, chmura)
- .NET 8 + NUnit (harness z §10 + `CorridorEdge.cs`): `CorridorEdgeTests` 8 (szew vs krawędź, L z narożnikiem
  wewnętrznym, kafel wyładowany → krawędź, sąsiad Loading/Activating → szew otwarty, wcięcie prostokątów jezdnych,
  `InsideDistance_AllocatesNothing` = 0 B) + testy z §10 (polityka, kontrakt, `LocalUnionBounds`) — **40/40**.
- NIEuruchomione (lider): EditMode w Unity (`CorridorEdgeTests`, zmieniona asercja w
  `WorldStreamerHook0273Tests.WidenStartBoundary_CoversTheConnectedAvailableTiles_Only`: przed pierwszą decyzją 924 m,
  po `Unloading` 100 m; `SteadyFrameLoop_UpdateAndSafetyQueries_AllocateNothing` pokrywa nowe `TryInsideDistance`),
  PlayMode `WorldSafetyNetCorridorPlayModeTests` (krawędź S `dk65-03` → ostrzeżenie + reset `OutOfBounds`; szew
  `dk65-03`→`dk65-04` → brak ostrzeżenia i resetu) i `WorldStreamingPlayModeTests`.

```powershell
pwsh scripts/test.ps1 -Platform EditMode -Filter 'Game.Tests.CorridorEdgeTests;Game.Tests.WorldStreamerHook0273Tests;Game.Tests.WorldStreamingPolicyTests'
pwsh scripts/test.ps1 -Platform PlayMode -Filter 'Game.Tests.WorldSafetyNetCorridorPlayModeTests;Game.Tests.WorldStreamingPlayModeTests;Game.Tests.WorldEdgeRecoveryTests'
```

## §12 Dopisek D44 (2026-11-16, chmura D r10): treść i budżet streamingu z tieru PC na desktopie

**Objaw.** Start `Kamion-korytarz.cmd` (`-scene knyszyn -stream 1`, bez `-tier`) na maszynie dev (RTX 5070, ADR 0261) dał
`[STREAM] on: … budget 800 MB (Low content, desktop)`, a przejazd z `-Tier High` (raport int-stream-s23) — High/1450 MB.

**Przyczyna (z kodu main po #157).** Kolejność inicjalizacji jest poprawna: `GameBootstrap.Awake` stosuje tier (`-tier` →
zapisany wybór `diag.qualityTier` → plik ustawień PC → domyślny sprzętowy D74) **przed** `LaunchSceneFor`, a hak streamingu
czyta `QualityTiers.Current` dopiero w `DrivingLabBootstrap.Start` sceny świata. Budżet 800 MB w tabeli §6 ma wyłącznie
**PC Medium**, więc w tym uruchomieniu bieżący poziom jakości był **Medium**; scena startowa `World_knyszyn` (bez `_High`)
wynika z tego samego (`RegionSceneForTier` daje `_High` tylko dla High/Ultra). Źródło Medium nie było logowane w linii
streamingu; możliwe (do potwierdzenia w `Player.log` właściciela): zapisany wybór Medium (menu / „Zastosuj” w ustawieniach PC —
zapis w PlayerPrefs jest wspólny dla wszystkich buildów Windows), albo `VRAM unknown` → `PcTierTable.UnknownVramTier = Medium`
przy `-force-d3d11` (UNVERIFIED). Drugi, niezależny błąd projektu: tier treści kafli brano **wyłącznie z nazwy sceny
startowej**, więc na desktopie High/Ultra bez sceny `_High` regionu startowego (import `-Tiers Low`, build `-WorldLow`) całe
streamowanie szło w Low mimo dostępnych `_High_Tile` sąsiadów, bez śladu w logu.

**Decyzja.** Nowa czysta klasa `StreamingContentChoice` (`World/Runtime/Streaming/StreamingContentChoice.cs`), wołana przez
`WorldStreamer.TryInstallFromLaunch`:

| platforma | tier jakości | treść kafli | budżet |
|---|---|---|---|
| desktop | Low / Medium | Low (High tylko gdy scena startowa już jest `_High`) | 640 / 800 MB |
| desktop | High / Ultra | **High**, gdy co najmniej jeden sąsiad ma `World_<id>_High_Tile` w buildzie; inaczej **jawny fallback Low** (`LogWarning … FALLBACK Low`) | 1450 / 2000 MB (tieru, także przy fallbacku) |
| telefon | dowolny | jak dotąd: z nazwy sceny startowej | 200 / 400 / 600 MB |

Przy scenie startowej Low i treści High kafel startowy liczy się wartością High (zachowawczo). Nowa linia logu przed
`[STREAM] on:`: `[STREAM] content <tier>, budget <MB> MB: <powód>; quality tier <T> from <saved choice X | no saved choice
(launch -tier or PC hardware default) | launch -tier (saved choice X)>, start scene <nazwa>` — rozstrzyga źródło tieru.
Bez zmian: `BudgetForTier`, `GameBootstrap`, `DrivingLabBootstrap`, UI, tabela §6, autodetekcja ADR 0269.

**Kolejność scalania z #163.** Hunki tej zmiany w `WorldStreamer.cs`: komentarz `<item>` haka (l. ~192), dwie linie tier/budżet
w `TryInstallFromLaunch` (l. ~208) i nowa metoda `ChooseContentForLaunch` za nim. #163 zmienia bufory `CorridorEdge`,
`TryInsideDistance` i (na swojej starej bazie) linie `routePath`; `git merge-tree` main+D44+#163: `WorldStreamer.cs` scala się
automatycznie (konflikt tylko `STATUS.md`). Kolejność dowolna; zalecane D44 po #163.

**Testy.** EditMode `StreamingContentChoiceTests` (23: desktop Low…Ultra × scena startowa Low/High, fallback High/Ultra bez
`_High_Tile`, telefon bez zmian, tier nieznany, `IsHighScene`, dostępność sąsiadów z atrapą `ITileSceneSource`) — 23/23 pod
.NET 8 + NUnit z zaślepkami Unity (chmura). `WorldStreamer.cs` nieskompilowany w chmurze.

**Komendy dla lidera.**
```powershell
pwsh scripts/test.ps1 -Platform EditMode -Filter 'Game.Tests.StreamingContentChoiceTests;Game.Tests.WorldStreamingPolicyTests;Game.Tests.WorldStreamerHook0273Tests'
pwsh scripts/test.ps1 -Platform EditMode
pwsh scripts/build-windows.ps1 -Slot -Regions '<19 regionów korytarza jak w INTEGRATION-2026-11-16-int-stream-s23>'
pwsh scripts/build-windows.ps1 -SkipBuild -Run -Tier High -Scene knyszyn -RunSeconds 60 -ExtraPlayerArgs '-stream','1'
# oczekiwane: "[STREAM] content High, budget 1450 MB: desktop tier High" i "[STREAM] on: … budget 1450 MB (High content, desktop)"
# bez -Tier (jak Kamion-korytarz.cmd) — linia "[STREAM] content" podaje źródło tieru; dodatkowo w Player.log właściciela:
Select-String -Path "$env:USERPROFILE\AppData\LocalLow\woogitsugames\Kamion\Player.log" -Pattern '\[BOOT\] desktop default tier|\[SETTINGS\] pc (load|apply)|\[BOOT\] Kamion|\[STREAM\] (content|on)'
```
Jeśli źródłem jest zapisany wybór Medium — to zgodne z ADR 0269/0270 (jawny wybór gracza wygrywa); „auto” w ustawieniach PC
przywraca autodetekcję. Jeśli `VRAM unknown` przy D3D11 — osobna poprawka detekcji (ADR 0269, właściciel kodu Rendering).

## Dopisek 18.11 (decyzja właściciela po pomiarze GTX 1070; dk19-tiles-s24, ADR 0290) — budżety PC Low 850, High 2000 MB
Kafle DK19 (D81: bialystok-wygoda / -bojary / -mickiewicza) zmieniły najgorszy zestaw 3 sąsiadów korytarza z tabeli §6:
zmierzone WORLD_MEMORY (import Win64 s24) bojary 251,6 + mickiewicza 232,1 + wygoda 188,3 + przypięty C 124,2 =
**796,2 MB Low** (> 640) i 620,7 + 557,6 + 489,9 + 267,0 = **1935,2 MB High** (> 1450);
`WorldStreamingPolicyTests.Budgets_DesktopTiers_…` był czerwony. Właściciel (klik, 18.11) wybrał podniesienie budżetów
zamiast LOD gęstych kafli: **PC Low 640 → 850 MB, PC High 1450 → 2000 MB** (WORKING_VALUE; Medium 800 i Ultra 2000 bez zmian,
telefon bez zmian). Uzasadnienie — pomiar na GTX 1070 8 GB (i5-10400F, klasa „zalecany”, maszyna dewelopera, nie
referencja): High korytarz VRAM dedykowany 1,07–1,87 GB z 8 GB, pamięć prywatna 2,1–3,3 GB; Low VRAM 0,45 GB
(`artifacts/pc/DOM/20261118-*`: Low VRAM 448–510 MB / prywatna szczyt 1360–1397 MB, High VRAM 1004–1068 MB / prywatna
szczyt 1964–2074 MB; górne wartości z `artifacts/d3d-ab`). Zapas: Low 850 − 796,2 = 53,8 MB, High 2000 − 1935,2 = 64,8 MB
(bez +10 % z §6 — margines świadomie mniejszy). Kod: `StreamingSettings.BudgetForTier` (`StreamingPolicy.cs`), testy
`StreamingContentChoiceTests`, `WorldStreamingPolicyTests`. Uwaga: Medium (800) jest teraz niższe od Low (850) — do decyzji.

## Odbiór zamknięć szwów w logu playera (B-341)

`scripts/stream-report.py` podaje nazwę sceny i przyczynę dla komunikatów `pack not usable` oraz `not in the build`.
JSON zachowuje licznik `log.closed_seams` i dodaje `log.closed_seam_details` z polami `scene`, `kind` i `reason`.
Przy `--gate` domyślnie blokuje zaobserwowaną awarię pakietu. Brak sceny w buildzie na granicy zakresu jest dopuszczalny.
Powtarzalne `--required-scene World_<id>_High_Tile` ogranicza ocenę zamknięć do wskazanych scen trasy.
Zamknięcie wymaganej sceny blokuje odbiór w obu przypadkach. Gotowość oceniają osobne wpisy `[STREAM] ready`.

## Odbiór odrzuconych scen w logu playera (B-562)

Wpis `[STREAM] <scena> has no WorldRegionRoot: unloading` w wybranej sesji trafia do raportu tekstowego
i tablicy JSON `log.rejected_scenes` z polami `scene`, `reason` i `line` (numer w pełnym logu, od 1).
W obu bramkach takie odrzucenie blokuje odbiór również po wcześniejszym `ready` tej sceny.
Powtarzalne `--required-scene` ogranicza blokujące odrzucenia do wskazanych scen, a raport nadal pokazuje wszystkie
odrzucenia wybranej sesji. Bez filtra każde odrzucenie blokuje odbiór.

## Spójność czasu klatek w pełnej bramce (B-825, B-888)

Opcjonalne `--max-frame-clock-diff-ms MS` w `--full-gate` porównuje przyrost `t_s` z `frame_ms` bieżącego
rekordu. Różnica bezwzględna większa od jawnego limitu blokuje odbiór. Przy zerowym przyroście pomija
parę, jeśli `frame_ms` mieści się w granicy 0,1005 ms dla zaokrąglenia F4/F3. Powyżej tej granicy
różnicą dla zerowego przyrostu jest całe `frame_ms`.
Raport tekstowy i JSON (`frame_clock.worst_pair`) wskazują największą różnicę wraz z plikiem, fizyczną linią bieżącego
rekordu, obiema klatkami, odstępem i czasem klatki. JSON przechowuje wartości w milisekundach jako napisy dziesiętne.
Przy pojedynczym rekordzie lub gdy wszystkie pary spełniają warunek pominięcia, kontrola ma stan `UNVERIFIED`.
Cofnięcie czasu blokuje odbiór według dotychczasowej walidacji. Pauza widoczna w obu odczytach
wchodzi do dotychczasowego limitu długich klatek.

Zaokrąglenie dwóch znaczników F4 i jednego pomiaru F3 wnosi do porównania do 0,1005 ms (0,05 + 0,05 + 0,0005 ms).
Zegary samplera są osobnymi pomiarami (`Time.realtimeSinceStartup` w `Update` i `Time.unscaledDeltaTime`).
Archiwalny ślad Windows #10 na High ze streamingiem (`full-build-10-s24/evidence/run-stream-on/frametimes.csv`)
miał 14 038 porównań, p99 0,868 ms i maksimum 42,344 ms przy starcie (klatki 2 → 3).
Do przejazdu próbnego #12 użyć 50 ms jako `WORKING_VALUE`. Zmierzyć rozkład na pełnym śladzie C → Knyszyn,
włącznie ze startem sesji, i porównać go z kopią, w której od jednej klatki zwiększono `t_s` o 2,5000 s.
