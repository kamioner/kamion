# Performance budgets (initial, Stage 0)

## PC (Windows) — platforma główna od D73 (ADR 0260, ADR 0266) — wszystko `WORKING_VALUE`
Klasy **min / zalecany / wysoki** (FPS, rozdzielczość, tier, p50/p95/p99, klatki > progi, RAM/VRAM procesu, czas ładowania
regionu, draw calls, trójkąty, GC): tabela w `docs/03` § „Klasy sprzętu PC i budżety”, dane dla parsera w
`tools/pcperf/budgets/pc-budgets.json` (jedno źródło — test `test_docs03_table_matches_budget_file` pilnuje zgodności).
Narzędzie: `PcFrameMetricsRecorder` (player, `-metrics <dir>`) + `scripts/pc-metrics.ps1` + `tools/pcperf/pc_metrics.py`.
Klasy min / zalecany = wymagania sprzętowe z **D74** (min: i5-6400 / GTX 660 / 8 GB → Low 1080p 30 fps; zalecany:
i5-9600 / GTX 1660 / 12 GB → High 1080p 60 fps; dysk ≤ 25 GB — wszystko `WORKING_VALUE`).
**Zmierzone na PC dla klas: nic** (stan 15.11.2026). Jedyny pomiar to informacyjny przebieg ADR 0261 na maszynie deweloperskiej
(RTX 5070, High, 1600×900, bez limitu, głównie na postoju) — nie jest referencją i nie zalicza żadnej klasy.

### Budżety kafli per tier z pomiaru (D83, 17.11.2026) — `WORKING_VALUE`, emulacja RTX 5070
Pomiar to 66 przebiegów (11 punktów × 6 konfiguracji, 1080p) na starym buildzie e28533ca31. Część przebiegów szła na
obciążonej maszynie. Pełny raport: `docs/reports/PC-BUDGET-2026-11-16.md`.
Proponowane budżety p95 na kamerę (`pc-budgets.json` → `tileBudgetsD83`, parser ich jeszcze nie sprawdza):

| tier | tris | draws |
|---|---|---|
| Low | 1,5 M | 1 600 |
| Medium | 2,5 M | 2 200 |
| High | 4,0 M | 2 500 |
| Ultra | 10 M | 5 000 |

Koszt na RTX 5070 to ~0,6–0,7 ms na 1 000 draw calls i ~0,4–0,7 ms na 1 M trójkątów; obie wielkości są skorelowane.
Klatka jest ograniczona przez CPU. Skalowanie na sprzęt klas D74 nie jest zrobione (brak cytowanego źródła).
Gęste kafle 2,6–3,75 M (ADR 0278) bez LOD z ADR 0282 nie mieszczą się w Low ani Medium, a na High tylko przy jednym gęstym
kaflu w kadrze.

Wszystko poniżej to budżety **mobilne** — od D73 🔒 zabezpieczenie dla przyszłej wersji telefonowej (odroczone, nie usunięte).

Status: **initial**. Targets are `WORKING_VALUE`s until measured scenes exist; rendering-perf owns refinement.
Measurement tool: Boot diagnostics (`DiagnosticsSampler`, rolling 600-frame window, nearest-rank percentiles) +
`scripts/device-metrics.ps1` (full-session CSV, percentiles after a 5 s warm-up, `dumpsys meminfo` PSS, battery temperature).

## Targets per device class

| Device / tier | Target FPS | Frame-time p95 | Frame-time p99 | Memory (PSS) | Thermal | Status |
|---|---|---|---|---|---|---|
| Galaxy A16 (Helio G99, Mali-G57 MC2, 4 GB) / Medium | 30 | ≤ 34.0 ms | ≤ 40 ms | ≤ 1.2 GB total app | no throttling (status ≤ light) after 30 min | WORKING_VALUE |
| Galaxy A16 / Low | 30 (60 optional in menus) | ≤ 34.0 ms | ≤ 40 ms | ≤ 1.0 GB | same | WORKING_VALUE |
| Galaxy S24+ / High–Ultra | 60 | ≤ 17.0 ms | ≤ 20 ms | ≤ 2.0 GB | same | measured at the 30 FPS cap only (r5: GPU 12–22 ms in the A7/world QA views, PSS ≤ 1.06 GB, MSAA 2×); gate 3 at 60 FPS (fefd804): p50 16.7 / p95 33-50 ms, GPU p50 14.8 ms (cool run) = vsync misses; ADR 0046: High adaptive render scale 0.80-1.00 (GPU p90, 2 s windows), thermal 30 FPS fallback, soft shadows Low, tree shadows LOD0 - UNVERIFIED; r8 (e3671b4): floor 0.80 reached in 4 s, GPU p90 still 18.5-24 ms there (≈ 13 ms resolution-independent, UNVERIFIED fit) → 43-47 FPS judder; ADR 0062 (D36): floor 0.70 (FSR 1.0 0.75 already in URP_High, now generator-owned), predictive step-down, frame-pacing 30 FPS fallback, `scale=` in [DIAG] / `render_scale` in the CSV - A/B on S24+ pending |

