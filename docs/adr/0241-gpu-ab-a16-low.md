# ADR 0241: A/B GPU na A16 Low — przełączniki uruchomieniowe, katalog wariantów i skrypt sesji pomiarowej

Status: przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, chmura D runda 2 / F8, gałąź `gpu-ab-0241` z main `25924f60b`), 2026-11-15.
**Kod C# nieskompilowany i skrypt PowerShell nieuruchomiony w chmurze** (brak Unity, pwsh i telefonu) — weryfikuje lider.
Powiązane: B-113 (`docs/owner/BACKLOG-S21.md`), ADR 0106 (rozkład GPU A16, `rq_ab`), 0113, 0136, 0013, 0046 (adaptacyjna skala),
R8 `research/cloud2/mobile-gpu-a16/` (+ errata `docs/reports/REVIEW-2026-11-14-s20-cloud2-r8.md`), F6 = ADR 0239 (płoty Low),
F7 = ADR 0240 (cienie Low), D50 (bez skali < 0,75 na Low).

## Kontekst
Bramka 3 na A16 (Mali-G57 MC2), Low, limit 30 FPS, APK `77cfd94bf8`: GPU p50 32,1 ms (G3-A) / 31,3 (G3-B), GPU p95 34,3–34,5 ms
przy budżecie 33,3 ms (HANDOVER s20, 14.11 07:4x–08:0x; `REVIEW-2026-11-14-s20-gate3-phone.md`). Każda nowa treść dokłada ms, a
rozkład z ADR 0106 pochodzi z treści sprzed s11 i z pomiaru bez limitu klatek; R8 pokazał, że taka różnica przy limicie 30 FPS może
prawie zniknąć (ADR 0136 r2c: 1,29 → 0,17 ms). Brakowało jednego, powtarzalnego sposobu: ten sam APK, lista wariantów, powtórzenia,
kontrola temperatury i blokady telefonu, jedna tabela.

Stan zastany (sprawdzony w kodzie): większość przełączników już jest — `RenderOverrides` czyta argumenty uruchomienia
(Android: intent extras `am start -e klucz wartość`, `AndroidPlatformServices.GetLaunchArgument` → `getStringExtra`; tak samo
`build-android.ps1 -Tier/-Fps` przekazują `tier`/`fps`, a `device-metrics.ps1 -Extra k=v,…` dowolne klucze). Istnieją: `rq_scale`,
`rq_msaa`, `rq_post`, `rq_shadow` (0 = cienie wyłączone), `rq_lod`, `rq_far`, `rq_thin`, `rq_cull`, `rq_card`, `rq_hlod`,
`rq_trees`, `rq_mirror_off`, `rq_glassfast` oraz przeplatane okna `rq_ab` (ADR 0106). Brakowało: kopii głębi / koloru (URP depth /
opaque texture) i wyłączenia impostorów oraz części HLOD lasu **na cały przebieg** (były tylko jako klucze `rq_ab`).

## Decyzja
1. **Nowe przełączniki** w osobnym pliku `Game.Rendering.GpuAbOverrides` (`game/Assets/_Project/Rendering/Runtime/GpuAbOverrides.cs`):
   `rq_depthtex 0|1`, `rq_opaquetex 0|1` (zapis do aktywnego assetu URP tylko w pamięci, jak dotychczasowe `rq_msaa`),
   `rq_impostors 0`, `rq_hlodpart 1|2` (te same haki `WorldInstances`, których używa `rq_ab`: `AbImpostorOff`, `AbHlodPart`),
   `rq_abtag <id>` (etykieta wariantu; tylko log `[GPUAB] … abtag=<id>`, nie włącza ścieżki override). Haki w istniejącym kodzie:
   trzy jednowierszowe (`RenderOverrides.Any`, `RenderOverrides.Parse`, `QualityProfileApplier.ApplyPipelineOverrides`).
2. **Żadne ustawienie domyślne się nie zmienia.** Nie dotknięto `QualityProfile.cs`, `QualityProfile.asset`, `ProjectSetup.cs`,
   assetów URP ani `ProjectSettings/`. Bez argumentu każdy przełącznik jest `null`, współdzielone flagi A/B nie są zapisywane,
   `RenderOverrides.ApplyTo` zwraca tier bez zmian — pilnują tego testy EditMode `GpuAbOverridesTests` (m.in.
   `NoArguments_EveryDefaultTierIsUnchanged`, `NoArguments_PipelineAssetIsNotWritten`, `TagAlone_IsLoggedButChangesNothing`).