Rationale: 4 GB devices kill background-heavy apps around 1–1.5 GB PSS; Android `lowmemorykiller` thresholds are device-specific → re-check on A16 when real content exists.

Gate 3 applies the time budget to the requested cap: 30 FPS uses p95 ≤ 34 ms and p99 ≤ 40 ms,
60 FPS uses p95 ≤ 17 ms and p99 ≤ 20 ms. PSS stays tier-based at 1000 / 1200 / 2000 / 2000 MB.
Each missing or non-finite frame-time percentile has a `null` budget verdict in `gate3-result.json`
and appears as `UNKNOWN` in the console.
These are `WORKING_VALUE`s. A 60 FPS run that drops to 30 FPS still uses the 60 FPS thresholds.

## Per-frame CPU/GPU split (to be filled from Stage 1 profiling)
Physics fixed step, vehicle, world streaming, rendering CPU, GPU — not budgeted yet; needs a non-empty scene.

### Vehicle physics step (Stage 1)
| What | Value | Where measured | Status |
|---|---|---|---|
| Fixed step | 100 Hz (`fixedDeltaTime` 0.01 s), ≤ 10 steps per rendered frame | ProjectSettings/TimeManager.asset | set |
| Tractor solver + Unity adapter per step (excl. PhysX simulate) | 23–26 µs mean | desktop editor, PlayMode tests (`VehicleBody.AverageStepMicros`) | **desktop only — not a phone number** |
| Ground raycasts per step | 60 (4 wheel ends × 15 rays) | by construction | measure PhysX query cost on A16 |
| GC allocations per fixed step | 0 | PlayMode `FixedStep_ZeroGcAllocation` (2000 steps) | ✅ |
| Galaxy A16, DrivingLab with autopilot (R50, 40 km/h): FPS p50/p95/p99, PSS, temperature | — | `pwsh scripts/device-metrics.ps1 -Launch -DurationSeconds 90 -Scene DrivingLab -Autopilot circle50 -Speed 40` | **not measured — phone locked (2026-11-09)** |