3. **Katalog wariantów jako dane**: `tools/perf/gpu-ab-variants.json` — 26 wariantów (9 domyślnych), każdy = zestaw `rq_*`,
   rola (`lever` kandydat, `ceiling` pułap przez wyłączenie, `control` zmiana o znanym kierunku, `diagnostic` poza D50) i szacunek
   zmiany GPU p50 ze statusem i źródłem. Test pytest sprawdza, że każdy klucz katalogu jest czytany przez źródła gry.
4. **Skrypt sesji** `scripts/gpu-ab-a16.ps1` (domyślnie `-Serial RFGL34SJYDZ -Tier Low -Fps 30`): jedna instalacja APK, potem dla
   każdego powtórzenia (≥ 3) i miejsca bloki „baza + do 4 wariantów” (`-BaselineEvery`), kolejność wariantów odwracana w parzystych
   powtórzeniach. Każdy przebieg = `device-metrics.ps1 -Launch …` z tymi samymi argumentami co `gate3-run.ps1` (tryb `Drive`:
   odcinki G3-A/G3-B, autopilot 30 km/h, 40 t, rozgrzewka 25 s; tryb `Camera`: stała kamera bramki, 60 s, rozgrzewka 20 s).
   Przed przebiegiem: bateria < 36 °C (inaczej `am force-stop` i czekanie, po 20 min koniec sesji), poziom ≥ 20 %, brak keyguarda,
   ekran `Awake`. Po przebiegu: keyguard, status termiczny < 2, log startu autopilota/kamery, linia `[GPUAB] … abtag=<wariant>`
   (dowód, że APK zna przełączniki i argumenty doszły). Przebieg odrzucony zapisuje się z `valid=false` i nie wchodzi do tabeli.
   Blokada `PHONE_RUN` jak w `gate12-phone.ps1`; dzieci `pwsh` przez `Start-Process` bez potoku (zawieszenie z s20).
5. **Parser i tabela**: `tools/perf/src/perfgate/gpuab.py` (`python -m perfgate.gpuab report <sesja>`) → `results.csv` (przebieg),
   `summary.csv` i `REPORT.md` (wariant × miejsce: mediany klatki p50/p95/p99, GPU p50/p95, CPU, PSS, temperatura przed/po, termika,
   liczba klatek > 40 ms). Różnica = wariant − baza **z tego samego bloku**; „istotne” tylko gdy wszystkie pary mają ten sam znak,
   par ≥ 3 i |mediana| > rozrzut bazy. Percentyle jak w `device-metrics.ps1` (nearest-rank po rozgrzewce). Gdy przebieg ma okna
   `rq_ab`, raport podaje też B − A z kolumny `ab` (bez klatek 0,75 s po przełączeniu). Raport ostrzega o zmianie skali renderu
   w trakcie przebiegu (adaptacyjna skala, ADR 0046) i o braku próbek GPU.

## Oczekiwany zysk per wariant (ŻADNA liczba nie jest pomiarem tej rundy)
Δ GPU p50 w ms, ujemna = zysk. „0106” = `docs/adr/0106-perf-low-a16-r1.md`, tabela „Rozkład GPU klatki”: A16 Low, G3-B, **bez limitu
FPS**, okna `rq_ab`, treść sprzed s11 — przy limicie 30 FPS i dzisiejszej treści wartości mogą być wyraźnie mniejsze (R8 REVIEW P1-1).

| wariant (domyślny ✓) | argumenty | rola | szacunek Δ GPU p50 | status | źródło |
|---|---|---|---|---|---|
| `scale-070` ✓ | `rq_scale 0.7` | lever (D50!) | −2,0 | ESTIMATED | 0106: 0,75 → 0,70 |
| `scale-065` / `scale-080` | `rq_scale 0.65` / `0.8` | diagnostic / control | −3,3 / +1,8 | ESTIMATED | 0106; +1,8 = 13 ms × (0,8²/0,75² − 1), 13 ms „zależne od pikseli” z 0106 |
| `msaa-1` ✓ | `rq_msaa 1` | lever | 0 | ESTIMATED | 0106, 0013; sprzeczność z datasheetem Arm (R8 §2) do rozstrzygnięcia z RenderDoc |
| `msaa-4` | `rq_msaa 4` | control | brak liczby | UNVERIFIED | 0013: +10,9 ms w lesie DK8 na Medium, dla Low G3 brak |
| `depthtex-on` ✓ | `rq_depthtex 1` | control | ≥ +0,36 | UNVERIFIED | R8 §1: pełnoekranowa warstwa 1,42 Mpx ≈ 0,36 ms przy założonym 1 GHz (zegar GPU UNVERIFIED); górna granica nieznana (MSAA) |
| `opaquetex-on` ✓ | `rq_opaquetex 1` | control | ≥ +0,36 (kopia pomniejszona może być tańsza) | UNVERIFIED | jw. |
| `post-on` / `post-off` | `rq_post 1` / `0` | control / lever (Medium) | brak liczby | UNVERIFIED | 0106: Medium = +16 ms łącznie (HDR + post + skala + detail + kaskady) |
| `shadows-off` ✓ | `rq_shadow 0` | ceiling | −0,9 | ESTIMATED | 0106: cienie (dystans 0) |
| `shadow-25` / `shadow-50` | `rq_shadow 25` / `50` | lever / control | 0 (szum ±0,3) / brak liczby | ESTIMATED / UNVERIFIED | 0136 r2c: 25 m / 512 px = szum |
| `lod-030` ✓ / `lod-040` | `rq_lod 0.3` / `0.4` | lever | −1,4…0 | ESTIMATED | 0106: LOD bias ×0,6 = 1,4; R8 P12: 0–1,4 przy limicie |
| `far-720` | `rq_far 720` | lever | −0,7…0 | ESTIMATED | 0106: 900 → 720 m; R8 P11 |
| `trees-off` | `rq_trees 0` | ceiling | −3,0…−2,4 | ESTIMATED | 0106 (przed 0113/0136 — dziś mniej) |
| `impostors-off` ✓ | `rq_impostors 0` | ceiling | −0,5 (G3-B; G3-A ≈ 0) | ESTIMATED | 0136: impostory 1,37 → 0,51 ms po ImpostorTrim |
| `hlod-walls-off` ✓ | `rq_hlodpart 2` | ceiling | −1,8…−1,5 | ESTIMATED | 0106: 1,8; 0113: ściany jednoprzebiegowo −0,28 |
| `hlod-canopy-off` | `rq_hlodpart 1` | ceiling | −0,9…0 | ESTIMATED | 0106: korony 0,9 (po 0113 mniej, niezmierzone) |
| `thin-45` / `card-025` | `rq_thin 45` / `rq_card 0.25` | lever | −0,3 / 0 | ESTIMATED | 0106: przerzedzanie ×0,5 / karty ×0,5 |
| `cull-300` / `hlod-50` | `rq_cull 300` / `rq_hlod 50` | lever | brak liczby | UNVERIFIED | brak pomiaru |
| `mirrors-off` | `rq_mirror_off 1` | ceiling (nie ustawienie — lusterka zawsze użyteczne) | −1,46…−0,75 | ESTIMATED | 0106: 0,75–1,25; 0136 r2: 1,46 |
| `glassfast-off` | `rq_glassfast 0` | control czułości | +0,9 | ESTIMATED | 0106 Decyzja pkt 1 |

Wniosek z samych szacunków (do potwierdzenia pomiarem): do zamknięcia ~1,0–1,2 ms na p95 nie wystarczy żaden pojedynczy „lever”
zgodny z D50 poza LOD bias / far clip (oba widoczne, decyzja właściciela); pułapy lasu (ściany HLOD, impostory) dotyczą głównie G3-B.
Kopie głębi/koloru i post są na Low wyłączone — warianty `*-on` mierzą koszt ewentualnego włączenia, nie oszczędność.

## Czego ta runda NIE obejmuje
- `androidBlitType` 0 vs 2 (R8 P1) to ustawienie gracza w `ProjectSettings` → para APK, nie argument uruchomienia. Skrypt to obsłuży
  bez zmian: dwie sesje z `-Apk <A>` i `-Apk <B>` (ten sam versionCode) i wariantem `baseline` + dowolnym kontrolnym; porównanie
  tabel ręcznie. Patch `ProjectSetup` + ADR — osobno, u lidera.