### Vehicle combination (Stage 2)
| What | Value | Where measured | Status |
|---|---|---|---|
| Tractor + trailer solver + Unity adapter per step (excl. PhysX simulate), 40 t, cruising with steer | **61 µs mean** (solo tractor 23 µs) | desktop editor (Mono), PlayMode `Combination_FixedStep_ZeroGcAllocation` | **desktop only — not a phone number** |
| Same core, .NET runner (Release, no Unity) | p50 6.4–6.7 µs | `docs/PHYSICS_VALIDATION.md` §4 | desktop |
| Ground raycasts per step, combination | 152 (10 wheel ends × 15 + 2 landing-gear legs) → 15 200/s | by construction | measure on A16; `RaycastCommand` batching is the fallback |
| GC allocations per combination step | 0 | PlayMode, 2000 steps | ✅ |
| Extra cameras in the cab view | 6 mirrors (R46 II x2, IV x2, V, VI) with render textures sharing a hard cap of 1/2/2/6 mirror renders per frame (Low/Medium/High/Ultra; High 3 -> 2, ADR 0046 addendum), weighted round-robin (main 1, convex 0.5); High reserves 1 slot for class II (steady every 2nd frame) and rotates the convex mirrors in the other, only glass on screen; main RT 224/288/384/512 px high (Low × `mirrorResolutionScale` 0.75 = 168 px, ADR 0136 r2), convex 0.43-0.6 of that; far clip 150/250/400 m (convex half); no shadows/post/MSAA (ADR 0042). ADR 0243 (D70, mirror windows on screen = default): Low uses the due-based step without spare fill, class II every 3rd frame (10 Hz at 30 FPS), classes IV-VI every 16th (32nd standing) = 0.67-0.92 renders/frame instead of 1.00 (ESTIMATED -0.06..-0.42 ms GPU p50 on A16 Low from the 0.75-1.25 ms/render of ADR 0106); Medium/High/Ultra unchanged | `VehicleCameraBudget`, `RenderTextureMirror`, `MirrorRefreshSchedule` | WORKING_VALUE - measure GPU/CPU ms on A16 Low and S24+ High in the cab view |
| Parked vehicles (instanced `car_/van_/tractor_/trailer_/contact_`) | cull 300 m on every tier, Low 150 m (`QualityProfile.Tier.vehicleCullM`, ADR 0136 r2: A16 G3-A ~370 cars within 300 m, 7-12 submeshes each) | `WorldInstances` | measured: A16 G3-A capped GPU p95 -1.3 ms (r2b) |
| Reversing camera | only in R (or forced), 320×180 … 640×360, every 2nd frame on Low/Medium | `VehicleCameraBudget` | WORKING_VALUE |
| Vehicle audio memory | ADPCM Compressed In Memory, build report "Sounds" 13.1 MB | `artifacts/logs/build-*.log` | matches AUDIO_DESIGN §6 estimate (≈ 13 MB) |
| Galaxy A16, DrivingLab, 40 t combination on autopilot | — | `pwsh scripts/device-metrics.ps1 -Launch -DurationSeconds 90 -Scene DrivingLab -Autopilot circle50 -Speed 40 -Trailer 40` | **not measured — phone locked** |

## Measured: empty Boot scene on Galaxy A16 (Stage 0 baseline)
_Not measured yet — see `docs/reports/GATE-0.md` for the state of the measurement._

## World rendering per tier (look development, ADR 0010) — all UNMEASURED
Assumptions for the imported world (WorldC). Source of the settings: `game/Assets/_Project/Rendering/Resources/QualityProfile.asset`.
"Estimate" columns come from `SceneStats` in the visual-QA runner (CPU-side frustum + LOD selection, submeshes before SRP
batching, `artifacts/visual-qa/WorldC/it5/*/stats.txt`, 2026-11-09) — they are **not GPU counters and not phone numbers**.

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Budget: draw calls (before SRP batching) | 250 | 350 | 800 | 1000 |
| Budget: triangles in view | 350 k | 550 k | 1.5 M | 2 M |
| Budget: texture memory | 64 MB | 96 MB | 256 MB | 384 MB |
| Budget: main-light shadow pass | 1.0 ms | 1.5 ms | 2.0 ms | 3.0 ms |
| Estimate: Andersa driver view (draws / tris) | 44 / 269 k | 73 / 485 k | 97 / 838 k (High, LOD bias 1.5) | — |
| Estimate: Rondo Putry from 40 m | 54 / 445 k | 66 / 653 k (over) | 85 / 1.06 M | — |
| Estimate: truck at the gate (draws / shadow-caster draws) | 186 / 170 | 186 / 340 | 189 / 510 | — |
| World textures (8 × 512² / 256², ASTC 6×6 on Android) | ≈ 1.3 MB | same | same | same |
| Baked ground sky visibility + far sun (ADR 0064, RGBA32 + mips; region bialystok-industrial-c) | 5.6 MB (2 m) | 5.6 MB (2 m) | 22.4 MB (1 m) | 22.4 MB (1 m) |
| Status | UNMEASURED | UNMEASURED | UNMEASURED (no flagship) | UNMEASURED (no flagship) |

Findings to act on once the A16 is measured:
- **Graybox tractor + trailer ≈ 178 renderers**: ~180 draws and ×cascades shadow-caster draws by themselves. The real truck
  model must be merged per material (target < 30 draws for the combination) — the world is cheap next to it.
- **Terrain LOD0 (135 k tris per 256 m chunk) dominates the triangle count**; Medium uses LOD bias 0.8 and still exceeds
  550 k in the roundabout overview (not a driving view). If the A16 is vertex-bound: drop LOD0 except the chunk under the
  truck, or ask world-builder for a 1.5 m LOD0.
- **Meshes in the APK: 220.8 MB** (all chunk LODs ship, ADR 0011) → PSS risk on 4 GB; measure with
  `scripts/device-metrics.ps1 -Launch -Scene WorldC -Autopilot route -Speed 50`.
- Post-processing on Medium (HDR + Neutral uber pass at 0.85 scale ≈ 1.8 Mpx) is the first thing to switch off if the GPU
  frame is over 33 ms; Low already runs without it and looks nearly the same.

Device runs to do (phone was PIN-locked 2026-11-09): WorldC Low/Medium, route autopilot at 50 km/h, 90 s and 30 min:
p50/p95/p99, PSS, temperature; Frame Debugger / Arm Performance Studio for the draw and shadow numbers above.

## Measured on the Galaxy A16 — world C, 2026-11-09 r3 (ADR 0013)
Source: `docs/reports/device/DEVICE-RUN-2026-11-09.md` §r3. GPU = `FrameTimingManager` p50, 30 FPS cap.

| View | Low | Medium |
|---|---|---|
| Start route, 40 t, 50 km/h (s ≤ 900 m) | 29.98 FPS, p95 33.50 ms, GPU 16.3 ms, PSS 534 MB | 29.97 FPS, p95 33.52 ms, GPU 23.2 ms, PSS 559 MB |
| DK8 forest (`dk8-dk19-exit`, worst view so far) | 30.0 FPS, GPU 26.1 ms | 27.0 FPS, GPU 36.9 ms (over budget) |
| World collision cooking at load (265 meshes) | 250–259 ms (S24+: 71–78 ms) | same |

Medium tier is MSAA 2× (4× cost +28 ms GPU in the forest on the G57). Leaf cards use `Kamion/Vegetation` on Low/Medium.

## Measured: TRAKT art truck vs graybox (track A7), 2026-11-09
Source: `docs/reports/visual/truck-A7/README.md`. WorldC, control camera `cab-gate` (driver eye at the spawn), same camera in both APKs.

| | graybox | TRAKT (A6 LOD0-2 + interior) |
|---|---|---|
| Galaxy A16, Low, uncapped (vsync 60) | 59.35 FPS, GPU p50 15.78 ms, PSS 560 MB | 59.49 FPS, GPU p50 15.94 ms, PSS 579 MB |
| Galaxy S24+, High, uncapped, thermal status 2 (warm all session) | 44.85 FPS, GPU 21.88 ms, PSS 1001 MB | 47.43 FPS, GPU 20.02 ms, PSS 1074 MB |

Truck content per tier: Low = exterior LOD2 14.5k + interior LOD2 19.0k tris, 512/256 atlases; Medium = LOD1-2 + interior
LOD1 34.9k; High = LOD0-1 (82.9k) + interior LOD0 75.4k, 2048 atlases. Build +54 MB uncompressed, APK +12.1 MB. Open: S24+ High
`cab-dash` view in sun 36 ms GPU (warm phone; shadows on the full-screen interior +7 ms) - profile on a cold phone.

## Measured: A8 vehicle look (clear coat, reflection capture, contact shadows, cab lift, dusk lamps), 2026-11-09
ADR 0021. Same APK (734e0d8 + A8 commits), WorldC overcast, uncapped, `rq_a8=0` (all A8 features off) vs default.

| | A8 off | A8 on |
|---|---|---|
| Galaxy A16, Low, `truck-34` (vsync 60, battery 29.9 C, status 0) | GPU p50 15.92 / p95 18.05 ms, CPU 9.61 ms, PSS 632 MB | GPU p50 15.91 / p95 18.02 ms, CPU 9.79 ms, PSS 625 MB |
| Galaxy A16, Low, `cab-dash` | GPU p50 15.97 / p95 18.21 ms | GPU p50 15.97 / p95 18.11 ms |
| Galaxy S24+, High, `truck-34` (31-37 C, status 0-1, order bias) | GPU p50 8.64 (cold) / 10.00 (warm) ms, CPU 7.36 / 8.42 ms | GPU p50 9.73 ms, CPU 8.99 ms; capture off: GPU 9.63, CPU 8.44 ms |