- Pomiar w cyklach GPU / przy stałym zegarze (R8 P8) — wymaga Arm Performance Studio albo libGPUCounters; tu tylko `-Uncapped`
  (fps 240) jako przybliżenie „bez wpływu governora” (ADR 0106: z limitem GPU p50 30,0, bez 27,9 ms).
- Kamera główna z własnym ustawieniem „Depth/Opaque Texture = On/Off” ignoruje asset URP — `rq_depthtex`/`rq_opaquetex` działają
  tylko dla kamer „Use Pipeline Settings” (UNVERIFIED dla kamery kabiny; sprawdzić w Frame Debuggerze, czy pojawia się CopyDepth/CopyColor).

## Konflikty i kolejność scalania (F7 = PR #110 `shadows-0240`, F6 = 0239 płoty)
Sprawdzone `git merge-tree` względem `origin/shadows-0240`: jedyny konflikt to `STATUS.md` (plik roboczy obu gałęzi — wziąć
dowolny / usunąć). Pliki wspólne z #110: `RenderOverrides.cs` (scala się automatycznie: 0241 dopisuje tylko ogon wyrażenia `Any`
i jedną linię przed `PsoWarmup.Init(arg)`; #110 dopisuje `rq_thinshadow` w innych liniach), `docs/PERFORMANCE_BUDGETS.md`
(dopiski w różnych miejscach), `STATUS.md`. 0241 **nie zmienia** `QualityProfile.cs`, `QualityProfile.asset`, `URP_Low.asset`,
`ProjectSetup.cs`, `WorldInstances.cs` i **nie podbija `CurrentRevision`** (przełączniki runtime nie wymagają migracji).
- Nazwy: 0241 nie wprowadza żadnego klucza `rq_shadow*` / `rq_thinshadow`. Warianty cieni używają klucza `rq_shadow` (dystans,
  0 = wyłączone), który istnieje w main od ADR 0013/0106; nowe klucze 0241 to tylko `rq_depthtex`, `rq_opaquetex`, `rq_impostors`,
  `rq_hlodpart`, `rq_abtag`.
- **Proponowana kolejność: #110 (0240) → 0241.** Powód: #110 zmienia stan bazowy Low (bias cieni 1,0/1,0 → 0,4/0,3, cienkie obiekty
  bez cienia), więc sesję A/B warto mierzyć na APK już z #110 — wtedy `baseline` = docelowy Low. Odwrotna kolejność też się scala.
- Po scaleniu #110 (osobny mały commit, nie w tej gałęzi — klucza nie ma jeszcze w main i test katalogu by nie przeszedł): dodać do
  `tools/perf/gpu-ab-variants.json` wariant kontrolny `thinshadow-on` = `{"rq_thinshadow": "1"}` (koszt cieni cienkich obiektów na
  Low; szacunek z ADR 0240) i ewentualnie `shadowbias-old` = `rq_shadowbias 1` + `rq_shadownormal 1`.
- F6 (płoty, `WorldInstances.cs`): 0241 tego pliku nie zmienia; używa istniejących flag `AbImpostorOff` / `AbHlodPart`.

## Weryfikacja
Uruchomione w chmurze: `uv run --project tools/perf pytest tools/perf/tests -q` → 61 passed (18 nowych w `test_gpuab.py`: katalog,
klucze katalogu czytane przez grę, percentyle/rozgrzewka, okna `rq_ab`, odrzucenia, parowanie po bloku, CSV/MD, CLI).
Nieuruchomione: kompilacja C# i EditMode (`GpuAbOverridesTests`, 19 przypadków), `scripts/gpu-ab-a16.ps1` (także `-DryRun` — brak
pwsh), wszystko na telefonie. Ryzyka do sprawdzenia przy kompilacji: `ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>()`
w teście EditMode (URP 17.3) i publiczne settery `supportsCameraDepthTexture` / `supportsCameraOpaqueTexture`.