A16 Low: no measurable GPU cost (no capture on Low; clear coat and contact patch within noise; budget was 2 ms). S24+ High:
GPU within the thermal drift (< 0.4 ms), capture +0.5 ms CPU main (one 128 px face every 2 frames, Reflection camera type -
the first version, which let WorldInstances submit the instanced forest for every face, cost +4 ms CPU). Not measured: 30 min
thermal run with A8, dusk lamp point lights on High (4 pixel lights, uniform loop in Kamion/World Surface). ADR 0062: World Surface no longer reads the point lights; dusk pools are analytic on every tier (lampPools Low 4 / Medium 6 / High 8, ≤ 8 × ~20 ALU per world pixel at dusk only) - A16 cost UNVERIFIED. ADR 0191: road-luminaire footprint per luminaire (~24 ALU/pool), GGX lamp highlight High/Ultra only (`lampPoolSpecular`, +~14 ALU/pool, A/B `rq_lampspec`); draws/tris unchanged (WorldC stats A/B) - GPU cost UNVERIFIED.  s20 night-int: pool soft tail (~4 ALU/pool), night floor `lampFloorOff` (~4 ALU/px, A/B `rq_lampfloor`), lamp glare +1 draw (`lampGlareOff`, `rq_glare`), lit windows (`nightWindowsOff`, `rq_nightwin`); WorldC draws/tris identical on/off (ADR 0192 Integracja s20) - GPU cost UNVERIFIED.

**Correction (ADR 0056, 2026-11-10):** the capture above rendered the skybox only (no depth buffer) and never reached the
truck shaders, so "capture +0.5 ms CPU" is the cost of a sky-only capture. Since ADR 0056 every tier captures real geometry:
Low 64 px / 1 face per 10 frames / far 150 m, Medium 64 / 6, High 128 / 3, Ultra 256 / 2, no faces while parked
(< 2 m, < 20 s; High 0.5 m, 10 s). Editor upper bound per face: 148 draws, 179k tris (Low). Estimate for A16 Low:
<= +0.2 ms GPU average while driving (budget 0.3), 0 parked; peak frame ~1-2 ms GPU + CPU. **UNVERIFIED, measure with
and without `rq_envcap=0`** (A16 Low, S24+ High 60 FPS).

## Measured: A16 Low GPU frame breakdown, gate 3 G3-B, 2026-11-11 (ADR 0106)
Galaxy A16, Low, cab view, 40 t, 30 km/h, uncapped (GPU-bound, governor at max), same APK per row, `rq_ab` interleaved
4 s A/B windows (median of 12+12). Base GPU p50 27.9 ms (30.0 ms at the 30 FPS cap). Sources:
`artifacts/perf-low-r1/diag0..6/summary.txt`. Δ = GPU p50 saved without the element.

| Element | Δ GPU p50 (ms) |
|---|---|
| Own truck in the main camera | 4.7-5.4 (cab glass 3.6-4.3, of which raster+blend ~1.2; exterior 0.65; interior -1.2) |
| Instanced trees + forest HLOD | 2.4-3.0 (HLOD edge walls 1.8, HLOD canopy 0.9, impostors 1.6; tree shadows 0, thinning x0.5 0.3) |
| Render scale 0.75 -> 0.70 / 0.65 / 0.60 | 2.0 / 3.3 / 4.8 (~13 ms pixel-proportional at 0.75) |
| Far clip 900 -> 720 / 450 m; LOD bias x0.6 | 0.7 / 1.4; 1.4 |
| Mirrors (1 render/frame); mirror LOD 0.5 | 0.75-1.25; 0.1 |
| Shadows off; props + parked cars; HUD | 0.9; 0.3; 0.3 |
| MSAA 2x -> 1x; sky clouds/haze; A8 vehicle look | 0; 0; 0 |

ADR 0106 ships the Truck Glass fast path on Low/Medium: -0.9 ms GPU p50, image unchanged (PSNR 62-82 dB). Gate runs
with the clean APK: see ADR 0106 "Wynik".

ADR 0113 (r2, same method, `artifacts/perf-low-r2/diag1..2`): forest fast path on Low (`QualityProfile.forestFast`) -0.68 ms
GPU p50 (HLOD canopy on Kamion/Forest Canopy -0.30, HLOD edge walls one-pass -0.28, `_KAMION_VEG_FAST` ~0, vegetation aniso
2 -> 1 ~0, near-to-far cell order +0.1..+0.6 = rejected). The forest cost on the G57 is coverage/raster of large alpha-to-coverage
surfaces, not fragment ALU or texture filtering. PSO warm-up (GraphicsStateCollection, 140 + 134 Vulkan states, 3.5-5.3 s during
load): frames > 40 ms in the first 5 s of G3-A 17 -> 3, the Bieżeństwa roundabout burst is gone. Gate result (clean APK
6b6c1d8003): G3-A p99 33.6 ms without the capture window (official 49.9: `device-metrics.ps1` screencap + meminfo add ~12
frames > 40 ms at the end of every run), G3-B p99 33.6, GPU p95 31.7 / 32.2 ms. ADR 0113 "Wynik".

## Low shadows: thin casters and bias (ADR 0240, B-088) - UNVERIFIED on the phone
Low main-light shadow map unchanged (35 m, 1 cascade, 1024 px, hard; texel ~7.8 cm ESTIMATED). Bias 1.0 / 1.0 -> 0.4 / 0.3
(normal bias 1.0 removed ~16 cm of every caster silhouette: signal arm kept 33 % of its shadow area, 80 % at 0.3 - data
audit `tools/rendering/thin_shadow_audit.py`). Thin casters (`ThinShadowCasterPolicy`: lamps, sign / signal posts, bollards,
railings, fence posts, lattice gantries; 46 of 153 prop prototypes) cast nothing on Low (`thinCasterShadowsOff`,
A/B `rq_thinshadow`). ESTIMATED per G3 frame: -10..-30 instanced caster draws, -2..-10 k caster triangles, GPU -0.0..-0.1 ms
of the 0.9 ms shadow cost (ADR 0106); memory 0. Rejected by estimate: Low 2048 px (+6 MB, +0.3-0.8 ms), screen-space
contact shadows (>= 1-2 ms, no depth texture on Low). Measure: visual-qa `stats.txt` `shadowCasterDraws`, A16 G3-A/B.

## World content v2 (ADR 0012) — build and memory, 2026-11-09
Sources: `artifacts/world/bialystok-industrial-c-import.json` (bake), `BUILD_CONTENT` lines of the build logs (Unity build
report, sizes before LZ4HC), APK file sizes. Tile C = 4 km², 64 chunks, ≈ 110 800 instances (2 300 props + 108 500 trees).

| | Low/Medium (`WorldC`) | High (`WorldC_High`) |
|---|---|---|
| Run-time mesh memory, render (GPU bytes of non-readable meshes) | **62.1 MB** (terrain 29.2, road 9.6, furniture 9.4, LOD0 buildings ≤ 60 m from the route + LOD1 9.6, paved 2.8, bridge 1.0, markings 0.6) | 179.1 MB (terrain 123.9, buildings 31.8, …) |
| Instancing (prototype meshes + 110 784 matrices) | 9.0 MB | 9.0 MB |
| Collision source (positions + indices, before PhysX cooking) | 16.7 MB | same |
| **Total world mesh memory** | **≈ 88 MB** (target ≤ ~150 MB ✅) | ≈ 205 MB |
| World content in the build, uncompressed (build report) | 109.6 MB (meshes 62.4, collision incl. prebaked PhysX 33.6, instances 9.2, textures 4.2) | +179.4 MB `Meshes/High` (289.0 MB with both) |
| APK | **122.0 MB** (LZ4HC) | 228.0 MB (`-WorldHigh`, both tiers) |
| World share of the APK (APK − the last world-less APK 50.8 MB, `kamion-0.1.0-91960ba015`) | **≈ 71 MB** — target ~60 MB ❌ (≈ +11 MB) | ≈ +106 MB for the High tier |

v1 for comparison: 220.8 MB uncompressed meshes, APK 159.7–167.4 MB, WorldC PSS 790 MB on the A16.
Next levers for the last ~11 MB (not done, need a decision): run-time collision cooking instead of prebaked
(`bakeCollisionMeshes`, ≈ −17 MB raw, costs load time on the A16), 32-byte instance records instead of 64-byte matrices
(−4.6 MB raw), Play Asset Delivery / Addressables for the High tier (s23: Addressables withdrawn, see `docs/10` §3).

Frame estimates (visual-QA `stats.txt`, CPU-side, before SRP batching; world renderers + instanced props/trees):

| View | Low | Medium | High |
|---|---|---|---|
| Andersa driver | 167 + 60 draws / 234 k tris | 246 + 68 / 513 k | 343 + 120 / 1.18 M |
| Rondo Putry from 40 m | 190 + 50 / 290 k | 254 + 78 / 420 k | 303 + 125 / 1.03 M |
| Kwadrat Park docks | 167 + 22 / 228 k | 247 + 26 / 400 k | 323 + 77 / 1.28 M |
| DK8 forest | 43 + 62 / 179 k | 47 + 84 / 371 k | 71 + 120 / 1.34 M |