Komendy lidera (po scaleniu; telefon odblokowany, bez działającego Unity):
```
pwsh scripts/test.ps1 -Platform EditMode                                   # GpuAbOverridesTests
pwsh scripts/build-android.ps1                                              # czysty APK Low z tym kodem
pwsh scripts/gpu-ab-a16.ps1 -DryRun                                         # plan: 60 przebiegów, ok. 125 min
pwsh scripts/gpu-ab-a16.ps1 -Apk artifacts/apk/kamion-<ver>-<sha>.apk -Mode Camera -Uncapped      # etap 1: ranking, ok. 85 min
pwsh scripts/gpu-ab-a16.ps1 -Variants <zwycięzcy> -Segments A,B -Fps 30    # etap 2: budżet GPU p95 przy limicie
pwsh scripts/device-metrics.ps1 -Serial RFGL34SJYDZ -Launch -DurationSeconds 121 -WarmupSeconds 25 -Tier Low -Fps 30 -Scene WorldC -Autopilot route -Speed 30 -Trailer 40 -Extra telemetry=1,route_end=450,rq_abtag=lod-030,rq_lod=0.3   # pojedynczy przebieg ręcznie
uv run --project tools/perf python -m perfgate.gpuab report artifacts/gpu-ab/<ts>
```

## Otwarte
- Pomiar (cała tabela) — lider na A16; wynik dopisać do tego ADR i do `docs/PERFORMANCE_BUDGETS.md`.
- Zmiana profilu Low dopiero po pomiarze, ocenie wizualnej (`visual-qa -Rq`, kamery kontrolne) i decyzji właściciela dla wariantów
  widocznych (skala, LOD bias, far clip).
- `androidBlitType` (para APK), RenderDoc dla liczby próbek MSAA przy `msaa: 2`, pomiar w cyklach GPU (R8 P1/P8).

## Uzupełnienie s25 — B-113: para APK i procedura pomiarowa

Stan. Kod i plan zweryfikowane offline. Wyniki na A16 oraz wybór ustawienia pozostają `UNVERIFIED`. D73 ustanawia Windows
główną bramką. Android Low zachowuje tu próg diagnostyczny 33,3 ms GPU p95 na obu odcinkach (G3).

**P1, wariant builda.** Unity 6.3 stosuje `AndroidBlitType` podczas prezentacji na OpenGLES3, a na Vulkanie
ignoruje to ustawienie. [Dokumentacja Unity 6.3](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/androidblittype)
`ProjectSetup.ApplyAll` (przez `ApplyPlayerSettings`) nadal zapisuje Always (0) i kolejność Vulkan, OpenGLES3.
`build-android.ps1 -AndroidBlit 0|2` tworzy w `artifacts/apk/blit/` APK z końcówką `-gles3-blit0.apk` i `-gles3-blit2.apk`.
Katalog oddziela pomiary od automatycznego wyboru ostatniego zwykłego APK.
`BuildCommands` ustawia tryb blitu i wyłącznie OpenGLES3 w obrębie `BuildPipeline.BuildPlayer`. Po buildzie
przywraca tryb blitu, listę API i stan automatycznego doboru API w `finally`, także po wyjątku.
Sesja `gpu-ab-a16.ps1 -BlitAutoApk` sprawdza wspólną nazwę buildu z czystej rewizji, manifest pakietu,
ten sam `versionCode` i różne SHA-256. Zapisuje oba hashe w sesji i hash konkretnego APK w każdym przebiegu.
Na danej kamerze lub odcinku kolejność par jest A/B, B/A, A/B, B/A przy czterech powtórzeniach.
`-Lighting` przypina pogodę (domyślnie clear w sesji blitu), a skrypt sprawdza potwierdzenie gry.
Log builda powinien zawierać tryb blitu i `API=OpenGLES3 only`. Skrypt zapisuje `graphicsApi` z linii
`[GPUAB] api=OpenGLES3 … abtag=<wariant>` bieżącego startu i odrzuca przebieg, jeśli API jest inne, brakujące
lub niejednoznaczne. Ponowne generowanie raportu również odrzuca przebiegi par bez potwierdzonego GLES3,
w tym archiwalne sesje sprzed wprowadzenia tego pola. Sprawdzić landscape i stały rozmiar bufora. Parę
budować z tych samych zaimportowanych scen, przy identycznych flagach poza `-AndroidBlit`.
Ocena rozdziału ścieżek Always i Auto wymaga przechwycenia klatki. Raport GLES3 podaje wyniki diagnostyczne.
Bramka A16 Low/30 G3-A/G3-B wymaga osobnego przebiegu na zwykłym APK z potwierdzonym Vulkanem.