## APK audit 2026-11-09
Branch `worktree-agent-a71176f29dc96fb18` (merged with main a402d02, world v3.3 + TRAKT B2.1). Tool: `BuildCommands` now writes `*.top.txt` (top 30 packed assets + shader variants) next to the APK; `build-android.ps1 -ExtraUnityArgs '-noLeanApk','-noShaderStrip','-managedStripping','High'` for A/B runs. Android arm64 only, Low/Medium APK (no `-WorldHigh`).

| Build | APK MB | Textures MB (build report) | Shader variants | Note |
|---|---|---|---|---|
| Before (main + audit tooling) | 189.8 | 200.6 | 4056 | World content 133.5 MB (meshes 92.9, PBR textures 27.4, Instances 14.6, collision 11.9) |
| After: High truck+trailer sets out of Resources, variant stripper | **163.8** (-26.0) | 61.6 | 3848 (-208) | Low/Medium look unchanged; High tier on this APK falls back to Medium vehicle textures (`-WorldHigh` APK is unchanged) |
| 2026-11-10 E6 baseline (119b2c2, editor build) | 159.65 | 61.6 | - | world share = APK − `-noWorld` APK (58.07) = **101.6 MB** (upper bound: includes truck/trailer meshes ≈ 22.6 MB raw + world shaders); world raw 133.5 |
| 2026-11-10 E6: PBR Mask/Var half size on Android + compact instance TRS (ADR 0025) | **152.45** (-7.2) | 55.4 | - | world share **94.4 MB**, world raw 123.2 (PBR 21.1, Instances 10.6); visual-qa Low 21 cams PSNR ≥ 47.5 dB, no visible change. E6 ≤ 60 MB **not met**: next levers in ADR 0025 need a region re-import |
| Measured only, not committed: + managed stripping High | 166.0 vs 168.6 (same tree before the trailer change) = -2.6 | - | - | needs link.xml review, ProjectSettings patch below |

Findings: APK = data.unity3d 122 MB + il2cpp 13.7 + resources.resource (ADPCM audio, already minimal) 13.7 + libunity 8.7 + metadata 2.1 + dex 6.4. Truck textures are already per-tier ASTC (5x5 normals / 6x6 / 8x8 masks, 2048 max, mips on, non-readable); meshes non-readable, mesh compression off, world meshes already compact vertex formats (ADR 0012). World PBR is Medium tier 1024 px, ASTC per `materials_spec` (default 6x6), one set for Low and High. Variants: UberPost 768, World PBR 1256 (largest, 4 pragmas x tiers), Lit 448, World Surface 200 - stripping those needs keyword usage per tier (not done).
Not done: the world goal <= 60 MB is still not met (133.5 MB packed uncompressed; LZ4HC shrinks to roughly half in data.unity3d); remaining big items: Instances.asset 14.6 MB (Matrix4x4[] -> TRS half/quantised needs a `WorldInstances` change), PBR `-MaterialTier Low` (512 px, ~-20 MB but changes look: needs visual-qa), collision 11.9 MB.

ProjectSettings patch for the lead (not committed): (1) `managedStrippingLevel: Android: 1 -> 3` (High), test with a device run (reflection users: glTFast, Json); -2.6 MB. (2) `m_ShowUnitySplashLogo: 1 -> 0`, -1.2 MB, only if the licence allows; (3) `il2cppCompilerConfiguration` stays Release; consider `il2cppCodeGeneration: OptimizeSize` (not measured). (4) mipmap limit groups per quality (Unity 6 `mipmapLimitGroupName`) would let one APK drop top mips on Low at load time - saves RAM, not APK size.

High tier as a separate package (options, nothing deployed; **s23: options (b)/(c) via Addressables withdrawn — content model in `docs/10` §3, phone packs = AssetBundles per ADR 0234**): (a) status quo: two APKs, `-WorldHigh` ships WorldC_High + High sets (sideload/test; Play needs one artifact). (b) AAB + Play Asset Delivery install-time/fast-follow packs: High world + High truck/trailer textures as an asset pack, loaded via Addressables (Unity 6 supports Android asset packs through Addressables Play Asset Delivery); needs `buildAppBundle`, an Addressables group per tier, and the High sets taken out of Resources; Play delivers only to devices matching a texture-compression/device-tier targeting rule (device tier targeting can send the pack only to flagships). (c) Addressables remote groups on a CDN: no Play dependency, adds hosting and a download UI. Recommended: (b) once streaming chunks (ADR 0003) lands; until then the build flag (this change) is the cheap equivalent.