### Odbiór przez lidera po publikacji #12

1. **Unity.** Przed blokiem Unity sprawdzić, czy nie trwa sesja `PHONE_RUN`. Zająć slot poleceniem
   `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-b113-s25` i zwolnić po bloku przez
   `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner codex-b113-s25`. Zapewnić wyłączność procesu na projekt.
   Uruchomić testy, zwykłe buildy do P8, MSAA i pomiaru budżetu oraz dwie pary GLES3 do diagnostyki blitu.
   Sprawdzić diff po Unity i cofnąć wygenerowane zmiany ustawień zgodnie z regułami repo.

   ```powershell
   pwsh scripts/test.ps1 -Platform EditMode -Filter Game.Tests.AndroidBlitBuildOverrideTests
   pwsh scripts/test.ps1 -Platform PlayMode -Filter Game.Tests.GpuAbMsaaPlayModeTests
   pwsh scripts/build-android.ps1 -Development
   pwsh scripts/build-android.ps1
   pwsh scripts/build-android.ps1 -Development -AndroidBlit 0
   pwsh scripts/build-android.ps1 -Development -AndroidBlit 2
   pwsh scripts/build-android.ps1 -AndroidBlit 0
   pwsh scripts/build-android.ps1 -AndroidBlit 2
   ```

2. **P8 przed oceną P1 i MSAA.** W Arm Streamline na A16 rozpocząć od zwykłego Development, Low, Vulkan, landscape,
   clear i stałych kamer `g3a_eye_s0412` oraz `g3b_eye_s1682`. Zapisać model, sterownik, API, rozdzielczość,
   temperaturę i surowy ślad. Zaznaczyć przedział po rozgrzewce, przed zrzutem ekranu i odczytem PSS.
   Wykres częstotliwości GPU ma potwierdzić ten sam stały poziom w całym wybranym oknie dla obu warunków.
   Jeżeli urządzenie nie udostępnia stałego zegara, użyć licznika GPU Active Cycles i porównać
   sumę cykli podzieloną przez liczbę renderowanych klatek z dokładnie tego samego przedziału.
   Zapisać okna, cykle, liczbę klatek, MHz i temperaturę razem z surowym śladem.
   Bez wiarygodnego zegara i licznika wynik P8 pozostaje `UNVERIFIED`. `-Uncapped` może służyć do
   rankingu orientacyjnego, nie jest dowodem stałego zegara. Ręczne sesje A16 prowadzić z rezerwacją
   `PHONE_RUN` zgodnie z regułami lidera. Użyć następującego przebiegu do sprawdzenia
   gotowości testowej kamery i ustawień kontrolnych, powtórzyć dla drugiej kamery:

   ```powershell
   pwsh scripts/device-metrics.ps1 -Launch -Scene WorldC -Tier Low -Fps 30 -QaCamera g3b_eye_s1682 -DurationSeconds 60 -WarmupSeconds 20 -Extra 'lighting=clear,qacam_set=gate3,rq_scale=0.75,rq_pacing=0'
   ```

3. **P1.** Po próbie P8 na Vulkanie przechwycić obie wersje Development GLES3 na tych samych kamerach.
   Porównać ewentualny pełnoekranowy blit oraz zapis do bufora domyślnego. Ocenić poprawność orientacji, HUD,
   krawędzi i lusterek. Porównać następnie parę GLES3 release. `$apk0` i `$apk2` to ścieżki
   do pary release, `$evidence` to katalog dowodów zadania. Sesja skryptu przejmuje `PHONE_RUN`
   i zapisuje zrzut oraz logi per przebieg.

   ```powershell
   $py = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
   pwsh scripts/gpu-ab-a16.ps1 -Apk $apk0 -BlitAutoApk $apk2 -Mode Camera -Cameras g3a_eye_s0412,g3b_eye_s1682 -Repeats 4 -DryRun
   pwsh scripts/gpu-ab-a16.ps1 -Apk $apk0 -BlitAutoApk $apk2 -Mode Camera -Cameras g3a_eye_s0412,g3b_eye_s1682 -Repeats 4 -OutDir "$evidence/blit-camera" -ReportPython $py
   pwsh scripts/gpu-ab-a16.ps1 -Apk $apk0 -BlitAutoApk $apk2 -Segments A,B -Tier Low -Fps 30 -Repeats 4 -OutDir "$evidence/blit-drive" -ReportPython $py
   ```