## PC tiers (D74, ADR 0269) — all WORKING_VALUE, UNMEASURED
Source of the values: `game/Assets/_Project/Rendering/Runtime/PcTierTable.cs` (+ `Resources/PcTiers/URP_PC_*.asset`), table with
sources in `docs/adr/0269-tiery-grafiki-pc.md`. Content (draws / triangles) = the same Low / `_High` scenes as the phone, so the
mobile content budgets above stay. Measurement: `scripts/pc-metrics.ps1` (ADR 0266) or `scripts/build-windows.ps1 -Run …
-Width 1920 -Height 1080`; the dev RTX 5070 is NOT a reference (ADR 0260). **Gate budgets (pass/fail) have one source:
`tools/pcperf/budgets/pc-budgets.json`** (table in `docs/03`, section "PC (Windows)" at the top of this file); the table below
is the per-tier design target of ADR 0269 — where they differ, the JSON wins (review #135 P2-6, ADR 0276).

| Tier | Reference class (D74) | Target | Frame-time p95 | Frame-time p99 | VRAM | Status |
|---|---|---|---|---|---|---|
| Low | GTX 660 2 GB / RX 460 / Intel HD 630, i5-6400, 8 GB | 1080p 30 fps | ≤ 34 ms | ≤ 40 ms | ≤ 1.8 GB | WORKING_VALUE, UNMEASURED |
| Medium | 4 GB class (GTX 1050 Ti / RX 570 4 GB) | 1080p 60 fps | ≤ 17 ms | ≤ 20 ms | ≤ 3.5 GB | WORKING_VALUE, UNMEASURED |
| High | GTX 1660 / RX 590, i5-9600, 12 GB | 1080p 60 fps | ≤ 17 ms | ≤ 20 ms | ≤ 5 GB | WORKING_VALUE, UNMEASURED |
| Ultra | above recommended (opt-in, never auto) | 1080p 60 fps | ≤ 17 ms | ≤ 20 ms | — | WORKING_VALUE, UNMEASURED |
VRAM column = budget ≈ 85–90 % of the class card memory (headroom for the driver / OS), not a measurement.

## Fence mesh coverage shader (ADR 0239, B-082) - ESTIMATED, not measured

`Kamion/World FenceMesh` replaces URP Lit on `fence_*_mesh`: about +20 ALU per fragment net (UV derivatives, `fwidth`, screen
noise, 3-level quantisation; URP `AlphaClip` removed), no extra texture sample, same triangles / textures / forward draw calls.
The mesh no longer draws into the shadow map (15.7 km of panel fence in region C). Forward overdraw is unchanged (2 layers:
doubled geometry + Cull Off - follow-up O-4 in the ADR would halve it). To measure on the A16 after reimport:
`pwsh scripts/device-metrics.ps1 -Launch -DurationSeconds 90 -Serial RFGL34SJYDZ` on route C Low against the last main run.

## GPU A/B procedure on the A16 (ADR 0241, backlog B-113) — NOT MEASURED YET
Open gap: A16 Low, 30 FPS cap, APK `77cfd94bf8`: GPU p95 34.3–34.5 ms against the 33.3 ms frame (HANDOVER s20). Candidate
levers and their expected gains (ESTIMATED / UNVERIFIED, with sources) are data in `tools/perf/gpu-ab-variants.json`; none of
them is a default. One session = same APK, launch-argument variants, ≥ 3 repeats, battery < 36 °C before each run, keyguard
checks: `pwsh scripts/gpu-ab-a16.ps1 -Apk <apk> [-Mode Camera -Uncapped | -Segments A,B -Fps 30]` →
`artifacts/gpu-ab/<ts>/REPORT.md` (`uv run --project tools/perf python -m perfgate.gpuab report <dir>`). Write the measured
table here once the leader has run it; a tier value changes only after that table, the visual review and (for visible
changes: render scale, LOD bias, far clip) the owner's decision.