4. **MSAA.** W zwykłym Development APK z potwierdzonym Vulkanem przechwycić ten sam kadr lasu i ulicy z
   `rq_msaa=1`, `rq_msaa=2` i `rq_msaa=4`. W RenderDoc zapisać faktyczną liczbę próbek zasobów koloru i głębi
   z przebiegu geometrii przed resolve (nie backbuffer), stan alpha-to-coverage i przebieg resolve. Do rozstrzygnięcia
   kosztu sprzętowego zestawić ślady P8 dla tych trzech ustawień. Dwie widoczne próbki Vulkan nie rozstrzygają
   wewnętrznej promocji sprzętowej opisanej przez Arm. Zestawić wynik z ADR 0013 i sprawdzić migotanie w ruchu.
   Skrypt daje osobno p50/p95 dla bazowego Low (MSAA 2× według assetu), 1× i 4×:

   ```powershell
   pwsh scripts/gpu-ab-a16.ps1 -Apk $apkVulkanDev -Mode Camera -Cameras g3a_eye_s0412,g3b_eye_s1682 -Variants msaa-1,msaa-4 -Lighting clear -ReportPython $py
   ```

5. **Las, szyba, adaptacja i budżet treści.** Na zwykłym release APK Low/30 użyć logu `[GPUAB] api=Vulkan`
   do potwierdzenia API każdego przebiegu G3-A i G3-B w odbiorze budżetu (próg GPU p95 ≤ 33,3 ms). Użyć
   `-Variants hlod-walls-off,hlod-canopy-off,impostors-off,forestfast-off,glass-off-window,glassfast-off`.
   Wyłączenia pokazują pułap kosztu i są diagnostyką. Szybę ocenić w trybie Drive, w widoku kabiny, z rozbicia B − A dla
   `glass-off-window`. Porównać ściany, korony i impostory przede wszystkim na G3-B. Adaptacyjną skalę poniżej 0,75 rozważyć po
   zgodzie właściciela (D50), na określonych ciężkich oknach i po ocenie czytelności krawędzi, napisów i stabilności
   skali. Dla każdej rundy nowych treści agent dostarcza odcinek, rewizję, surowe CSV i powtórzony A/B:
   w kopii katalogu z `-Catalog` podać `rq_ab=off:m.<fragment-nazwy-materiału>`, `rq_scale=0.75` i `rq_pacing=0`.
   Dopasowanie jest po fragmencie nazwy materiału. Sprawdzić log `[PASSAB]` i kadr, że odcięto właściwe obiekty.
   Zestawić pracę GPU z P8, B − A z okien (mediany, odrzucić czas po przełączeniu) i dwa przebiegi G3 Low/30
   dla właściwej bramki. Dodatkowy koszt musi mieścić się w zmierzonym zapasie do 33,3 ms. Jeżeli baza już
   przekracza próg, zanotować koszt i wymaganą kompensację. Brak zapasu nie uzasadnia automatycznego cięcia jakości.

6. **Visual QA.** Na tych samych danych #12 wykonać przed i po, pod slotem, na obu rewizjach:

   ```powershell
   foreach ($weather in 'clear','overcast') {
       pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier High -Lighting $weather -OutputDir "$evidence/vqa/$phase/$weather"
   }
   ```

   `$phase` ma wartość `before` albo `after`. Obejrzeć PNG parami. Desktopowe High służy do odbioru regresji świata i kabiny.
   Android Blit Type ocenić na rzeczywistych zrzutach z A16 obu APK, osobno clear i overcast, oraz w ruchu.
   Zapisać porównania, ślady RenderDoc/Streamline i tabele w `artifacts/codex-b113-s25/`.
   Lista kafli do odświeżenia jest pusta. Do pomiaru potrzeba istniejącej sceny WorldC i tych samych danych G3 w obu APK.
