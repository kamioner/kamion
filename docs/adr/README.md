# Indeks ADR

Automatycznie generowany przez `tools/docs/adr_index.py` — nie edytuj ręcznie.
Uruchom `uv run --no-project python tools/docs/adr_index.py` z katalogu głównego repo.
Opcja `--check` sprawdza aktualność indeksu i wyświetla audyt.

Liczba dokumentów ADR: **946**. Zakres numerów: **0001–0968**. Szkice bez numeru: **15**.
Brakujące rodziny numerów w zakresie: **38**. Powtórzone numery: **brak**.
Rodziny z dokumentami tylko z sufiksem (0): **brak**.
Kolumna Status przytacza deklaracje z dokumentów źródłowych.

| Numer | Tytuł | Status | Data | Link |
|---|---|---|---|---|
| 0001 | Engine: Unity 6.3 LTS + URP | Accepted (owner decision D1), 2026-11-09 | 2026-11-09 | [0001-engine-unity-6.3-urp.md](0001-engine-unity-6.3-urp.md) |
| 0002 | Map data sources: OSM + GUGiK only | Accepted (D4, D11, CLAUDE.md rule 8), 2026-11-09 | 2026-11-09 | [0002-data-sources-no-google.md](0002-data-sources-no-google.md) |
| 0003 | Scale, coordinates, floating origin | Accepted, 2026-11-09 | 2026-11-09 | [0003-scale-and-floating-origin.md](0003-scale-and-floating-origin.md) |
| 0004 | Vehicle physics architecture | Accepted, 2026-11-09 | 2026-11-09 | [0004-physics-architecture.md](0004-physics-architecture.md) |
| 0005 | Art direction: photographic realism, anti-slop | Accepted (D12), 2026-11-09 | 2026-11-09 | [0005-art-direction-anti-slop.md](0005-art-direction-anti-slop.md) |
| 0006 | Graphics API, Android targets and quality tiers | Accepted (build-qa, Stage 0), 2026-11-09 | 2026-11-09 | [0006-graphics-api-and-android-targets.md](0006-graphics-api-and-android-targets.md) |
| 0007 | Engine audio: offline synthesis into seamless loops, runtime crossfade | Accepted (proposed by audio agent), 2026-11-09 | 2026-11-09 | [0007-audio-offline-synthesis-loops.md](0007-audio-offline-synthesis-loops.md) |
| 0008 | Vehicle Unity adapter, input layer and driving lab | Accepted (Stage 1 integration), 2026-11-09 | 2026-11-09 | [0008-vehicle-unity-adapter-and-driving-lab.md](0008-vehicle-unity-adapter-and-driving-lab.md) |
| 0009 | Tractor + semi-trailer in Unity, extra vehicle cameras, vehicle audio import | Accepted (Stage 2 integration), 2026-11-09 | 2026-11-09 | [0009-combination-adapter-mirrors-vehicle-audio.md](0009-combination-adapter-mirrors-vehicle-audio.md) |
| 0010 | Look development: sky, daylight calibration, exposure, tonemapping, per-tier rendering | Accepted (rendering-perf), 2026-11-09. Supersedes the tier table of ADR 0006 (values now live in `QualityProfile`). | 2026-11-09 | [0010-look-development-sky-exposure-tonemapping.md](0010-look-development-sky-exposure-tonemapping.md) |
| 0011 | World import into Unity: glTFast, generated assets outside git | Accepted (rendering-perf / world import), 2026-11-09. **Import path superseded by ADR 0012** (GLBs are baked directly, not copied into Assets; glTFast stays for future run-time loading). | 2026-11-09 | [0011-world-import-gltfast.md](0011-world-import-gltfast.md) |
| 0012 | World content tiers, mesh compression, terrain band and GPU instancing | Accepted (rendering-perf / world import), 2026-11-09. Extends ADR 0011 (import path) and ADR 0010 (tiers). | 2026-11-09 | [0012-world-content-tiers-instancing.md](0012-world-content-tiers-instancing.md) |
| 0013 | Foliage shader for Low/Medium and MSAA 2× on Medium | Accepted (rendering-perf), 2026-11-09. Extends ADR 0010 (tiers) and ADR 0012 (instanced vegetation). | 2026-11-09 | [0013-foliage-shader-and-medium-msaa.md](0013-foliage-shader-and-medium-msaa.md) |
| 0014 | dims.json is the single source of truth for shared model/physics dimensions | accepted (2026-11-09) | 2026-11-09 | [0014-model-physics-dimension-sync.md](0014-model-physics-dimension-sync.md) |
| 0015 | Forest HLOD cells and LOD1 far facades (world v3.1) | Accepted (world-builder; Unity part rendering-perf), 2026-11-09. Extends ADR 0012 (tiers, instancing). Needs the importer / shader | 2026-11-09 | [0015-world-forest-hlod-far-facades.md](0015-world-forest-hlod-far-facades.md) |
| 0016 | Phone tone curve and sun-elevation exposure table (D23 v2) | Accepted (rendering-perf), 2026-11-09. Supersedes the tonemapping and exposure parts of ADR 0010 and the D23 v1 | 2026-11-09 | [0016-phone-tone-curve-exposure-table.md](0016-phone-tone-curve-exposure-table.md) |
| 0017 | Audio: every layer prerendered in an exterior and a cabin perspective | Accepted (proposed by audio agent), 2026-11-09 | 2026-11-09 | [0017-audio-cab-exterior-prerendered-pairs.md](0017-audio-cab-exterior-prerendered-pairs.md) |
| 0018 | niweleta z lokalnymi ograniczeniami i test korytarza trasy | przyjęta (2026-11-09). Kontekst: blokada trasy `route_start` na s = 571 m w r4 (DEVICE-RUN-2026-11-09, sekcja r4). | 2026-11-09 | [0018-road-profile-local-constraints-and-route-corridor.md](0018-road-profile-local-constraints-and-route-corridor.md) |
| 0019 | Combination length 16.50 m and cargo bay synced to the trailer model | accepted (2026-11-09). Extends ADR 0014 (dims.json is the single source). | 2026-11-09 | [0019-combination-length-and-cargo-bay-sync.md](0019-combination-length-and-cargo-bay-sync.md) |
| 0020 | Cab screens: own command-buffer canvas into render textures, map data baked offline | Accepted (merged to main 2026-11-09, `753dbcce1`; status updated 2026-11-16); originally: Proposed (gameplay-ui agent), 2026-11-09 | 2026-11-09 | [0020-cab-screens-command-buffer-canvas.md](0020-cab-screens-command-buffer-canvas.md) |
| 0021 | Vehicle look: clear coat, own reflection capture, contact shadows, cab local shadow lift | Accepted (rendering-perf), 2026-11-09. Review: `docs/reports/visual/REVIEW-2026-11-09-r3.md` E1–E3, | 2026-11-09 | [0021-vehicle-look-clear-coat-capture-contact-shadow-cab-lift.md](0021-vehicle-look-clear-coat-capture-contact-shadow-cab-lift.md) |
| 0022 | World PBR texture sets in Unity, power-line ribbons, marking overlaps (world v3.3) | Accepted (world-builder), 2026-11-09. Extends ADR 0012 (tiers), ADR 0015 (far facades), ADR 0018 (overlaps). | 2026-11-09 | [0022-world-pbr-materials-wires-overlaps.md](0022-world-pbr-materials-wires-overlaps.md) |
| 0023 | Lit multi-view impostors, lit HLOD edge walls, forest understorey; signs from OSM and roundabout signing (world v3.4) | Accepted (world-builder), 2026-11-09. Extends ADR 0012 (instancing), ADR 0013 (Kamion/Vegetation), ADR 0015 | 2026-11-09 | [0023-forest-lit-impostors-and-route-signs.md](0023-forest-lit-impostors-and-route-signs.md) |
| 0024 | AMT: no down-shift while the truck is still pulling, no governor up-shift into a gear that cannot hold speed | accepted (2026-11-10). Touches `AmtController.AutoDrive` only; no gearbox data changed. | 2026-11-10 | [0024-amt-downshift-hold-while-pulling.md](0024-amt-downshift-hold-while-pulling.md) |
| 0025 | World APK size: half-size PBR MaskMap/Var on Android, compact instance TRS | Accepted (rendering-perf), 2026-11-10. Extends ADR 0012 (content tiers, instancing), ADR 0022 (world PBR). | 2026-11-10 | [0025-world-apk-size-masks-and-compact-instances.md](0025-world-apk-size-masks-and-compact-instances.md) |
| 0029 | Cab-view exposure lift (cab metering, neutral shadow lift, exterior enclosure) | Accepted (rendering-perf), 2026-11-10. Extends ADR 0021 §4. Review: `REVIEW-2026-11-09-r4.md` L1/L2, | 2026-11-10 | [0029-cab-view-exposure-lift.md](0029-cab-view-exposure-lift.md) |
| 0033 | Battered grass / yard skirts, QA "vertical terrain wall > 0.15 m", worn marking paint (world v3.5) | Accepted (world-builder), 2026-11-10. Extends ADR 0022 §5 (terrain under grass strips). Road cross-section | 2026-11-10 | [0033-battered-ground-skirts-terrain-wall-qa.md](0033-battered-ground-skirts-terrain-wall-qa.md) |
| 0038 | Coated paint base lobe, orange peel, procedural road grime | Accepted (rendering-perf), 2026-11-10. Review: `docs/reports/visual/REVIEW-2026-11-09-r4.md` E1 (paint like | 2026-11-10 | [0038-coated-paint-base-lobe-and-procedural-road-grime.md](0038-coated-paint-base-lobe-and-procedural-road-grime.md) |
| 0039 | truck wheel LODs reduced by lathe column/ring, not by edge collapse | accepted (re-exported) · 2026-11-10 · rendering-perf | 2026-11-10 | [0039-truck-wheel-lod-lathe-reduction.md](0039-truck-wheel-lod-lathe-reduction.md) |
| 0041 | World life: parked cars from every car park, third prop LOD, noise-barrier cassettes | accepted (world-builder, 2026-11-10) | 2026-11-10 | [0041-world-life-parked-cars-noise-cassettes.md](0041-world-life-parked-cars-noise-cassettes.md) |
| 0042 | Every mirror renders a texture under one shared per-frame budget; grass bare-soil de-tiling | accepted (2026-11-10). Answers review r5 C5 (blank wide-angle mirror) and W-N3 ("odra" on grass). | 2026-11-10 | [0042-all-mirrors-render-textures-shared-budget-grass-detile.md](0042-all-mirrors-render-textures-shared-budget-grass-detile.md) |
| 0043 | Low-sun anti-solar sky: Hillaire multiple scattering, acceptance criterion, WB adaptation A/B | Accepted in part (rendering-perf), 2026-11-10. Review: `REVIEW-2026-11-10-r5.md` L2-r5. Extends ADR 0010 (sky | 2026-11-10 | [0043-low-sun-anti-solar-sky-multiple-scattering.md](0043-low-sun-anti-solar-sky-multiple-scattering.md) |
| 0044 | Cab interior legibility at phone resolution (shader side) | Accepted (merged to main 2026-11-10, `4b012bff2`; status updated 2026-11-16); originally: Proposed (truck-artist), 2026-11-10. Needs visual-critic review and an A16 run. Extends the A6 shader contract | 2026-11-10 | [0044-cab-interior-phone-legibility-shader.md](0044-cab-interior-phone-legibility-shader.md) |
| 0045 | Cab glazing: inside face at import, own LOD group with LOD0 near on every tier | accepted (2026-11-10) | 2026-11-10 | [0045-cab-glass-inside-face-and-own-lod-group.md](0045-cab-glass-inside-face-and-own-lod-group.md) |
| 0046 | High tier headroom for 60 FPS (gate 3, Galaxy S24+) | Accepted (merged to main 2026-11-10, `7612b1b0f`; status updated 2026-11-16); originally: proposed (rendering-perf), 2026-11-10. Phone verification UNVERIFIED (no phone used; S24+ is the owner's phone). | 2026-11-10 | [0046-high-tier-gate3-60fps-headroom.md](0046-high-tier-gate3-60fps-headroom.md) |
| 0047 | TRAKT modern front (`modern` cab variant), 1.5° front rake, honest front overhang | accepted (2026-11-10, owner decisions D28 / D29) | 2026-11-10 | [0047-trakt-modern-front-rake-1-5.md](0047-trakt-modern-front-rake-1-5.md) |
| 0048 | One glass layer per tier: body glass faces that duplicate the glazing are stripped, lamp lenses stay | accepted (2026-11-10) | 2026-11-10 | [0048-single-glass-layer.md](0048-single-glass-layer.md) |
| 0049 | Review r6 streetscape: worn road paint over the real asphalt, Bieżeństwa plantings, clear noise screens, dock scrub shapes, poles on the terrain collider | accepted (2026-11-10) | 2026-11-10 | [0049-streetscape-r6-paint-plantings-glass.md](0049-streetscape-r6-paint-plantings-glass.md) |
| 0050 | Contact shadow / ambient occlusion under parked vehicles (instanced) | accepted (2026-11-10) | 2026-11-10 | [0050-parked-vehicle-contact-shadow.md](0050-parked-vehicle-contact-shadow.md) |
| 0051 | visual-qa: known Unity D3D12 pipeline-cache crash on shutdown is detected explicitly, not ignored | accepted (2026-11-10) | 2026-11-10 | [0051-visual-qa-d3d12-shutdown-crash.md](0051-visual-qa-d3d12-shutdown-crash.md) |
| 0052 | kamera kabiny na punkcie oczu kierowcy (H-point + 0,635 m), ruch głowy w granicach szyi | przyjęty (2026-11-10). Źródło zadania: HANDOVER "Następne kroki" pkt 7. | 2026-11-10 | [0052-driver-seat-camera.md](0052-driver-seat-camera.md) |
| 0056 | odbicie otoczenia ciężarówki działa naprawdę i na każdym tierze (r7, D30/D31) | przyjęty (rendering-perf), 2026-11-10. Źródło: `docs/11` D30, D31; `docs/reports/visual/REVIEW-2026-11-10-r7.md` | 2026-11-10 | [0056-vehicle-reflection-capture-all-tiers.md](0056-vehicle-reflection-capture-all-tiers.md) |
| 0058 | kierownica w kabinie jako ciężkie koło obracane rękami (limit prędkości rąk, przełożenie zależne od prędkości) | przyjęty (2026-11-10). Źródło: test właściciela na S24+ (f6abb8b): „kierownica powinna płynnie, delikatnie | 2026-11-10 | [0058-steering-column-hand-model.md](0058-steering-column-hand-model.md) |
| 0059 | szyby TRAKT — film wycieraczek od zewnętrznej strony, szyba drzwi we własnej przestrzeni, dalsza szyba z zewnątrz (r7 N-16, N-3, N-8, D31) | przyjęty (rendering-perf), 2026-11-10. Źródło: `docs/reports/visual/REVIEW-2026-11-10-r7.md` §10–§14 (pkt 4 i 8), | 2026-11-10 | [0059-truck-glass-film-door-space-see-through.md](0059-truck-glass-film-door-space-see-through.md) |
| 0060 | Dark accents of the world (sky occlusion, ground grime, dark noise cassettes), clipped berberis band, grass chroma (D38), stones in the Bieżeństwa ring centre | accepted (2026-11-10); N-2 target not met, see Evidence | 2026-11-10 | [0060-dark-accents-berberis-band-grass-chroma.md](0060-dark-accents-berberis-band-grass-chroma.md) |
| 0061 | TRAKT front r8: welded letters, flat wipers, atlas packing that really packs, LOD2 louvres | accepted for the geometry / atlas part (truck-artist, 2026-11-10); **the low-sun grille criterion is not met** | 2026-11-10 | [0061-trakt-front-r8-letters-wipers-atlas-packing.md](0061-trakt-front-r8-letters-wipers-atlas-packing.md) |
| 0062 | High render-scale floor 0.70 + FSR 1.0, frame-pacing fallback; dusk = civil twilight with lamp pools | Accepted (merged to main 2026-11-10, `c0a03d08d`; status updated 2026-11-16); originally: proposed (rendering-perf), 2026-11-10. Owner decision D36 (docs/11). Phone verification UNVERIFIED (no phone used | 2026-11-10 | [0062-high-scale-floor-fsr-pacing-dusk-lamps.md](0062-high-scale-floor-fsr-pacing-dusk-lamps.md) |
| 0063 | CC0 surface scans as the base of the world materials (D40) | Accepted (merged to main 2026-11-10, `6382fc104`; status updated 2026-11-16); originally: Proposed (world-builder, 2026-11-10), for the lead to integrate. Changes ADR 0010 (no external textures) per owner | 2026-11-10 | [0063-cc0-scan-materials.md](0063-cc0-scan-materials.md) |
| 0064 | Baked ground sky visibility + far ground sun shadows (instead of lightmaps / APV) | Accepted (merged to main 2026-11-10, `0e45111f3`; status updated 2026-11-16); originally: proposed (rendering-perf), 2026-11-10. Phone verification **UNVERIFIED** (no phone used: PHONE_RUN lock / lead). | 2026-11-10 | [0064-baked-ground-sky-visibility-far-shadows.md](0064-baked-ground-sky-visibility-far-shadows.md) |
| 0065 | Mapillary jako źródło referencji ulicznych | przyjęty (geo-worldgen), 2026-11-10. Źródło: `docs/11` D41, D42. Uzupełnia ADR 0002 (źródła danych, zakaz Google). | 2026-11-10 | [0065-mapillary-street-level-references.md](0065-mapillary-street-level-references.md) |
| 0066 | Otwarte źródła referencji (D43) | przyjęty (geo-worldgen), 2026-11-10. Źródło: `docs/11` D43 (zmiana D41: właściciel nie robi zdjęć). Uzupełnia ADR 0002 (zakaz Google) i ADR 0065 (Mapillary). | 2026-11-10 | [0066-otwarte-zrodla-referencji.md](0066-otwarte-zrodla-referencji.md) |
| 0067 | Wiadukt nad Rondem Pamięci Bieżeństwa jako hero asset (override `hero_bridge`) | przyjęty (world-builder / obiekt charakterystyczny), 2026-11-10. Źródło: `docs/reports/visual/REFS-MAPILLARY-FINDINGS-2026-11-10.md` | 2026-11-10 | [0067-hero-viaduct-biezenstwa.md](0067-hero-viaduct-biezenstwa.md) |
| 0068 | Fixed-pass cost: cheaper mirror renders, pass telemetry and on-device A/B | Accepted (merged to main 2026-11-10, `1ff9fb59a`; status updated 2026-11-16); originally: proposed (rendering-perf), 2026-11-10. Phone verification UNVERIFIED (no adb used by this agent; the A/B is the | 2026-11-10 | [0068-mirror-capture-shadow-pass-cost.md](0068-mirror-capture-shadow-pass-cost.md) |
| 0069 | Wyposażenie drogi wg referencji Mapillary (ekrany, bramownice, sygnalizacja, drzewa w kępach) | przyjęty (world-builder, street-r9 r9e), 2026-11-10. Źródło: `docs/reports/visual/REFS-MAPILLARY-FINDINGS-2026-11-10.md` | 2026-11-10 | [0069-road-furniture-after-mapillary.md](0069-road-furniture-after-mapillary.md) |
| 0070 | Straż pożarna JRG nr 2 przy Andersa jako obiekt hero (override `hero_building`) | przyjęty (world-builder / artysta obiektów świata), 2026-11-10. Wzorzec: ADR 0067 (hero wiadukt, override | 2026-11-10 | [0070-hero-fire-station.md](0070-hero-fire-station.md) |
| 0071 | Hero depot hall: Kwadrat Park (player base) as an authored Blender asset | accepted (merged 2026-11-10); r11 fixes after the visual-critic review (below) proposed 2026-11-11, second review pending (leader) | 2026-11-10 | [0071-hero-kwadrat-park.md](0071-hero-kwadrat-park.md) |
| 0072 | TRAKT at low sun r9: D23 toe outside the cab on Low, gloss-trim term debug, glass / roof / mirror status | accepted for the toe change (rendering-perf, 2026-11-10); the "0 dark clusters" criterion is **not met on either | 2026-11-10 | [0072-truck-lowsun-shading-r9.md](0072-truck-lowsun-shading-r9.md) |
| 0073 | Zaparkowane auta r9 — sylwetki zamiast „mydelniczek” | przyjęty (scalony do main 2026-11-10, `fd0e25388`; status zaktualizowany 2026-11-16); pierwotnie: proposed (truck-artist, 2026-11-10); ocena wizualna należy do `visual-critic` | 2026-11-10 | [0073-cars-r9-silhouettes.md](0073-cars-r9-silhouettes.md) |
| 0074 | Spójność nawierzchni — oznakowanie, pasy, wysepki i słupy sprawdzane na wygenerowanej geometrii | przyjęty (world-builder, roadgeo r9), 2026-11-10. Zgłoszenie właściciela P0 | 2026-11-10 | [0074-road-surface-consistency.md](0074-road-surface-consistency.md) |
| 0075 | Obiektywna miara zgodności dróg z OSM i ortofoto (fidelity) | przyjęty (geo-worldgen), 2026-11-10. Powiązane: ADR 0074 (spójność nawierzchni, naprawy generatora), ADR 0066 | 2026-11-10 | [0075-road-fidelity-osm-ortho.md](0075-road-fidelity-osm-ortho.md) |
| 0076 | Korytarz trasy P0 — krawężniki i słupy na jezdni, włączenia łącznic na osiach OSM | przyjęty (world-builder, roads-p0-r10), 2026-11-11. Zgłoszenia właściciela P0 z filmu 2026-11-10 | 2026-11-11 | [0076-route-corridor-kerbs-poles.md](0076-route-corridor-kerbs-poles.md) |
| 0077 | Wysepki tylko tam, gdzie pokazują je OSM lub ortofoto; reszta szczelin między jezdniami to nawierzchnia | przyjęty (world-builder, islands-r10), 2026-11-10. Powiązane: ADR 0074 (spójność nawierzchni), ADR 0075 | 2026-11-10 | [0077-junction-islands-from-osm.md](0077-junction-islands-from-osm.md) |
| 0078 | Zaparkowane auta r10 — lampy pod kloszem, lakier dwuwarstwowy, sylwetka LOD2, brud | przyjęty (scalony do main 2026-11-11, `2ab23b251`; status zaktualizowany 2026-11-16); pierwotnie: proposed (truck-artist, 2026-11-10); ocena wizualna należy do `visual-critic` | 2026-11-11 | [0078-cars-r10-lamps-paint-lod2.md](0078-cars-r10-lamps-paint-lod2.md) |
| 0079 | Adaptive HUD layout for 1:1 … 21:9 screens and foldables | Accepted (merged to main 2026-11-10, `ba74b1e47`; status updated 2026-11-16); originally: proposed (gameplay-ui), 2026-11-10. Phone verification UNVERIFIED (no adb used by this agent; the owner's | 2026-11-10 | [0079-adaptive-hud-layout.md](0079-adaptive-hud-layout.md) |
| 0080 | Oświetlenie i atmosfera świata r10 — pokład chmur, mgiełka przy ziemi, overcast kierunkowy, krzywa kontrastu do decyzji właściciela | przyjęty — **decyzja właściciela 2026-11-10: wariant 3 „głęboki” dla overcast** (toe 0,9 / p 0,4 / pivot 0,6, | 2026-11-10 | [0080-lighting-atmosphere-r10.md](0080-lighting-atmosphere-r10.md) |
| 0081 | Zabudowa r10 — atlasy fasad (LOD0), rzędy kondygnacji (LOD1), prefabrykowany płot betonowy | przyjęty (scalony do main 2026-11-11, `24964e954`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `worktree-agent-ac404823e7d8b56e7`), 2026-11-10. Uzupełnia ADR 0012/0015 (LOD1 | 2026-11-11 | [0081-buildings-r10-facade-atlases.md](0081-buildings-r10-facade-atlases.md) |
| 0082 | ogranicznik prędkości na zjeździe, krawędź regionu (zamknięcia dróg, teren do horyzontu, powrót na drogę) i kamera kabiny w kabinie | przyjęty (2026-11-10). Źródło: nagranie właściciela z Galaxy Z Fold, 127 s, trasa Kwadrat Park → Rondo | 2026-11-10 | [0082-speed-limiter-world-edge.md](0082-speed-limiter-world-edge.md) |
| 0083 | TRAKT exterior + curtainsider r10: side skirts, under-floor equipment, curtain livery band, roof sheet, rear lamps | Accepted (merged to main 2026-11-10, `68e53354f`; status updated 2026-11-16); originally: proposed (truck-artist, 2026-11-10). `visual-critic`: **conditional PASS** | 2026-11-10 | [0083-truck-exterior-r10.md](0083-truck-exterior-r10.md) |
| 0084 | Optional reviewed Fab Megascans world details | implemented and exercised through four visual rounds on `gpt-megascans`; | — | [0084-megascans-import.md](0084-megascans-import.md) |
| 0085 | Far-field backdrop beyond the 2 × 2 km region tile (real GIS ring, radial foreshortening, 4-sector batching) | Accepted (worldgen / rendering-perf), 2026-11-11. Extends ADR 0082 (`WorldEdgeBuilder`). | 2026-11-11 | [0085-far-field-backdrop.md](0085-far-field-backdrop.md) |
| 0086 | one linear WorldPBR tint contract and measured local recalibration | Accepted (merged to main 2026-11-11, `0e73211ad`; status updated 2026-11-16); originally: implemented on gpt-tint-gamma, 2026-11-11; independent root review PASS for this scope. | 2026-11-11 | [0086-world-pbr-tint-gamma.md](0086-world-pbr-tint-gamma.md) |
| 0087 | TRAKT cab paint, glazing and finite HDR lamp state | implemented and validated as a bounded result,2026-11-11. PARTIAL OWNER QUALITY: appearance thresholds remain FAIL. Root retained the implementation after independent102-frame review; this is not blanket appearance or Android/GPU-performance clearance. | 2026-11-11 | [0087-truck-cab-paint-glass-lights.md](0087-truck-cab-paint-glass-lights.md) |
| 0088 | Roślinność r2 | przyjęty (scalony do main 2026-11-11, `6b8f9123c`; status zaktualizowany 2026-11-16); pierwotnie: implemented in gpt-vegetation-r2; scoped independent PASS, GIS364/2xfail, EditMode218/218; no main merge by GPT. | 2026-11-11 | [0088-vegetation-r2.md](0088-vegetation-r2.md) |
| 0089 | parked-car paint, wheels, deposition and plate variation | bounded R4 repair selected after independent ROOT/E visual review; dust realism PARTIAL. Historical R3 visual acceptance is withdrawn, not a calibration reference. | — | [0089-car-paint-vertical-reflections.md](0089-car-paint-vertical-reflections.md) |
| 0091 | Zabudowa r3 — dachy domów nad prawdziwym obrysem, balkony przy trasie, jaśniejszy tynk, spokojniejsza cegła | przyjęty (scalony do main 2026-11-11, `9f9a34c50`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `worktree-buildings-r11`, z main `d205d4a`), 2026-11-11. Kontynuacja ADR 0081; | 2026-11-11 | [0091-buildings-r3-roofs-balconies.md](0091-buildings-r3-roofs-balconies.md) |
| 0092 | Kwadrat Park r12 — plandeka, zamknięcie bramy, moduł płyty na ścianie hali | przyjęty (scalony do main 2026-11-11, `8cbc92640`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `worktree-kwadrat-r12`), 2026-11-11. Kontynuacja ADR 0071 (r10, r11); odpowiedź | 2026-11-11 | [0092-kwadrat-park-r12.md](0092-kwadrat-park-r12.md) |
| 0093 | Geometria i oznakowanie węzłów z OSM / ortofoto — linie przez łaty, P-21 tylko z odrysowanych wielokątów | przyjęty (world-builder, junctions-r1), 2026-11-11. Wynika z recenzji `docs/reports/visual/REVIEW-2026-11-11-s9-0076.md` | 2026-11-11 | [0093-junction-geometry-markings.md](0093-junction-geometry-markings.md) |
| 0094 | Zabudowa r4 — balkony jako płyta z balustradą, jednolity tynk, jasna podbitka, daszek pod okapem | przyjęty (scalony do main 2026-11-11, `aac557492`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `worktree-buildings-r12`, z main `fa83f577`), 2026-11-11. Kontynuacja ADR 0091; | 2026-11-11 | [0094-buildings-r4.md](0094-buildings-r4.md) |
| 0095 | Węzły r2 — szerokość i liczba pasów z ortofoto, farba autorska, linia trasy na rondach | przyjęty (world-builder, junctions-r2), 2026-11-11. Wynika z `docs/reports/visual/REVIEW-2026-11-11-s9-0092-0093.md` | 2026-11-11 | [0095-junctions-r2-lane-widths.md](0095-junctions-r2-lane-widths.md) |
| 0096 | Determinizm generatora świata — wynik nie może zależeć od PYTHONHASHSEED | przyjęty (geo-worldgen, determinism), 2026-11-11. Wynika z `artifacts/integration-s9/REPORT.md` („Inne ustalenia”): | 2026-11-11 | [0096-worldgen-determinism.md](0096-worldgen-determinism.md) |
| 0097 | Zabudowa r5 — dachy wielopołaciowe z koszami, jeden typ balustrady na budynek, zacieki pod parapetami, balkony na obu stronach, paleta domów wg sąsiadów | przyjęty (scalony do main 2026-11-11, `7c094c3f6`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `buildings-r5`, z main `0e73211a`), 2026-11-11. Kontynuacja ADR 0094; odpowiedź | 2026-11-11 | [0097-buildings-r5.md](0097-buildings-r5.md) |
| 0098 | 0098 — światło i post-process r12 | przyjęty (scalony do main 2026-11-11, `bfdde95f5`; status zaktualizowany 2026-11-16); pierwotnie: wdrożone w `gpt-light-r12`, niezależny przegląd PASS; bez merge na main. | 2026-11-11 | [0098-light-post-r12.md](0098-light-post-r12.md) |
| 0099 | road wear contracts and bounded streetscape decals | ⚠ brak statusu | 2026-11-11 | [0099-road-surface-wear.md](0099-road-surface-wear.md) |
| 0100 | Węzły r3 — P-21 jako analityczne czworokąty, nawierzchnie autorskie, oznakowanie Putry N / MA-010 / rozdział wsch. | przyjęty (world-builder, junctions-r3), 2026-11-11. Wynika z `docs/reports/visual/REVIEW-2026-11-11-s10-0095.md` | 2026-11-11 | [0100-junctions-r3.md](0100-junctions-r3.md) |
| 0101 | Kalibracja pigmentów r2 po kontrakcie `_Tint` (0086) — metoda stosunkowa na ≥ 2 kamerach | przyjęty (scalony do main 2026-11-11, `4c63f4c4c`; status zaktualizowany 2026-11-16); pierwotnie: zaimplementowane na gałęzi `tint-r2` (rendering-perf), 2026-11-11. Do recenzji visual-critic. Kontrakt ADR 0086 | 2026-11-11 | [0101-tint-calibration-r2.md](0101-tint-calibration-r2.md) |
| 0102 | Meble uliczne r1, wynik rundy 2 | przyjęty (scalony do main 2026-11-11, `85e19ebf8`; status zaktualizowany 2026-11-16); pierwotnie: gotowe do recenzji i integracji przez lidera. Data: 2026-11-11. | 2026-11-11 | [0102-street-furniture-r1.md](0102-street-furniture-r1.md) |
| 0103 | georeferenced photo \| render evidence for gate 3 | tooling and 160 comparison sheets delivered; **gate 3 NOT accepted**. | — | [0103-gate3-side-by-side.md](0103-gate3-side-by-side.md) |
| 0104 | Cab r1: interior audit and mirror presentation | Accepted (merged to main 2026-11-11, `1c894f25d`; status updated 2026-11-16); originally: implemented; editor validation, independent review and device gate are distinct. Stream K only, base main `9e6e9fde`. | 2026-11-11 | [0104-cab-interior-mirrors-r1.md](0104-cab-interior-mirrors-r1.md) |
| 0105 | DK8 / Rondo Putry: konstrukcja pod pomostem | przyjęty (scalony do main 2026-11-11, `68ca9fd86`; status zaktualizowany 2026-11-16); pierwotnie: gotowe do niezależnej recenzji lidera; testy i budżet edytora spełnione. 2026-11-11. | 2026-11-11 | [0105-dk8-putry-underdeck.md](0105-dk8-putry-underdeck.md) |
| 0106 | Wydajność Low/Medium na A16 r1 — rozkład GPU klatki, szybka ścieżka szyby kabiny | przyjęty (scalony do main 2026-11-11, `1791a0ed8`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, gałąź `perf-low-r1`, z main `7c094c3f` po 0097), 2026-11-11. | 2026-11-11 | [0106-perf-low-a16-r1.md](0106-perf-low-a16-r1.md) |
| 0107 | Zabudowa r6 + działki domów — spody balkonów, ślady spod parapetów, MultiRoof bez daszków i szczelin, ogrodzone działki z instancji | przyjęty (scalony do main 2026-11-11, `615d7e6e7`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `buildings-r6`, z main `ff400569`), 2026-11-11. Kontynuacja ADR 0097; odpowiedź | 2026-11-11 | [0107-buildings-r6-plots.md](0107-buildings-r6-plots.md) |
| 0108 | światło, niebo, ekspozycja i post | ⚠ brak statusu | — | [0108-light-sky-exposure-post.md](0108-light-sky-exposure-post.md) |
| 0109 | Roślinność w cyklu 24 h | ograniczona korekta edytorowa B oceniona PASS przez niezależnego krytyka. Ogólny realizm pozostaje FAIL. Wydajność i bramka telefonu pozostają UNVERIFIED. | — | [0109-vegetation-24h.md](0109-vegetation-24h.md) |
| 0110 | Węzły r4 + bariery — trawa za krawężnikiem, barieroporęcz na pomostach, bariery przy wiaduktach, rozdział wsch. geometrią | przyjęty (world-builder, gałąź `junctions-r4`), 2026-11-11. Wynika z `docs/reports/visual/REVIEW-2026-11-11-s10-0100.md` | 2026-11-11 | [0110-junctions-r4-barriers.md](0110-junctions-r4-barriers.md) |
| 0111 | dowody porównań zdjęcie \| render bramki 3 | ⚠ brak statusu | — | [0111-sbs-evidence-confidence.md](0111-sbs-evidence-confidence.md) |
| 0112 | Kabina: lusterka i wnętrze | r1 zakończona w zakresie K1–K3, bez zgłoszenia przejścia bramki wizualnej. K4–K6 przechodzą do rundy materiałów r2. Gałąź `gpt-cab-r1`, baza `main` `4c9905b1`. | — | [0112-cab-mirrors-interior.md](0112-cab-mirrors-interior.md) |
| 0113 | Wydajność Low na A16 r2 — szybka ścieżka lasu, prewarm PSO (GraphicsStateCollection) | przyjęty (scalony do main 2026-11-11, `33e800737`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, gałąź `perf-low-r2`, z main `1791a0ed` po 0106), 2026-11-11. | 2026-11-11 | [0113-perf-low-a16-r2.md](0113-perf-low-a16-r2.md) |
| 0114 | Zabudowa r7 — działki „wąsko i dobrze”: geometria chunka w jednym materiale, płoty wg typologii, zjazd z obniżonym krawężnikiem, trawnik, zacieki od końców parapetu | przyjęty (scalony do main 2026-11-11, `3540bbdf7`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `buildings-r7`, z main `dd45e00c`), 2026-11-11. Kontynuacja ADR 0107; odpowiedź na | 2026-11-11 | [0114-buildings-r7-plots.md](0114-buildings-r7-plots.md) |
| 0115 | 0115 — Zewnętrze TRAKT-a i naczepy | runda zakończona z ograniczonymi poprawkami technicznymi; cel wyglądu lakieru i szyby pozostaje otwarty. Start 11 listopada 2026, 21:31 CET. Gałąź `gpt-truck-r1`. | — | [0115-truck-exterior.md](0115-truck-exterior.md) |
| 0116 | Remiza JRG2, zgodność z fotografią 7197 | ⚠ brak statusu | — | [0116-landmarks-remiza.md](0116-landmarks-remiza.md) |
| 0117 | Węzły r5 — bariery: profil W, słupki C z przekładką, ocynk zmatowiały, kapa pomostu Bieżeństwa 1,0 m, łączenie biegów | przyjęty (world-builder, gałąź `junctions-r5`), 2026-11-11. Wynika z `docs/reports/visual/REVIEW-2026-11-11-s10-0110.md` | 2026-11-11 | [0117-junctions-r5-barriers.md](0117-junctions-r5-barriers.md) |
| 0118 | Materiał nawierzchni | zakończona, ocena wizualna warunkowa, bez pełnego PASS; koszt GPU A16 UNVERIFIED. | — | [0118-asphalt-material.md](0118-asphalt-material.md) |
| 0119 | DK8 przy Putry, powierzchnie i geometria pod pomostem | ⚠ brak statusu | — | [0119-landmarks-wiadukt-dk8.md](0119-landmarks-wiadukt-dk8.md) |
| 0120 | Meble uliczne, sesja 8 | praca w toku, bez zgody na integrację. | 2026-11-11 | [0120-furniture-24h.md](0120-furniture-24h.md) |
| 0121 | Tło i ciągłość horyzontu | ⚠ brak statusu | — | [0121-background-horizon.md](0121-background-horizon.md) |
| 0122 | statyczne pojazdy placowe | life r4 A2 wybrany, PARTIAL; GIS 709 passed, 1 xfailed (953,02 s), EditMode 340/340 passed, 0 skipped, native przywrócone i sprawdzone. Niezależny odbiór należy do lidera. | — | [0122-static-yard-vehicles.md](0122-static-yard-vehicles.md) |
| 0123 | Węzły r6 — bariery: cień poręczy, ocynk jako metal, brudna kapa i krawężnik pomostu, bariera 0,42 m, rzędy filarów z pomiaru, latarnie między pomostami | przyjęty (world-builder, gałąź `junctions-r6`), 2026-11-11. Wynika z `docs/reports/visual/REVIEW-2026-11-11-s10-0117.md` | 2026-11-11 | [0123-junctions-r6-barriers.md](0123-junctions-r6-barriers.md) |
| 0124 | Zabudowa r8 — działki z bliska i ulica mieszkaniowa (brama tylko z dojazdem, pas zjazdu jako wielokąt, strefy drzwi, atlas v2 + shader `PlotKit`, krawężnik 10 cm, przewody, zacieki, lusterka) | propozycja, **runda r1 — jedna iteracja wizualna, przerwana limitem sesji** (world-builder, gałąź `buildings-r8`, z main | — | [0124-buildings-r8.md](0124-buildings-r8.md) |
| 0125 | gate 3 recognisability (G3-B): portal, signs, noise screens, HV line | Accepted (merged to main 2026-11-12, `efe75dc9d`; status updated 2026-11-16); originally: implemented on branch `gate3-signs` (base main `ce3f1a77`, 2026-11-11); not merged. Gate 3 itself is NOT | 2026-11-12 | [0125-gate3-signs-gantries.md](0125-gate3-signs-gantries.md) |
| 0126 | G3-B trade frontage (recognisability): authored facades of the showroom row | Accepted (merged to main 2026-11-12, `543f9be3d`; status updated 2026-11-16); originally: implemented on branch `g3b-frontage` (base main `1d4674ab`, main `76b3fb76` merged in, 2026-11-12); not merged. Gate 3 is NOT re-judged | 2026-11-12 | [0126-g3b-frontage.md](0126-g3b-frontage.md) |
| 0127 | G3-B legibility on Low: lattice portal at distance, HV tower, noise screens | Accepted (merged to main 2026-11-12, `a6cfe38ab`; status updated 2026-11-16); originally: implemented on branch `g3b-lowread` (base main `31e54e00`, 2026-11-12); not merged. Gate 3 is NOT re-judged | 2026-11-12 | [0127-g3b-low-readability.md](0127-g3b-low-readability.md) |
| 0128 | kerbed nose with the crossing landing and D-3 / D-6 at the northern slip of Rondo Bieżeństwa; U-4a on the Andersa island nose | Accepted (merged to main 2026-11-12, `e79c5cc32`; status updated 2026-11-16); originally: implemented on branch `biezenstwa-island` (base `junctions-r6`, merged with `junctions-r6` ac0f01d6 (b7) and `main` d395272d on 2026-11-12, build i3); not merged to main. Gate 3 is NOT | 2026-11-12 | [0128-biezenstwa-island.md](0128-biezenstwa-island.md) |
| 0129 | G3-B trade frontage, round 2 (review of ADR 0126) | Accepted (merged to main 2026-11-12, `b596efe9a`; status updated 2026-11-16); originally: implemented on branch `frontage-r2` (main `f30837474` merged in, 2026-11-12); not merged. Gate 3 is NOT re-judged | 2026-11-12 | [0129-frontage-r2.md](0129-frontage-r2.md) |
| 0130 | SBS G3-B pose calibration: 3281350, 297817, 1801374, 494288 | Accepted (merged to main 2026-11-12, `abf15f9ef`; status updated 2026-11-16); originally: implemented on branch `sbs-poses` (base main `587adc32`, 2026-11-12, s12); not merged. Data only: no world, | 2026-11-12 | [0130-sbs-poses-g3b.md](0130-sbs-poses-g3b.md) |
| 0131 | Render P1 fixes on main (s12): crack sealant, road covers at night, FurnitureSign variants, retro bridge GC | Accepted (merged to main 2026-11-12, `2fbab3657`; status updated 2026-11-16); originally: implemented on branch `render-p1` (base main `587adc32`, 2026-11-12); not merged. | 2026-11-12 | [0131-render-p1.md](0131-render-p1.md) |
| 0132 | Zabudowa r9 — posesje jednorodzinne bliżej zdjęć (drzewa z koron ortofoto, krzewy przy płotach, żywopłot o zaokrąglonym przekroju, drzewka i krzewy jako bryły, artefakty płotu / skrzynki, wiek działek, ramki LOD1) | przyjęty (scalony do main 2026-11-12, `4e76cb328`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (world-builder, gałąź `buildings-r9`, z main `f8b85fa2`), 2026-11-12. Kontynuacja ADR 0124; odpowiedź na | 2026-11-12 | [0132-buildings-r9.md](0132-buildings-r9.md) |
| 0133 | DK8 over Rondo Putry: median double-arm lamp row (authored), deck geometry unchanged | Accepted (merged to main 2026-11-12, `09d0e355a`; status updated 2026-11-16); originally: implemented on branch `putry-deck` (base main `29f5cf85`, 2026-11-12, s12; main merged s13 `3feda88c8`); not merged. A visual-critic | 2026-11-12 | [0133-putry-deck-lamps.md](0133-putry-deck-lamps.md) |
| 0134 | Truck feel after the Fold test: gear-change nod, light-load skip shifts, smooth AMT torque, cab damping | Accepted (merged to main 2026-11-12, `d38c2e847`; status updated 2026-11-16); originally: proposed (2026-11-12, agent truck-feel, session 12). Touches `AmtController`, `Engine` (engine brake during | 2026-11-12 | [0134-truck-feel.md](0134-truck-feel.md) |
| 0135 | kierownica dotykowa „przesuw kciukiem” i orientacja ekranu na składanym telefonie | przyjęty (scalony do main 2026-11-12, `5636fe043`; status zaktualizowany 2026-11-16); pierwotnie: proponowany (2026-11-12, gałąź `steer-fold`). Źródło: test właściciela na Samsungu Galaxy Fold (APK `11db0552`, | 2026-11-12 | [0135-steer-fold.md](0135-steer-fold.md) |
| 0136 | Regresja GPU A16 Low s10 → s12 — rozkład kosztu, ciasne impostory drzew | przyjęty (scalony do main 2026-11-12, `b596efe9a`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, gałąź `a16-perf`, z main `8b0d6ec7`), 2026-11-12; runda 1 scalona, runda 2 (s14) — sekcja „Runda 2”. | 2026-11-12 | [0136-a16-gpu-regression-impostor-trim.md](0136-a16-gpu-regression-impostor-trim.md) |
| 0137 | Silnik z nagrań ElevenLabs obok syntezy (przełącznik w ustawieniach) | przyjęty (scalony do main 2026-11-12, `e37569842`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s12), 2026-11-12. Ocena brzmienia: właściciel (telefon, głośnik i słuchawki). | 2026-11-12 | [0137-elevenlabs-engine-audio.md](0137-elevenlabs-engine-audio.md) |
| 0138 | Partia ElevenLabs REGEN-01: wybór wariantów i wiersz silnika z jednego przejazdu przez obroty | przyjęty (scalony do main 2026-11-12, `b142dd8f5`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s13), 2026-11-12. Ocena brzmienia: właściciel (telefon, głośnik i słuchawki). | 2026-11-12 | [0138-audio-regen01.md](0138-audio-regen01.md) |
| 0139 | G3-B fixes after review s13-0127: clear viaduct screen, portal boards, HV tower, dark screen posts | Accepted (merged to main 2026-11-12, `97996ef6b`; status updated 2026-11-16); originally: implemented on branch `g3b-r2` (main merged in at `9a1961db0`, 2026-11-12); not merged. Gate 3 is NOT re-judged here | 2026-11-12 | [0139-g3b-r2-review-fixes.md](0139-g3b-r2-review-fixes.md) |
| 0140 | SBS poses r2: re-resection against the 14 m Andersa portal, PARTIAL diagnosis, one-command Low pairs | implemented on branch `sbs-poses-r2` (base main `76c88d4f`, merged main `b596efe9`, 2026-11-12, s13); not merged. Data + tool only: | 2026-11-12 | [0140-sbs-poses-r2.md](0140-sbs-poses-r2.md) |
| 0141 | Map edge and background: far skyline beyond the Low far plane, road closures in render groups | Accepted (merged to main 2026-11-12, `ca0bc16e0`; status updated 2026-11-16); originally: implemented on branch `edge-r6c` (base main `76c88d4fd`, main `611f116c9` merged in, 2026-11-12, s13); not merged. | 2026-11-12 | [0141-edge-skyline-closures.md](0141-edge-skyline-closures.md) |
| 0142 | Efekty ElevenLabs (sekcje B–G + REGEN-02), turbo v2, miks kabiny, usunięcie „syreny” | przyjęty (scalony do main 2026-11-12, `b596efe9a`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s13), 2026-11-12. Ocena brzmienia: właściciel (telefon, głośnik i słuchawki). | 2026-11-12 | [0142-audio-fx.md](0142-audio-fx.md) |
| 0143 | SBS poses r3: Putry deck 494288 re-resected, 810896 off the median, 482392 / 320326 (G3-A), 837235 pose vs world | Accepted (merged to main 2026-11-12, `70b67fc7b`; status updated 2026-11-16); originally: implemented on branch `sbs-poses-r3` (base main `9a1961db`, 2026-11-12, s14); not merged. Ready to merge. Data + analysis tools only: | 2026-11-12 | [0143-sbs-poses-r3.md](0143-sbs-poses-r3.md) |
| 0144 | Węzły r7 — jeden system barier na krawędzi pomostu, zakończenia taśm, rzędy filarów z danych, kruszywo i spód pomostu | przyjęty (scalony do main 2026-11-12, `48905cb7d`; status zaktualizowany 2026-11-16); pierwotnie: do review lidera (world-builder, gałąź `junctions-r7`, baza main e79c5cc3 + scalony main 70b67fc7 z ADR 0143 / 0139), 2026-11-12. | 2026-11-12 | [0144-junctions-r7.md](0144-junctions-r7.md) |
| 0145 | Opony w ciasnym skręcie: szuranie (scrub) zamiast pisku, pisk dopiero przy poślizgu | przyjęty (scalony do main 2026-11-12, `f39332740`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s14), 2026-11-12. Ocena brzmienia: właściciel (telefon, głośnik i słuchawki). | 2026-11-12 | [0145-tyre-scrub-squeal.md](0145-tyre-scrub-squeal.md) |
| 0146 | G3-B world fixes: Putry deck lamps and verge, Andersa SE ramp level (810896), portal follow-ups | Accepted (merged to main 2026-11-12, `430f7e93b`; status updated 2026-11-16); originally: PROPOSED on branch `putry-andersa` (2026-11-12, s14-s16); not merged. Validation below (r5 on main 700517b22); | 2026-11-12 | [0146-putry-andersa-world.md](0146-putry-andersa-world.md) |
| 0147 | orientacja ekranu — telefony zawsze w poziomie, Fold bez regresji | przyjęty (scalony do main 2026-11-12, `fee0d9405`; status zaktualizowany 2026-11-16); pierwotnie: proponowany (2026-11-12, gałąź `orientation`). Kontynuacja ADR 0135 r3. Zakres: tylko logika orientacji | 2026-11-12 | [0147-orientation-phones-fold.md](0147-orientation-phones-fold.md) |
| 0148 | „Dziwny dźwięk na jałowym” (nagranie Fold): sprężarka powietrza głośniejsza od silnika | przyjęty (scalony do main 2026-11-12, `63bf93dc6`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s15), 2026-11-12. Ocena brzmienia: właściciel (telefon, głośnik i słuchawki). | 2026-11-12 | [0148-audio-idle-fold.md](0148-audio-idle-fold.md) |
| 0149 | czułość przesuwu kciukiem 24–60 km/h — stałe przyspieszenie poprzeczne na milimetr (Fold r2) | przyjęty (scalony do main 2026-11-12, `34940850f`; status zaktualizowany 2026-11-16); pierwotnie: proponowany (2026-11-12, gałąź `steer-r2`). Źródło: nagranie właściciela z Samsunga Fold, ekran wewnętrzny, | 2026-11-12 | [0149-steering-feel-fold-r2.md](0149-steering-feel-fold-r2.md) |
| 0150 | mapa, minimapa i GPS z własnego grafu | przyjęty (scalony do main 2026-11-12, `bbf601d7d`; status zaktualizowany 2026-11-16); pierwotnie: proponowany (2026-11-12, gałąź `gps-map`, gameplay-ui). Polecenie właściciela 12.11 20:5x: „trzeba dodać mapę, żeby | 2026-11-12 | [0150-map-minimap-gps.md](0150-map-minimap-gps.md) |
| 0151 | pełzanie płyty siodła, pasek kierunkowskazów oddaje przesuw kierownicy, a_lat/mm stałe także powyżej 60 km/h (steer r3) | przyjęty (scalony do main 2026-11-12, `e364975f1`; status zaktualizowany 2026-11-16); pierwotnie: proponowany (2026-11-12, gałąź `steer-r3`). Kontynuacja ADR 0149 (Fold, „szybko się traci kontrolę”), | 2026-11-12 | [0151-fifth-wheel-creep-hud-steer-r3.md](0151-fifth-wheel-creep-hud-steer-r3.md) |
| 0152 | Fold — „przeskakujący” obraz, migające cienie, niski FPS | przyjęty (scalony do main 2026-11-12, `fbb610dd3`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, gałąź `fold-flicker`, z main `41e6fd89f`), 2026-11-12. | 2026-11-12 | [0152-fold-flicker-shadows-fps.md](0152-fold-flicker-shadows-fps.md) |
| 0153 | LOD1/LOD2 aut | przyjęty (scalony do main 2026-11-13, `87ffeb301`; status zaktualizowany 2026-11-16); pierwotnie: implementacja, testy i statyczna recenzja edytora PASS; do recenzji lidera. | 2026-11-13 | [0153-vehicle-lod-atlas.md](0153-vehicle-lod-atlas.md) |
| 0154 | zieleń ulic domów | kandydat B po recenzji statycznej; pełny GIS i EditMode PASS. Fotograficzne D51 i Gate 3 pozostają PARTIAL. Gałąź `gpt-s16-r2`. | — | [0154-house-street-gardens.md](0154-house-street-gardens.md) |
| 0155 | plamy słońca na wyspie pod wiaduktem Putry | przyjęty (scalony do main 2026-11-13, `2051104f5`; status zaktualizowany 2026-11-16); pierwotnie: wariant B po docelowym imporcie, pełnej QA i EditMode; pełny GIS i EditMode PASS, recenzja statyczna PASS; kandydat do integracji lidera. Gałąź `gpt-s16-r3` od r2 `1f81e87ee`, po merge main `e638abf31`. | 2026-11-13 | [0155-putry-island-sun-spots.md](0155-putry-island-sun-spots.md) |
| 0156 | ElevenLabs REGEN-04: kabina bez obciążenia 900–1500 obr/min | przyjęty (scalony do main 2026-11-12, `81ab77881`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s16), 2026-11-12. Ocena brzmienia: właściciel (telefon, głośnik i słuchawki). | 2026-11-12 | [0156-elevenlabs-regen04-cab-noload.md](0156-elevenlabs-regen04-cab-noload.md) |
| 0157 | Testy zero-GC oparte na `Profiling.Recorder("GC.Alloc")` | Zaakceptowano (2026-11-12) | 2026-11-12 | [0157-zero-gc-tests-recorder.md](0157-zero-gc-tests-recorder.md) |
| 0158 | F2: „275 km/h w powietrzu” to spadek przez drogę; kolidery nadwozia w runnerze | przyjęty (scalony do main 2026-11-13, `ff5c62a6a`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent fizyki, s16, gałąź `physics-f2`), 2026-11-13. Decyzje otwarte: lider (kerb 27 cm, F1), właściciel (feel test). | 2026-11-13 | [0158-physics-airborne-energy.md](0158-physics-airborne-energy.md) |
| 0159 | P1 after the s16 world integration: barriers and screens at Putry / Andersa | Accepted (merged to main 2026-11-13, `230fa0f14`; status updated 2026-11-16); originally: PROPOSED on branch `barriers-0159` (2026-11-13, s16); not merged. Numbers in "Validation" are measured on | 2026-11-13 | [0159-barriers-screens-putry-andersa.md](0159-barriers-screens-putry-andersa.md) |
| 0160 | G3-A: P0 układu kadrów i kotwice pierwszego planu (pozy, tablice, znaki) | przyjęty (scalony do main 2026-11-13, `227c2b6f7`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent g3a-0160, s16, gałąź `g3a-0160`), 2026-11-13. Gałąź zawiera main + `barriers-0159` @ 43d879f4b | 2026-11-13 | [0160-g3a-p0-poses-foreground-anchors.md](0160-g3a-p0-poses-foreground-anchors.md) |
| 0161 | P1 kadrów bramki 3 (Putry, EC, wyjazd Kwadrat): świat + pozy | przyjęty (scalony do main 2026-11-13, `9ce107f1f`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent p1-0161, s16–s17, gałąź `p1-0161`), 2026-11-13. Do scalenia przez lidera; gałąź wyszła | 2026-11-13 | [0161-p1-kadrow-bramki-3.md](0161-p1-kadrow-bramki-3.md) |
| 0162 | meble uliczne i tablice kierunkowe wg badań G5 / G3 | przyjęty (scalony do main 2026-11-13, `68d2b5dd6`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent furn-0162, s16, gałąź `furn-0162`), 2026-11-13. Do scalenia przez lidera. | 2026-11-13 | [0162-street-furniture-signs-g5-g3.md](0162-street-furniture-signs-g5-g3.md) |
| 0163 | zieleń ulic domów wg pomiarów G7 (korekta ADR 0154) | przyjęty (scalony do main 2026-11-13, `0fa8d7362`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED na gałęzi `veg-0163` (2026-11-13, s16/s17); nie scalone. Tabela generatora z buildu 3; rendery, | 2026-11-13 | [0163-house-street-greenery-g7.md](0163-house-street-greenery-g7.md) |
| 0164 | tagi limitów ciężarówki w grafie dróg | przyjęty (scalony do main 2026-11-13, `4ea7a6c11`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent geo-worldgen, s16, gałąź `tags-0164`), 2026-11-13. Do scalenia przez lidera; po scaleniu lider | 2026-11-13 | [0164-tagi-limitow-ciezarowki-w-grafie-drog.md](0164-tagi-limitow-ciezarowki-w-grafie-drog.md) |
| 0165 | Podatny kontakt nadwozia z ziemią (4 Hz, ζ 1), limity penetracji, F1 3,5° | przyjęty (scalony do main 2026-11-13, `4c71a1dc7`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent fizyki, s17, gałąź `phys-0165`), 2026-11-13. Wynika z decyzji właściciela D58 i D59 (ADR 0158). | 2026-11-13 | [0165-physics-compliant-body-contact.md](0165-physics-compliant-body-contact.md) |
| 0166 | drugi region: Dojlidy/Krywlany (`bialystok-dojlidy`) i potok świata dla regionu innego niż C | przyjęty (scalony do main 2026-11-13, `78bb6d563`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent geo-worldgen, s17, gałąź `region-0166`), 2026-11-13. Do scalenia przez lidera. Bez importu do Unity | 2026-11-13 | [0166-region-dojlidy-krywlany.md](0166-region-dojlidy-krywlany.md) |
| 0167 | P1 budynków w kadrach bramki 3 (cm92458760, cm109685822, wieżowiec przy Kwadracie) | przyjęty (scalony do main 2026-11-13, `63ddfae4f`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED na gałęzi `bldg-0167` (2026-11-13, s17); nie scalone. Liczby w „Walidacja” są zmierzone na świecie | 2026-11-13 | [0167-budynki-p1-kadry-bramki-3.md](0167-budynki-p1-kadry-bramki-3.md) |
| 0168 | Navigation: roundabout exit counting, three voice tiers, ETA at 1 Hz, no-return zone | Accepted (merged to main 2026-11-13, `668b027b7`; status updated 2026-11-16); originally: implemented on branch `nav-0168` (2026-11-13, s17); not merged. Tests: nav-runner (xUnit) and Unity EditMode; | 2026-11-13 | [0168-nav-exit-policy-voice-tiers-eta-no-return.md](0168-nav-exit-policy-voice-tiers-eta-no-return.md) |
| 0169 | World edge: one source of road closures, no doubled rows, sign sheeting colours, dead ends of the route graph | Accepted (merged to main 2026-11-13, `8c73d2a8f`; status updated 2026-11-16); originally: implemented on branch `edge-0169` (base main `47ee3f123`, 2026-11-13, s17); not merged. Editor renders only | 2026-11-13 | [0169-world-edge-one-closure-source.md](0169-world-edge-one-closure-source.md) |
| 0170 | horyzont i las (pas 6BC0), zieleń przy kamerze (follow-up recenzji 0163) | przyjęty (scalony do main 2026-11-13, `a4d2a1782`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED na gałęzi `horizon-0170` (2026-11-13, s17); nie scalone. Baza: `main` 3a60019ff, świat bazowy i „po” | 2026-11-13 | [0170-horizon-forest-stand-near-crowns.md](0170-horizon-forest-stand-near-crowns.md) |
| 0171 | follow-up budynków po 0167: kolory okładzin (cm109685822, EC cm92458760, wieżowiec 177786/178689) | przyjęty (scalony do main 2026-11-13, `6230a9a6d`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED na gałęzi `bldg2-0171` (2026-11-13, s17); nie scalone; ocena `visual-critic` wymagana. | 2026-11-13 | [0171-budynki-follow-up-kolory-cm109-ec-wiezowiec.md](0171-budynki-follow-up-kolory-cm109-ec-wiezowiec.md) |
| 0172 | P1 bramki 3 (b): sygnalizator 182011 na Rondzie Putry, skupisko znaków na wyspie EC (cm92458760), P2 filary | ACCEPTED (2026-11-13, s20) — visual-critic SCAL warunkowo (`docs/reports/REVIEW-2026-11-13-s20-0172.md`), warunki spełnione w tym ADR; świat przebudowuje lider w integracji. | 2026-11-13 | [0172-p1b-sygnalizator-182011-znaki-cm924.md](0172-p1b-sygnalizator-182011-znaki-cm924.md) |
| 0173 | World determinism between builds: line-ending-free source hashes, no wall clock in derived data, per-candidate tree attributes | Accepted (merged to main 2026-11-13, `b880fc6a1`; status updated 2026-11-16); originally: implemented on branch `determ-0173` (base main `3a60019ff`, 2026-11-13, s17); not merged. Unity import + | 2026-11-13 | [0173-world-determinism-between-builds.md](0173-world-determinism-between-builds.md) |
| 0174 | import regionu Dojlidy/Krywlany do Unity: biblioteka ulicy per region, trasa i kamery foto | przyjęty (scalony do main 2026-11-13, `110c756fe`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s17, gałąź `dojlidy-import-0174`), 2026-11-13. Do scalenia przez lidera. | 2026-11-13 | [0174-import-dojlidy-biblioteka-per-region.md](0174-import-dojlidy-biblioteka-per-region.md) |
| 0175 | Wygląd zestawu TRAKT + naczepa firanka a przepisy (R48, R46, R58, R70, R73, R104, 96/53/WE, WT) | przyjęty (scalony do main 2026-11-13, `e0aee8560`; status zaktualizowany 2026-11-16); pierwotnie: wykonane na gałęzi `truck-regs-0175` (baza main `3a60019ff`, 2026-11-13, s17); niescalone. Ocena wizualna należy do | 2026-11-13 | [0175-truck-appearance-regulations.md](0175-truck-appearance-regulations.md) |
| 0176 | Synteza warstw bez nagrań: retarder, zdarzenia hamulca silnikowego, fazy AMT, osuszacz v2 | przyjęty (scalony do main 2026-11-13, `27f4127f8`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, s17), 2026-11-13. Ocena brzmienia: właściciel (głośnik telefonu i słuchawki). | 2026-11-13 | [0176-synteza-retarder-hamulec-silnikowy-amt-osuszacz.md](0176-synteza-retarder-hamulec-silnikowy-amt-osuszacz.md) |
| 0177 | Regresja p99 bramki 3 na A16 Low — telemetria na wątku głównym, nieaktualne kolekcje PSO, metryka „klatki > 40 ms” | przyjęty (scalony do main 2026-11-13, `3e62962c5`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, gałąź `perf-p99-0177`), 2026-11-13. | 2026-11-13 | [0177-perf-p99-pso-refresh.md](0177-perf-p99-pso-refresh.md) |
| 0178 | 0178 — Barwa lamp sygnałowych o zmierzchu (hue-preserving limit) | przyjęty (scalony do main 2026-11-13, `280e5cff1`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `lamps-0178`), nie scalone. Data: 2026-11-13. | 2026-11-13 | [0178-lamp-hue.md](0178-lamp-hue.md) |
| 0179 | Dojlidy/Krywlany: poprawki wizualne po pierwszym imporcie (landmarki, lotnisko, kamery foto) | przyjęty (scalony do main 2026-11-13, `b546b4df2`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s18 + s19, gałąź `dojlidy-vis-0179`), 2026-11-13. Do scalenia przez lidera. | 2026-11-13 | [0179-dojlidy-poprawki-wizualne.md](0179-dojlidy-poprawki-wizualne.md) |
| 0180 | wieżowiec przy Kwadracie: gładki szczyt z jedną kolumną okien, długa elewacja z pasmami okien na bieli (reguła `facades`) | ACCEPTED warunkowo (r2, 2026-11-13, s19): recenzja `docs/reports/REVIEW-2026-11-13-s19-0180-r2.md` — SCAL | 2026-11-13 | [0180-wiezowiec-szczyt-kolumna-okien-pasma-na-bieli.md](0180-wiezowiec-szczyt-kolumna-okien-pasma-na-bieli.md) |
| 0181 | 0181 — Struktura soczewek lamp (ciągnik + naczepa) i podświetlenie tablicy rejestracyjnej | przyjęty (scalony do main 2026-11-13, `b823e3c49`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `lamplens-0181`), nie scalone. Data: 2026-11-13. | 2026-11-13 | [0181-lamp-lens-structure.md](0181-lamp-lens-structure.md) |
| 0182 | 0182 — Zmierzch = koniec zmierzchu cywilnego (stała ekspozycja od latarni) + model brudu tyłu naczepy | przyjęty (scalony do main 2026-11-13, `1be00a4f0`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `dusk-0182`), nie scalone. Data: 2026-11-13. Dotyczy: ADR 0010 (kamery kontrolne), 0016 (look/D23), 0062 (zmierzch), 0108 (noc). | 2026-11-13 | [0182-dusk-civil-twilight-end-rear-soiling.md](0182-dusk-civil-twilight-end-rear-soiling.md) |
| 0183 | 0183 — Słupki biało-czerwone z łańcuchem (prototyp mebla ulicznego + override `chain_bollards`) | przyjęty (scalony do main 2026-11-14, `1e5f38f47`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `bollards-0183`), nie scalone. Data: 2026-11-13. | 2026-11-14 | [0183-slupki-bialo-czerwone-z-lancuchem.md](0183-slupki-bialo-czerwone-z-lancuchem.md) |
| 0184 | LOD1 bloków i biurowców: gładki pasek atlasu dalekiej elewacji poza krawędzią płyty balkonowej | ACCEPTED (2026-11-13, s19/s20). Źródło: ADR 0180 §1 („przy okazji zmierzone”), HANDOVER „Follow-upy P2”, | 2026-11-13 | [0184-lod1-pasek-gladki-poza-krawedzia-plyty-balkonowej.md](0184-lod1-pasek-gladki-poza-krawedzia-plyty-balkonowej.md) |
| 0185 | Dojlidy: budynki po recenzji 0179 (hala zakładu przy Kuronia, blok Kuronia 3, ogrodzenie, poziom LoD1) | przyjęty (scalony do main 2026-11-14, `a1f1615ee`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dojbld-0185`), 2026-11-13. Do scalenia przez lidera. | 2026-11-14 | [0185-dojlidy-budynki-p1.md](0185-dojlidy-budynki-p1.md) |
| 0186 | Dojlidy: zieleń i kadr P11-063 (Mickiewicza / Kuronia) | przyjęty (scalony do main 2026-11-15, `dd4bdd42d`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dojgreen-0186` = main + `origin/horizon-0170`), 2026-11-13/14. | 2026-11-15 | [0186-dojlidy-zielen-kadru-063.md](0186-dojlidy-zielen-kadru-063.md) |
| 0187 | ściana lasu: świerk, młodnik, płaszcz skraju, runo, linia horyzontu (dojlidy, industrial-c) | przyjęty (scalony do main 2026-11-15, `33ee4f985`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED na gałęzi `forest-0187` (2026-11-15, s20); nie scalone. Baza: `origin/main` (`857de20df`). Telefon: NIE mierzony (lider). Recenzja `visual-critic`: do wykonania przez lidera. | 2026-11-15 | [0187-sciana-lasu-swierk-mlodnik-plaszcz-horyzont.md](0187-sciana-lasu-swierk-mlodnik-plaszcz-horyzont.md) |
| 0188 | Drogi dla rowerów (DDR): ciepłoszary i czerwonobrązowy asfalt, przejazdy P-11 oraz układ w przekroju | przyjęty (scalony do main 2026-11-15, `5a5ee9166`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (gałąź `ddr-0188`, `875719b70`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0188-drogi-dla-rowerow-czerwony-asfalt.md](0188-drogi-dla-rowerow-czerwony-asfalt.md) |
| 0189 | Brama szpitala przy Żurawiej (P11-129): zestaw `masonry_gate` | przyjęty (scalony do main 2026-11-15, `35aecd6f1`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (runda `r4`, gałąź `hospgate-0189`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0189-brama-szpitala-masonry-gate.md](0189-brama-szpitala-masonry-gate.md) |
| 0190 | wieżowiec przy Kwadracie: jasne okna pasm pod ciemną linią nadproża, białe ramy kolumny szczytu, maszty na dachu (override `roof_masts`) | przyjęty (scalony do main 2026-11-14, `baae5f0e0`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (s20, 2026-11-14; do recenzji visual-critic). Źródło: `docs/reports/REVIEW-2026-11-13-s19-0180-r2.md` (P2-3, P2-4, P2-5, „skok LOD | 2026-11-14 | [0190-wiezowiec-jasne-pasma-nadproze-rama-szczytu-maszty.md](0190-wiezowiec-jasne-pasma-nadproze-rama-szczytu-maszty.md) |
| 0191 | 0191 — Plamy latarni: rozsył oprawy drogowej (asymetryczny, wzdłuż jezdni) per oprawa, sód/LED, odblask GGX na High | przyjęty (scalony do main 2026-11-14, `1d72f829c`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `lamppool-0191`), nie scalone. Data: 2026-11-13 (s20). Dotyczy: ADR 0062 (analityczne pule), 0108 (noc), | 2026-11-14 | [0191-lamp-pools-road-luminaire-footprint.md](0191-lamp-pools-road-luminaire-footprint.md) |
| 0192 | 0192 — Okna zapalone o zmierzchu/nocą, magenta horyzontu, glare opraw | przyjęty (scalony do main 2026-11-14, `1d72f829c`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `nightwin-0192`), nie scalone. Data: 2026-11-13 (s20). Dotyczy: ADR 0182 (zmierzch), 0081 (atlas fasad), 0062 (pule latarni), 0015/0141 (dalekie fasady). | 2026-11-14 | [0192-night-windows-twilight-magenta-lamp-glare.md](0192-night-windows-twilight-magenta-lamp-glare.md) |
| 0193 | Sygnalizator S-1: tarcza kontrastowa (M66 / Dz.U. rys. 10.28), warianty głowic, kamera P11-094 (D-6) | przyjęty (scalony do main 2026-11-15, `fa857b11b`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (agent world-builder, s20, gałąź `sigplate-0193`, runda 3 po M66), 2026-11-14. Do scalenia przez lidera. | 2026-11-15 | [0193-sygnalizator-tarcza-i-kamera-d6.md](0193-sygnalizator-tarcza-i-kamera-d6.md) |
| 0194 | 0194 — Plamy i brud na asfalcie sterowane ruchem (olej, łaty, koleiny na płytach, brud placów) | przyjęty (scalony do main 2026-11-15, `5d64bcd92`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (gałąź `stains-0194`, po merge `origin/main` `8313ed9ba`). Data: 2026-11-15. Dotyczy: ADR 0019 (decale), 0060 (_GRIME), 0110 (UV1 płyt), | 2026-11-15 | [0194-plamy-i-brud-asfaltu.md](0194-plamy-i-brud-asfaltu.md) |
| 0195 | 0195 — Autopilot „prosta 0–80–0” (straight080) dla bramek 1–2 + prosta pomiarowa 1300 m | przyjęty (scalony do main 2026-11-13, `ea6fdf840`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `autopilot-0195`), nie scalone. Data: 2026-11-13. Dotyczy: ADR 0004 (rdzeń fizyki w czystym C#), 0058 (kolumna kierownicy), docs/03 bramki 1–2, docs/04 §6.3/§6.5, `docs/reports/GATE-1.md`/`GATE-2.md` (gates-s19). | 2026-11-13 | [0195-autopilot-prosta-0-80-0.md](0195-autopilot-prosta-0-80-0.md) |
| 0196 | Dojlidy: zakład przy Kuronia 2 jako bryły, bramy segmentowe, zacieki bez powtórzeń, pas 09R/27L w kadrze | przyjęty (scalony do main 2026-11-14, `5eb18d59e`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dojind-0196`), 2026-11-13. Do scalenia przez lidera. | 2026-11-14 | [0196-dojlidy-zaklad-bramy-zacieki-pas.md](0196-dojlidy-zaklad-bramy-zacieki-pas.md) |
| 0197 | 0197 — Światła tylne ciągnika i naczepy wobec R148 / R48: stop : pozycyjne po limiterze, komory naczepy, bursztyn, tablica | **Accepted** 2026-11-18 (weryfikacja Unity/Blender: agent lights-79-s24, sekcja „Weryfikacja w Unity”). Data: 2026-11-15. Autor: agent lights-0197 (chmura), integracja lights-79-s24. | 2026-11-18 | [0197-lamp-r148-stop-tail-amber-plate.md](0197-lamp-r148-stop-tail-amber-plate.md) |
| 0198 | podpory estakady A (rondo Putry): rzędy z `pier_lines_en` per pomost, kontrola kolizji z jezdnią | Proposed (agent world-builder, s20, gałąź `piers-0198`, sesja w chmurze), 2026-11-15. Do scalenia przez lidera | 2026-11-15 | [0198-podpory-estakady-a-putry-pier-lines-en.md](0198-podpory-estakady-a-putry-pier-lines-en.md) |
| 0199 | 0199 — Kalibracja zmierzchu i nocy: tabela E(h), pastelowa łuna, włączanie latarni, okna, podłoga nocna | przyjęty (scalony do main 2026-11-14, `f1dfef0af`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `dusk-cal-0199`), nie scalone. Data: 2026-11-14 (s20). Dotyczy: ADR 0062 (zmierzch), 0182 (dusk), 0191/0192 | 2026-11-14 | [0199-kalibracja-zmierzchu-i-nocy.md](0199-kalibracja-zmierzchu-i-nocy.md) |
| 0200 | wieżowiec Andersa 38: ściana NW w pasmach (6 grup okien na kondygnację), maszt środkowy i maszty końca NE, anteny zamiast „kul”, parterowa przybudówka SE | przyjęty (scalony do main 2026-11-14, `6031883c7`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (s20, 2026-11-14; do recenzji visual-critic). Gałąź `tower3-0200` (od main a08f9935d). | 2026-11-14 | [0200-wiezowiec-nw-pasma-maszt-srodkowy-przybudowka.md](0200-wiezowiec-nw-pasma-maszt-srodkowy-przybudowka.md) |
| 0201 | Dane ciężarówki z R3: promień toczny vs geometryczny, naciski osi, marki, errata R13 | przyjęty (scalony do main 2026-11-15, `a31939ef5`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent vehicle-physics, gałąź `truckdata-0201`), 2026-11-15. Scalenie: lider. | 2026-11-15 | [0201-truckdata-r3-promien-toczny-naciski-marki.md](0201-truckdata-r3-promien-toczny-naciski-marki.md) |
| 0201b | Naciski osi ciągnika 73/27 % (karta S9), strojenie zawieszenia, dwie poprawki logiki AMT | przyjęty (scalony do main 2026-11-15, `f9781a32b`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent vehicle-physics, gałąź `axleloads-tuning-0201b`, baza `truckdata-0201` = PR #77), 2026-11-15. Scalenie: lider. | 2026-11-15 | [0201b-naciski-osi-73-27-strojenie-zawieszenia-amt.md](0201b-naciski-osi-73-27-strojenie-zawieszenia-amt.md) |
| 0202 | Dojlidy: ogrodzenie łańcuchowe U-12b zamiast słupków U-12c, pas 09R/27L z „27 L”, zielone ogrodzenie lotniska | przyjęty (scalony do main 2026-11-14, `e4bd4f95c`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dojfix-0202`), 2026-11-14. Do scalenia przez lidera. | 2026-11-14 | [0202-dojlidy-u12b-pas-27l-ogrodzenie.md](0202-dojlidy-u12b-pas-27l-ogrodzenie.md) |
| 0203 | trasa ciężarówki Białystok → Knyszyn (D64): plan kafli i pierwszy kafel `bialystok-maczka` | przyjęty (scalony do main 2026-11-15, `67eea261c`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder/geo-worldgen, s20, gałąź `bialystok-dk65-0203`), 2026-11-14. Do scalenia przez lidera. | 2026-11-15 | [0203-trasa-bialystok-knyszyn-plan-kafli-i-kafel-maczka.md](0203-trasa-bialystok-knyszyn-plan-kafli-i-kafel-maczka.md) |
| 0204 | regiony `knyszyn` i `knyszyn-s`: miasto Knyszyn, wlot DK65 i strefa budowy ekspresówki (z grubsza, D63/D64) | przyjęty (scalony do main 2026-11-15, `c8afe5a7a`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `knyszyn-0204`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0204-region-knyszyn-miasto-i-wlot-dk65.md](0204-region-knyszyn-miasto-i-wlot-dk65.md) |
| 0205 | korytarz Białystok → Knyszyn: pierwszy kafel poza miastem `dk65-01` i kolejność następnych | przyjęty (scalony do main 2026-11-15, `f6ba266e4`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dk65-corridor-0205`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0205-korytarz-dk65-kafel-dk65-01.md](0205-korytarz-dk65-kafel-dk65-01.md) |
| 0206 | drugi kafel Białegostoku na trasie D64: `bialystok-kleeberga` (DK8/DK65 Maczka zachód + Kleeberga) | przyjęty (scalony do main 2026-11-15, `4320d3b6a`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `bialystok-dk65-t2-0206`, baza `origin/bialystok-dk65-0203` @ 42d3c47f6), | 2026-11-15 | [0206-kafel-bialystok-kleeberga.md](0206-kafel-bialystok-kleeberga.md) |
| 0207 | korytarz DK65: kafle `dk65-02` … `dk65-05` z grubsza (Fasty, Dobrzyniewo Duże) | przyjęty (scalony do main 2026-11-15, `8205aa15d`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dk65-tiles-0207`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0207-korytarz-dk65-kafle-02-05.md](0207-korytarz-dk65-kafle-02-05.md) |
| 0208 | kafel `bialystok-knyszynska` (−3,0, dwa powiaty) i mur z balustradą na pasie niskiego pomostu (maczka) | przyjęty (scalony do main 2026-11-15, `134298d01`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (2026-11-15, agent `bialystok-t3-0208`, gałąź `bialystok-t3-0208`) | 2026-11-15 | [0208-kafel-bialystok-knyszynska-i-mur-na-pomoscie.md](0208-kafel-bialystok-knyszynska-i-mur-na-pomoscie.md) |
| 0209 | region `knyszyn-w`: zachodnia część Knyszyna i wylot DK65 na Mońki (z grubsza, D63/D64) | przyjęty (scalony do main 2026-11-15, `d4914ba6e`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `knyszyn-w-0209`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0209-region-knyszyn-w-wylot-dk65-na-monki.md](0209-region-knyszyn-w-wylot-dk65-na-monki.md) |
| 0210 | etap wody w generatorze świata (rzeki, strumienie, stawy) + Supraśl pod mostem DK65 | przyjęty (scalony do main 2026-11-15, `e243e3e86`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `water-0210`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0210-etap-wody-rzeki-stawy.md](0210-etap-wody-rzeki-stawy.md) |
| 0211 | tunel / płyta nad wykopem (OSM `tunnel=yes`): rondo Szymańskiego nad DK8, ściany oporowe wykopu | przyjęty (scalony do main 2026-11-15, `1990afc8d`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20–s22, gałąź `tunnel-0211`, baza main a594ef2aa, scalone origin/main 7f830369c; stan r5), 2026-11-15. | 2026-11-15 | [0211-tunel-plyta-nad-wykopem-dk8.md](0211-tunel-plyta-nad-wykopem-dk8.md) |
| 0212 | linie krawędziowe DK65 w Knyszynie (knyszyn, knyszyn-w, knyszyn-s) i kafle dalej: Mońki (−9,9), Tykocin (−9,7) | przyjęty (scalony do main 2026-11-15, `8fbe0b972`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `knyszyn-edges-0212`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0212-linie-krawedziowe-dk65-knyszyn-i-kafle-monki-tykocin.md](0212-linie-krawedziowe-dk65-knyszyn-i-kafle-monki-tykocin.md) |
| 0213 | woda w dk65-03 (ciągłość na szwie), kolor tafli wg ortofoto, pas trzciny i krzewów na brzegach | przyjęty (scalony do main 2026-11-15, `2ff133e21`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `water2-0213`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0213-woda-dk65-03-kolor-brzegi.md](0213-woda-dk65-03-kolor-brzegi.md) |
| 0214 | korytarz DK65: kafle `dk65-06` … `dk65-11` z grubsza (stara DK65, place budowy S19 obok) | przyjęty (scalony do main 2026-11-15, `8a99d4302`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s20, gałąź `dk65-tiles2-0214`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0214-korytarz-dk65-kafle-06-11-place-budowy.md](0214-korytarz-dk65-kafle-06-11-place-budowy.md) |
| 0215 | D65: Ełcka/Studzienna 6,9 m i nowa jezdnia DK65 w `dk65-05` jako plac budowy (`construction: true`) | przyjęty (scalony do main 2026-11-15, `f64364ba4`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent geo-worldgen, s20, gałąź `dk65-d65-data`, sesja w chmurze: bez Unity i bez `Data/raw`), | 2026-11-15 | [0215-d65-elcka-6p9-i-jezdnia-w-budowie-dk65-05.md](0215-d65-elcka-6p9-i-jezdnia-w-budowie-dk65-05.md) |
| 0216 | lato jako domyślna pora roku i białe latarnie LED w regionach DK65 / Knyszyn | przyjęty (scalony do main 2026-11-15, `5432820e3`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent rendering-perf, s20, gałąź `summer-led-0216`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0216-lato-i-biale-led-dk65-knyszyn.md](0216-lato-i-biale-led-dk65-knyszyn.md) |
| 0217 | torowisko i przejazdy kolejowe w generatorze świata (opt-in `Region.rail`) | przyjęty (scalony do main 2026-11-15, `f92d0ab6a`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura C, s20/s21, gałąź `rail-0217`), 2026-11-15; poprawki po weryfikacji | 2026-11-15 | [0217-torowisko-i-przejazdy-kolejowe.md](0217-torowisko-i-przejazdy-kolejowe.md) |
| 0218 | rondo DK65×DW671 (Knyszyn): tor śladu zestawu 16,5 m i przejezdna opaska jako dane (`truck_apron`) | przyjęty (scalony do main 2026-11-16, `5824464bd`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent C2, chmura, s21, gałąź `roundabout-0218`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0218-rondo-knyszyn-opaska-dla-naczepy.md](0218-rondo-knyszyn-opaska-dla-naczepy.md) |
| 0219 | narzędzia QA dla wszystkich regionów: jeden parser id grafu i jeden wybór powiatów dla bbox | Proposed (agent chmury C, s21, gałąź `qa-tools-0219`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0219-narzedzia-qa-id-wezlow-i-powiaty-bbox.md](0219-narzedzia-qa-id-wezlow-i-powiaty-bbox.md) |
| 0220 | DK65 kafle `dk65-01…05`: elementy przekroju z K1 (rozstaw linii krawędziowych, linie przerywane, zatoki) | przyjęty (scalony do main 2026-11-16, `5824464bd`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura C, zadanie C4, gałąź `dk65-k1-0220`; bez Unity i bez `Data/raw`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0220-dk65-k1-przekroj-linie-krawedziowe-zatoki.md](0220-dk65-k1-przekroj-linie-krawedziowe-zatoki.md) |
| 0221 | 0221 — Budżet trójkątów dróg: P-23 i obrzeża placów bez wierzchołków, które nie niosą kształtu | przyjęty (scalony do main 2026-11-15, `dedefc104`; status zaktualizowany 2026-11-16); pierwotnie: PROPOSED (gałąź `budget-fix-s21`, baza `main` `64ff11ee4`). Data: 2026-11-15. Dotyczy: ADR 0188 (DDR), 0033 (ściany terenu), | 2026-11-15 | [0221-budzet-drog-p23-obrzeza.md](0221-budzet-drog-p23-obrzeza.md) |
| 0222 | szpalery drzew wzdłuż DK65 i dróg dojazdowych do Knyszyna (reguła `tree_rows`, opt-in per kafel) | przyjęty (scalony do main 2026-11-16, `5824464bd`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent chmurowy D1, s21, gałąź `treerows-0222`), 2026-11-15. Do scalenia przez lidera po przebudowie | 2026-11-16 | [0222-szpalery-dk65.md](0222-szpalery-dk65.md) |
| 0223 | linia kolejowa nr 38 w kaflach korytarza DK65: włączenie torowiska (rail-0217) i wyposażenie przejazdów | Proposed (chmura D, s21, gałąź `rail-dk65-0223`, PR #102) + **poprawki po recenzji kodu (agent `rail-dk65-s22`, s22, gałąź `rail-dk65-s22` = #102 + merge main z rail-fix-s21)**, 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0223-linia-38-dk65-wlaczenie-torowiska.md](0223-linia-38-dk65-wlaczenie-torowiska.md) |
| 0224 | QA szwów kafli: przekrój drogi na wspólnej krawędzi (łańcuch DK65 Białystok → Knyszyn) | Proposed (chmura D, zadanie D3, gałąź `seams-0224`; bez Unity i bez `Data/raw`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0224-qa-szwow-przekroju-drogi-dk65.md](0224-qa-szwow-przekroju-drogi-dk65.md) |
| 0226 | rondo Putry: krawężnik wyspy z ortofoto (`truck_apron`, `island_curb_radius`) i dwa rzędy podpór pomostu SW | Proposed (agent world-builder, s20, gałąź `putry-ring-0198b` na bazie `piers-0198` = PR #82, sesja w chmurze), | 2026-11-15 | [0226-rondo-putry-wyspa-z-ortofoto-apron-width.md](0226-rondo-putry-wyspa-z-ortofoto-apron-width.md) |
| 0227 | Knyszyn: rozpoznawalność Rynku z wysokości oczu | WIP, 2026-11-15. Wymaga porównania kadrów, budżetu po zmianach i weryfikacji lidera. | 2026-11-15 | [0227-knyszyn-rynek.md](0227-knyszyn-rynek.md) |
| 0228 | Przegub: kontakt kabina–naczepa zamiast kątowego ogranicznika 90°, jedno źródło geometrii, tłumione lądowanie | Proposed (agent fizyki, chmura E/E1, gałąź `jackknife-0228`), 2026-11-15. Scalenie i pomiar na telefonie: lider. | 2026-11-15 | [0228-przegub-kontakt-kabina-naczepa-ladowanie.md](0228-przegub-kontakt-kabina-naczepa-ladowanie.md) |
| 0229 | wybór regionów w buildzie (`-Regions`) i wybór regionu w menu startowym | przyjęty (scalony do main 2026-11-15, `90426fdd2`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura E, agent E2, gałąź `region-select-0229`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-15 | [0229-wybor-regionu-w-buildzie-i-menu.md](0229-wybor-regionu-w-buildzie-i-menu.md) |
| 0230 | Legalność: dane Miasta Białystok poza grą, atrybucje BDL i referencji, wymagania ekranu „Informacje” jako dane | przyjęty (scalony do main 2026-11-15, `db3678f60`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent E3 chmury E, gałąź `legal-0230`), 2026-11-15. Scalenie: lider. | 2026-11-15 | [0230-legalnosc-atrybucje-dane-miasta.md](0230-legalnosc-atrybucje-dane-miasta.md) |
| 0231 | następny pierścień kafli za Knyszynem: DK65 do Moniek, DW671 do Tykocina, DW671 w stronę Jasionówki (definicja „z grubsza”) | Proposed (chmura E, zadanie E4, gałąź `ring-0231`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0231-pierscien-monki-tykocin-jasionowka-definicja-z-grubsza.md](0231-pierscien-monki-tykocin-jasionowka-definicja-z-grubsza.md) |
| 0232 | Dźwięk silnika i układu sterowany fizyką: barwa zależna od obciążenia, turbo, pneumatyka, odsłuch A/B | przyjęty (scalony do main 2026-11-15, `63baf7776`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent audio, chmura E, s21), 2026-11-15. Ocena brzmienia: właściciel (głośnik telefonu i słuchawki). | 2026-11-15 | [0232-dzwiek-silnika-sterowany-fizyka-ab.md](0232-dzwiek-silnika-sterowany-fizyka-ab.md) |
| 0233 | DK65: jeden przekrój K1 przez szwy `dk65-10` \| `dk65-11` \| `knyszyn-s`, poszerzenie na km 25,32 (`lanes_follow_width`) | przyjęty (scalony do main 2026-11-15, `fb9cd8318`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder `dk65-r4-s21`, s21, gałąź `dk65-r4-s21`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0233-dk65-szew-knyszyn-s-przekroj-k1-lanes-follow-width.md](0233-dk65-szew-knyszyn-s-przekroj-k1-lanes-follow-width.md) |
| 0234 | osobne paczki regionów (AssetBundles bez nowych pakietów), APK bazowy z regionem C | Proposed (chmura D, zadanie F1, gałąź `regionpacks-0234`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-15 | [0234-osobne-paczki-regionow-assetbundles.md](0234-osobne-paczki-regionow-assetbundles.md) |
| 0235 | płynne przejście między kaflami: addytywne wczytywanie sąsiednich regionów w trakcie jazdy | Proposed (chmura D, zadanie F2, gałąź `streaming-0235`, stacked na `region-select-0229` / PR #104), 2026-11-15. | 2026-11-15 | [0235-streaming-kafli-addytywny.md](0235-streaming-kafli-addytywny.md) |
| 0236 | drogowskazy (znaki E) trasy C wg rozporządzenia i researchu R2 | przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world, s21 chmura D runda 2, gałąź `signs-c-0236`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0236-drogowskazy-trasy-c-wg-normy-i-r2.md](0236-drogowskazy-trasy-c-wg-normy-i-r2.md) |
| 0237 | chodniki i krawężniki Białegostoku: typy nawierzchni, obniżenia na przejściach, czerwona kostka, skala behatonu | przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, chmura D runda 2, s21, gałąź `kerbs-0237`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0237-chodniki-krawezniki-typy-nawierzchni.md](0237-chodniki-krawezniki-typy-nawierzchni.md) |
| 0238 | typologia zabudowy Białegostoku: podtypy, proporcje, paleta, dachy, front pawilonu | Proposed (agent world-builder, chmura D runda 2, gałąź `typology-0238`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0238-typologia-zabudowy-bialegostoku.md](0238-typologia-zabudowy-bialegostoku.md) |
| 0239 | Płot panelowy: pokrycie siatki z dystansem zamiast wyboru „mora albo zanik” (B-082) | przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent rendering-perf, s21 chmura D runda 2, gałąź `fences-0239`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0239-plot-panelowy-pokrycie-z-dystansem.md](0239-plot-panelowy-pokrycie-z-dystansem.md) |
| 0240 | cienie cienkich obiektów na Low: bias 0,4 / 0,3 i wyłączenie cienkich casterów | przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent rendering-perf, s21 runda 2, gałąź `shadows-0240`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0240-cienie-cienkich-obiektow-low.md](0240-cienie-cienkich-obiektow-low.md) |
| 0241 | A/B GPU na A16 Low — przełączniki uruchomieniowe, katalog wariantów i skrypt sesji pomiarowej | przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: propozycja (rendering-perf, chmura D runda 2 / F8, gałąź `gpu-ab-0241` z main `25924f60b`), 2026-11-15. | 2026-11-16 | [0241-gpu-ab-a16-low.md](0241-gpu-ab-a16-low.md) |
| 0242 | Dojlidy: rozpoznawalność — wysokości brył z NMPT, okładzina kasetowa K3, otwory hal na gruncie | przyjęty (scalony do main 2026-11-16, `e4fad6868`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent world-builder, s21, chmura D runda 2, gałąź `dojlidy-0242`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0242-dojlidy-rozpoznawalnosc-wysokosci-z-nmpt.md](0242-dojlidy-rozpoznawalnosc-wysokosci-z-nmpt.md) |
| 0243 | kierownica dotykowa 270°/900° i lusterka jako stałe okienka (D70) | proponowany (2026-11-15, s21, gałąź `controls-0243`, agent G1 chmury G). Źródło: decyzja właściciela **D70** | 2026-11-15 | [0243-kierownica-270-900-lusterka-okienka.md](0243-kierownica-270-900-lusterka-okienka.md) |
| 0244 | Audyt pętli jazdy: zero GC i koszt CPU (klatka i krok fizyki) | Proposed (agent G2, chmura G, s21, gałąź `perf-loop-0244`), 2026-11-15. Do weryfikacji przez lidera (Unity + A16). | 2026-11-15 | [0244-audyt-petli-jazdy-zero-gc-koszt-cpu.md](0244-audyt-petli-jazdy-zero-gc-koszt-cpu.md) |
| 0245 | Higiena testów bez Data/raw: hashe wejść raportu fidelity, strumień losowy runa leśnego, wskaźniki LFS | Proposed (agent G3, chmura G, s21, gałąź `tests-hygiene-0245`), 2026-11-15. Scala lider. | 2026-11-15 | [0245-higiena-testow-bez-data-raw.md](0245-higiena-testow-bez-data-raw.md) |
| 0246 | zrzuty z telefonu dla póz par zdjęciowych bramki 3 (automat) | Proposed (chmura G, agent G4, gałąź `g3-poses-0246`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-15 | [0246-zrzuty-a16-poz-par-zdjeciowych-g3.md](0246-zrzuty-a16-poz-par-zdjeciowych-g3.md) |
| 0260 | Windows jako platforma główna (D73) | ⚠ brak statusu | — | [0260-windows-platforma-glowna.md](0260-windows-platforma-glowna.md) |
| 0261 | build Windows x64 (pierwszy player PC, korytarz regionów) | przyjęty (scalony do main 2026-11-15, `6182b3966`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent `win-build-0261`, s22), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-15 | [0261-build-windows.md](0261-build-windows.md) |
| 0262 | start regionu za zamknięciem krawędzi kafla, nigdy w zaporach | Accepted — kod w main `5f51007ee` (s23, recenzja `docs/reports/REVIEW-2026-11-15-s23-code-spawn-fix-0262.md`: SCAL warunkowo); oględziny 20/20 regionów i sekcja „Wyniki” uzupełnione 2026-11-16 (agent `spawn-fix-0262`). | 2026-11-15 | [0262-start-poza-zaporami.md](0262-start-poza-zaporami.md) |
| 0263 | Kierownica, pedały, skrzynia H i force feedback na PC | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: zaproponowany (gałąź `wheel-0263`, zadanie H1). Kontekst: D56, D73 / ADR 0260 (Windows platformą główną, „sterowanie klawiatura/pad/kierownica”), docs/04 §2.5 i §3. | 2026-11-16 | [0263-kierownica-pedaly-ffb.md](0263-kierownica-pedaly-ffb.md) |
| 0264 | Pad i klawiatura „pełne”: krzywe, limit skrętu od prędkości, rebinding, zapis | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent H2 w chmurze, s22, gałąź `gamepad-0264`), 2026-11-15. Do scalenia przez lidera po EditMode + jeździe na buildzie Windows. | 2026-11-16 | [0264-pad-klawiatura-rebinding.md](0264-pad-klawiatura-rebinding.md) |
| 0265 | HUD i UI na monitor (PC): kontrolki dotykowe, skala 16:9…32:9, nawigacja myszą i padem, okna lusterek | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: proponowany (chmura H3, gałąź `pc-ui-0265`), 2026-11-15. Napisane i sprawdzone na czystej logice poza Unity | 2026-11-16 | [0265-hud-ui-pc.md](0265-hud-ui-pc.md) |
| 0266 | Bramki i budżety PC + narzędzie pomiaru playera Windows (H4) | ⚠ brak statusu | — | [0266-bramki-budzety-pc.md](0266-bramki-budzety-pc.md) |
| 0267 | poprawki wyboru regionów po recenzji #104 (`d67-full`, pusta lista, spacje, odporny katalog) | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura H, zadanie H5, gałąź `region-select-fix-0267`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-16 | [0267-poprawki-wyboru-regionow.md](0267-poprawki-wyboru-regionow.md) |
| 0268 | oznakowanie dojazdu do przejazdów kolejowych (D71 pkt 3) + poprawki po krytyce wizualnej 0217 | przyjęty (scalony do main 2026-11-16, `feb542757`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (agent `rail-dk65-s22`, s22, gałąź `rail-dk65-s22`), 2026-11-15. Do scalenia przez lidera. | 2026-11-16 | [0268-oznakowanie-dojazdu-do-przejazdow-kolejowych.md](0268-oznakowanie-dojazdu-do-przejazdow-kolejowych.md) |
| 0269 | tiery grafiki PC (Low / Medium / High / Ultra) | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura H r2, zadanie H7, gałąź `pc-tiers-0269`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-16 | [0269-tiery-grafiki-pc.md](0269-tiery-grafiki-pc.md) |
| 0270 | menu ustawień PC (ekran, grafika, interfejs, dźwięk) | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura H r2, zadanie H8, gałąź `pc-settings-0270`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-16 | [0270-menu-ustawien-pc.md](0270-menu-ustawien-pc.md) |
| 0271 | dystrybucja PC: paczka zip, itch.io najpierw, Steam później, bez podpisu kodu na start | przyjęty (scalony do main 2026-11-16, `3e9ef52fc`; status zaktualizowany 2026-11-16); pierwotnie: Proposed (chmura H r2, zadanie H9, gałąź `pc-dist-0271`), 2026-11-15. Do weryfikacji i scalenia przez lidera. | 2026-11-16 | [0271-dystrybucja-pc.md](0271-dystrybucja-pc.md) |
| 0272 | Pobocze dróg bez krawężnika jako dane: reguła wg klasy, tagi OSM `shoulder`, nadpisanie per odcinek | Proposed (agent world-builder, chmura D r4, gałąź `rural-xsec-0272`), 2026-11-15. Do scalenia przez lidera. | 2026-11-15 | [0272-pobocze-drog-zamiejskich-jako-dane.md](0272-pobocze-drog-zamiejskich-jako-dane.md) |
| 0273 | jeden model świata: ciągły streaming kafli, paczka regionu = jednostka dystrybucji (PC główny, A16 Low drugorzędny) | Proposed (chmura D r4, zadanie D12, gałęzie `regionpacks-0234` = PR #112 i `streaming-0235` = zamknięty PR #114), | 2026-11-15 | [0273-swiat-streaming-kafli-paczki-jako-dystrybucja.md](0273-swiat-streaming-kafli-paczki-jako-dystrybucja.md) |
| 0274 | rondo Knyszyn: projektowane pasy i promienie krawężnika, rozdział DK65 przed rondem, wyspa, P-13 / P-10 przy pierścieniu | Proposed (chmura D runda 5, zadanie D14, gałąź `roundabout2-0274`), 2026-11-16. Do weryfikacji i scalenia przez lidera. | 2026-11-16 | [0274-rondo-knyszyn-krawezniki-rozdzial-dk65-wyspa.md](0274-rondo-knyszyn-krawezniki-rozdzial-dk65-wyspa.md) |
| 0275 | Przejścia szerokości jezdni i pobocza na szwach kafli i na końcu override (`roads/seam_taper.py`) | Proposed (chmura D, runda 5, zadanie D15, gałąź `seam-taper-0275`; bez Unity i bez `Data/raw`), 2026-11-16. Do scalenia przez lidera. | 2026-11-16 | [0275-przejscia-szerokosci-na-szwach-kafli.md](0275-przejscia-szerokosci-na-szwach-kafli.md) |
| 0276 | PC: menu bez kolizji z nakładką diagnostyczną, identyfikacja buildu, skróty regionów, P2 z recenzji | Proposed (chmura H r3, zadanie H10, gałąź `pc-polish-0276`), 2026-11-16. Do weryfikacji i scalenia przez lidera. | 2026-11-16 | [0276-pc-polish.md](0276-pc-polish.md) |
| 0277 | bezpiecznik startu: strefy między zamknięciami, szukanie wstecz, brak miejsca = brak startu | Proposed — gałąź `spawn-safety-0277` (chmura H r3, zadanie H13); czeka na weryfikację lidera (Unity, build Windows). | — | [0277-bezpiecznik-startu.md](0277-bezpiecznik-startu.md) |
| 0278 | plan rozbudowy mapy po d67-full i pierścieniu 0231 („najpierw przejezdne”) + definicje 3 pierwszych kafli | Proposed (chmura D r6, zadanie D19, gałąź `map-plan-0278`), 2026-11-16. Do scalenia przez lidera. | 2026-11-16 | [0278-plan-rozbudowy-mapy-po-d67-full.md](0278-plan-rozbudowy-mapy-po-d67-full.md) |
| 0279 | audyt oznakowania generatora wg Dz.U. 2019 poz. 2311 (zał. 1 i 2), 2310 i 2025/1105 | Proposed (agent D21, chmura D r6, gałąź `signs-audit-0279`), 2026-11-16. Do scalenia przez lidera. | 2026-11-16 | [0279-audyt-oznakowania-wg-2311.md](0279-audyt-oznakowania-wg-2311.md) |
| 0280 | Pierścień skrętu 12,50/5,30 m (96/53/WE): metryka obwiedni w runnerze, rozstaw sworzeń–tridem 7,63 m (D79, korekta) | **Accepted (D79, korekta 7,63 m)** — 2026-11-16. Rozstaw sworzeń → środek tridemu **7,63 m** (wartość z 7 kart | 2026-11-16 | [0280-pierscien-skretu-96-53-rozstaw-sworzen-tridem.md](0280-pierscien-skretu-96-53-rozstaw-sworzen-tridem.md) |
| 0281 | Przyspieszenie `build_world` bez zmiany bajtów wyjścia (K1a, K1b, K1c, K2, K3a, K4a, K4b, K5) | Accepted — PR #155 scalony 2026-11-16 w `bbfe256a0` (D26, `worldgen-perf2-0281`). Potwierdzenie scalenia | 2026-11-16 | [0281-build-world-perf-bez-zmiany-bajtow.md](0281-build-world-perf-bez-zmiany-bajtow.md) |
| 0282 | Budżet trójkątów gęstych kafli miejskich: estymator zgodny z Unity + reguły LOD w odległościach bliskich | Proposed (agent rendering-perf, chmura D r7, zadanie D28, gałąź `dense-lod-0282`), 2026-11-16. Analiza + prototyp | 2026-11-16 | [0282-lod-gestych-kafli-miejskich.md](0282-lod-gestych-kafli-miejskich.md) |
| 0283 | HUD monitora, menu ustawień i okienka lusterek: przeprojektowanie (D84) | Proposed (chmura D r9, zadanie D40, gałąź `hud-redesign-0283`), 2026-11-16. Do weryfikacji w Unity (EditMode, | 2026-11-16 | [0283-hud-menu-lusterka-pc-redesign.md](0283-hud-menu-lusterka-pc-redesign.md) |
| 0284 | noc na PC: reflektory mijania wg UN R112 kl. B, 16 pul latarni, highlight na tierach PC | Proposed (agent night-pc-s23, rendering-perf, gałąź `night-pc-s23`), 2026-11-16. Numer nada lider. | 2026-11-16 | [0284-noc-pc-reflektory-r112-pule-16.md](0284-noc-pc-reflektory-r112-pule-16.md) |
| 0285 | trasy łączące korytarza streamingu (Białystok → Knyszyn → Tykocin bez przerw) | Proposed (agent stream-gaps-s23, 2026-11-16). Numer nadaje lider przy scalaniu (0283 zajęty przez HUD/menu #166). | 2026-11-16 | [0285-trasy-laczace-korytarza-streamingu.md](0285-trasy-laczace-korytarza-streamingu.md) |
| 0286 | Dźwięk na PC: import PCM dla Standalone, wyjście audio playera Windows, pomiar miksu w playerze | Proposed (agent audio-pc-s23, gałąź `audio-pc-s23`), 2026-11-16. **Numer do potwierdzenia przez lidera** | 2026-11-16 | [0286-audio-pc-pcm-wyjscie.md](0286-audio-pc-pcm-wyjscie.md) |
| 0287 | Knyszyn: zabudowa z danych (dachy z ortofoto, klasy obrysów OSM, nadpisania domów) | Proposed, 2026-11-17 (knyszyn-look-s23). Numer potwierdzony przez lidera. Recenzja `visual-critic` | 2026-11-17 | [0287-knyszyn-zabudowa-z-danych.md](0287-knyszyn-zabudowa-z-danych.md) |
| 0288 | pętla S8 ↔ DW671 ↔ Tykocin: 15 kafli, pierwsze 5 zbudowane, przekrój S8 klasy S | Proposed (agenci s8-loop-s23 / s23b / s23c, 2026-11-16…17). Numer potwierdzony przez lidera (0287 = knyszyn-look). | 2026-11-16 | [0288-petla-s8-dw671-tykocin.md](0288-petla-s8-dw671-tykocin.md) |
| 0289 | P-2a przez szew kafli, wysokości narożników ronda kompaktowego, start autopilota w knyszyn (seams-fix-s23) | Accepted (lider s24, 2026-11-17; numer 0289 — 0288 = pętla S8). | 2026-11-17 | [0289-szwy-p2a-narozniki-ronda-start-knyszyn.md](0289-szwy-p2a-narozniki-ronda-start-knyszyn.md) |
| 0290 | Kafle DK19 w Białymstoku: bialystok-wygoda, -bojary, -mickiewicza (D81, dk19-tiles-s23/s24) | Proposed (dk19-tiles-s24, 2026-11-17; numer 0290 — następny wolny po 0289; do przyjęcia przez lidera przy scaleniu). | 2026-11-17 | [0290-kafle-dk19-wygoda-bojary-mickiewicza.md](0290-kafle-dk19-wygoda-bojary-mickiewicza.md) |
| 0291 | Direct3D 11 domyślnym API grafiki playera Windows, Direct3D 12 jako opcja (`-force-d3d12`) | **Accepted** — decyzja właściciela (klik) 2026-11-18 po pomiarze A/B na GTX 1070 (D88 w `docs/11`); wdrożenie agent | 2026-11-18 | [0291-d3d11-domyslne-windows.md](0291-d3d11-domyslne-windows.md) |
| 0292 | kafel `dk8-s8-jeroniki` (+ `bialystok-porosly`): ciągła trasa Białystok → S8 | Proposed (agent dk8-s8-s24, 2026-11-18). Numer nadany przez lidera. | 2026-11-18 | [0292-kafel-dk8-s8-jeroniki-trasa-bialystok-s8.md](0292-kafel-dk8-s8-jeroniki-trasa-bialystok-s8.md) |
| 0293 | ekrany akustyczne: styl z danych (przezroczyste w mieście); pas P-21 zamiast krawężnika przy jezdni A/S | Proposed (agent screens-s24, gałąź `screens-s24`), 2026-11-18. Numer nadany przez lidera. | 2026-11-18 | [0293-ekrany-przezroczyste-i-klin-p21-przy-s8.md](0293-ekrany-przezroczyste-i-klin-p21-przy-s8.md) |
| 0294 | Kamera z fotela: FOV 70° domyślnie, pasek HUD ukryty w widoku z kabiny | **Accepted** — decyzja właściciela (klik) 2026-11-18 (D90 w `docs/11`) po wariantach agenta `cab-view-s24` | 2026-11-18 | [0294-kamera-kabiny-fov70-hud-bez-paska.md](0294-kamera-kabiny-fov70-hud-bez-paska.md) |
| 0295 | P1 z recenzji Knyszyna: dom drewniany Podlasia, przebiegi desek, mozaika pól, cofnięcie zamknięć (knyszyn-p1-s24) | Proposed, 2026-11-18 (agent knyszyn-p1-s24; numer wskazany przez lidera dla zmiany globalnej). | 2026-11-18 | [0295-domy-drewniane-pola-zamkniecia-p1-knyszyn.md](0295-domy-drewniane-pola-zamkniecia-p1-knyszyn.md) |
| 0296 | D84: wnętrze kabiny na PC, polish po recenzji (ziarno plastiku, zmierzch, legendy, kurz, detale kadru) | Proposed (agenci cabin-polish-s23 2026-11-17 i cabin-d84-s24 2026-11-18; numer 0296 nadany przez lidera). Kontekst: `docs/reports/REVIEW-2026-11-17-s23-cabin-pc.md` (wnętrze 4/10), D84, kadr oceny = widok z fotela FOV 70° (ADR 0294). Wszystkie wartości wyglądu `WORKING_VALUE` (brak fotometrii i zdjęć referencyjnych kabiny w repo). | 2026-11-17 | [0296-kabina-polish-zmierzch-ziarno-kurz.md](0296-kabina-polish-zmierzch-ziarno-kurz.md) |
| 0297 | noc ciężarówki: pozycyjne jaśniej + poświata, tablica ciemniej, światło zegarów w kabinie, miękkie cienie kabiny (PC) | Proposed (agent night-truck-s24, 2026-11-18). Kontekst: `docs/reports/REVIEW-2026-11-18-s24-cabin-lights-knyszyn.md` | 2026-11-18 | [0297-noc-ciezarowki-swiatla-tylne-kabina-cienie.md](0297-noc-ciezarowki-swiatla-tylne-kabina-cienie.md) |
| 0298 | Mozaika pól per piksel, ciągłość szwów kafli, pierścienie na płytach skrzyżowań, nasadzenia działek (knyszyn-p2-s24) | Proposed, 2026-11-19 (agent knyszyn-p2-s24; zmiana globalna — generator, shader terenu, import fartucha). | 2026-11-19 | [0298-mozaika-pol-per-piksel-szwy-pierscienie-knyszyn-p2.md](0298-mozaika-pol-per-piksel-szwy-pierscienie-knyszyn-p2.md) |
| 0299 | noc: banding nieba, tryb nocny ekranów kabiny, poświata kierunkowskazów i cofania, zrzuty z playera | Proposed (agent night-polish-s24, 2026-11-19). Kontynuacja ADR 0297 (sekcja „Otwarte”), ADR 0108 (dither High), | 2026-11-19 | [0299-noc-polish-niebo-ekrany-poswiata-kierunkowskazow.md](0299-noc-polish-niebo-ekrany-poswiata-kierunkowskazow.md) |
| 0300 | ekran akustyczny w pasie rampy wiaduktu Kleeberga; GPS i minimapa podążają za streamingiem kafli | Proposed (agent walls-gps-s24, 2026-11-19). Numer nadany przez lidera. | 2026-11-19 | [0300-ekran-na-rampie-wiaduktu-i-gps-za-streamingiem.md](0300-ekran-na-rampie-wiaduktu-i-gps-za-streamingiem.md) |
| 0301 | Audyt pasów na trasie autopilota (Białystok, DK8): pasy z ortofoto jako generowane overrides, szerokość z BDOT nie poniżej standardu | Proposed (agent `lanes-audit-s24`, gałąź `lanes-audit-s24`), 2026-11-19. Scalić po zakończeniu agenta DK19 | 2026-11-19 | [0301-audyt-pasow-trasy-ortofoto-szerokosc-bdot.md](0301-audyt-pasow-trasy-ortofoto-szerokosc-bdot.md) |
| 0302 | GPS: trasa do celu przez wiele kafli streamingu (Białystok → Tykocin / Mońki / S8) | Proposed (agent nav-route-s24, 2026-11-19). Numer nadany przez lidera. | 2026-11-19 | [0302-gps-trasa-przez-wiele-kafli.md](0302-gps-trasa-przez-wiele-kafli.md) |
| 0303 | korytarz Białystok → Tykocin: koniec na Rynku, trasa kontrolna po DW671, naciski osi 10 t z OSM, magenta słupków | Proposed (agent corridor-polish-s24, 2026-11-19). Numer nadany przez lidera. | 2026-11-19 | [0303-korytarz-tykocin-rynek-krawoeznik-naciski-osi.md](0303-korytarz-tykocin-rynek-krawoeznik-naciski-osi.md) |
| 0304 | Szwy P3: qa.seams porównuje 2. przebieg pobocza, rozstaw linii DK65 / Szosy Knyszyńskiej z ortofoto 0,1 m (seams-p3-s24) | Proposed (agent seams-p3-s24, gałąź `seams-p3-s24`), 2026-11-19. Do scalenia przez lidera. | 2026-11-19 | [0304-szwy-p3-pobocza-drugi-przebieg-i-rozstaw-linii-z-ortofoto.md](0304-szwy-p3-pobocza-drugi-przebieg-i-rozstaw-linii-z-ortofoto.md) |
| 0305 | Dom Klattów ze zdjęć właściciela: dom z bali bielony, stara dachówka, ganek, płot (klattow-s24) | Proposed, 2026-11-19 (agent klattow-s24; numer wskazany przez lidera). | 2026-11-19 | [0305-dom-klattow-ze-zdjec-wlasciciela.md](0305-dom-klattow-ze-zdjec-wlasciciela.md) |
| 0306 | D94: szersze pasy, ochrona separatorów i tor zestawu 16,5 m | Accepted — decyzja właściciela i pełna walidacja G3, 2026-11-20. Decyzja właściciela **D94** (docs/11). | 2026-11-20 | [0306-drogi-szersze-d94-tor-zestawu.md](0306-drogi-szersze-d94-tor-zestawu.md) |
| 0307 | most DW671 na Narwi w Tykocinie: znaki B-16 / B-18 w świecie, ostrzeżenie o limicie w GPS i HUD (D91) | Proposed (agent bridge-warn-s24, 2026-11-19). Numer nadany przez lidera. | 2026-11-19 | [0307-most-tykocin-znaki-b16-b18-ostrzezenie-gps-hud.md](0307-most-tykocin-znaki-b16-b18-ostrzezenie-gps-hud.md) |
| 0308 | Drzewa bez „brokułów”: korony z płatów na konarach, atlasy gałązek, topola, drzewa ogrodowe z biblioteki (trees-s24) | Proposed, 2026-11-19 (agent trees-s24; numer zarezerwowany przez lidera). | 2026-11-19 | [0308-drzewa-korony-z-platow-i-galazek.md](0308-drzewa-korony-z-platow-i-galazek.md) |
| 0309 | Spójne budżety pamięci streamingu PC | wdrożone w gałęzi `tier-budget-cli`, do integracji przez lidera, 2026-11-19. | 2026-11-19 | [0309-spojne-budzety-pamieci-streamingu-pc.md](0309-spojne-budzety-pamieci-streamingu-pc.md) |
| 0310 | Końcowe przycinanie barier i P-10 do nawierzchni | przyjęta w gałęzi guardrail-zebra-cli; walidacja playera po integracji. | 2026-11-19 | [0310-guardrail-zebra-surface-safety.md](0310-guardrail-zebra-surface-safety.md) |
| 0311 | Far-field poza korytarzem streamingu | Accepted (implementacja źródłowa, 2026-11-19); walidacja Windows/obrazu po przebudowie otwarta. | 2026-11-19 | [0311-far-field-building-streaming-ownership.md](0311-far-field-building-streaming-ownership.md) |
| 0312 | Sterowanie PC: limit przyspieszenia bocznego, progresywny klawisz, lusterko klasy II za naczepą | przyjęta w gałęzi `drive-feel-s24` (D93 pkt 3). Ocena odczucia przez właściciela otwarta. | 2026-11-20 | [0312-sterowanie-pc-limit-boczny-onset-klawisza-lusterko-za-naczepa.md](0312-sterowanie-pc-limit-boczny-onset-klawisza-lusterko-za-naczepa.md) |
| 0313 | Głośność kabiny −18 LUFS: szyna słuchacza z kalibracją z pomiaru i limiterem | Proposed (agent audio-lufs-s24, gałąź `audio-lufs-s24`), 2026-11-20. Numer: 0311 zajęty na main (dwa pliki: | 2026-11-20 | [0313-glosnosc-kabiny-18-lufs.md](0313-glosnosc-kabiny-18-lufs.md) |
| 0314 | Kafel bialystok-krywlany (ADR 0278 kafel 4): domknięcie trasy C ↔ Dojlidy przez DK19 | Proposed (krywlany-s24, 2026-11-20; numer 0314 — następny wolny po 0313 z HANDOVER.md; do przyjęcia przez lidera | 2026-11-20 | [0314-kafel-bialystok-krywlany.md](0314-kafel-bialystok-krywlany.md) |
| 0315 | korytarz DK8 na północ: Białystok → węzeł Wasilków → w stronę Korycina | Proposed (agent s8-north-s24, 2026-11-20). 0314 = krywlany (scalony), więc 0315 jest wolny. | 2026-11-20 | [0315-dk8-polnoc-wasilkow-korycin.md](0315-dk8-polnoc-wasilkow-korycin.md) |
| 0316 | Dachówka ceramiczna (esówka, karpiówka, zakładkowa) i rzędy płotów działek (roof-tiles-s24) | Proposed, 2026-11-20 (agent roof-tiles-s24; numer wg HANDOVER „Ostatni przydzielony ADR” + gałęzie 0314 / 0315). | 2026-11-20 | [0316-dachowka-ceramiczna-i-ploty-dzialek.md](0316-dachowka-ceramiczna-i-ploty-dzialek.md) |
| 0317 | kontekst sąsiadów kafla z danych authored (D95) | przyjęte w zakresie zadania neighbour-ctx-cli. | 2026-11-20 | [0317-authored-neighbour-context.md](0317-authored-neighbour-context.md) |
| 0318 | Woda: Narew pod mostem w Tykocinie i korytarz DW671 | Proposed (agent water-tykocin-s24, gałąź `water-tykocin-s24`), 2026-11-21. Do scalenia przez lidera. | 2026-11-21 | [0318-woda-narew-korytarz-dw671.md](0318-woda-narew-korytarz-dw671.md) |
| 0319 | Skośny koniec łańcucha drogi na szwie kafla | Proposed (seam-knw-s24, 2026-11-21). Powiązane: 0224 (seams.py), 0233 (seam_section), 0275 (seam_taper), | 2026-11-21 | [0319-skosny-koniec-lancucha-na-szwie.md](0319-skosny-koniec-lancucha-na-szwie.md) |
| 0320 | obiekty charakterystyczne miasteczek: most kratownicowy na Narwi, pomnik króla w Knyszynie, Rynek w Tykocinie | Proposed (agent landmarks-s24, 2026-11-21). Numer nadany przez lidera. | 2026-11-21 | [0320-obiekty-charakterystyczne-tykocin-knyszyn.md](0320-obiekty-charakterystyczne-tykocin-knyszyn.md) |
| 0321 | Teren pod rowem, zapora krawędzi pod wiaduktem, szuwary poza chodnikami, barwa Narwi | Proposed (agent world-fix2-s24, gałąź `world-fix2-s24`), 2026-11-21. Do scalenia przez lidera. | 2026-11-21 | [0321-dno-rowu-zapora-pod-wiaduktem-szuwary-woda-narwi.md](0321-dno-rowu-zapora-pod-wiaduktem-szuwary-woda-narwi.md) |
| 0322 | Łaty asfaltu, łamane koleiny, wspólna bariera bliźniaczych pomostów | propozycja (numer nada lider). | — | [0322-laty-koleiny-blizniacze-pomosty.md](0322-laty-koleiny-blizniacze-pomosty.md) |
| 0323 | Nawierzchnia z życiem: kostka Tykocina, łaty, zalewki, spękania, koleiny ronda, bariery | propozycja (gałąź `road-surface-s24`, nie scalone). Źródło: krytyk fala 6 | — | [0323-nawierzchnia-z-zyciem.md](0323-nawierzchnia-z-zyciem.md) |
| 0324 | Narew jako rzeka, trzcina w kępach, pobocza i rowy z życiem, słupki U-1a, skraj lasu | Proposed (agent banks-verges-s24, gałąź `banks-verges-s24`), 2026-11-22. Do scalenia przez lidera. | 2026-11-22 | [0324-narew-trzcina-pobocza-rowy-u1a-skraj-lasu.md](0324-narew-trzcina-pobocza-rowy-u1a-skraj-lasu.md) |
| 0325 | figura króla w Knyszynie i bruk Placu Czarnieckiego w Tykocinie | Proposed (agent monuments-s24, 2026-11-21). Numer nadany przez lidera. | 2026-11-21 | [0325-pomnik-krola-knyszyn-bruk-placu-czarnieckiego.md](0325-pomnik-krola-knyszyn-bruk-placu-czarnieckiego.md) |
| 0326 | brama z OSM stoi na własnej drodze, nie w poprzek sąsiedniej jezdni | Accepted (agent fix-b4-s24, 2026-11-22). Numer nadany przez lidera. | 2026-11-22 | [0326-brama-osm-tylko-na-wlasnej-drodze.md](0326-brama-osm-tylko-na-wlasnej-drodze.md) |
| 0327 | Budżet trójkątów kafla C po fali 7: decymacja spękań, margines 1,99 -> 2,00 M | propozycja (gałąź `budget-w7-s24`, nie scalone). Źródło: 4 czerwone testy budżetu po fali 7 (ADR 0323-0326). | — | [0327-budzet-trojkatow-C-po-fali-7.md](0327-budzet-trojkatow-C-po-fali-7.md) |
| 0328 | Głos nawigacji GPS „Kamion GPS” (ElevenLabs Voice Design + TTS) i odtwarzacz w kabinie | propozycja (gałąź `gps-voice-s24`, nie scalone). Zgoda właściciela: 2026-11-23 (czat z liderem) — jeden głos z | 2026-11-23 | [0328-glos-gps-kamion-gps.md](0328-glos-gps-kamion-gps.md) |
| 0329 | Głos GPS: ducking, wyłącznik, „cel” tylko na miejscu, bez podwójnego „na rondzie” | propozycja (gałąź `gps-polish-s24`, nie scalone). Uzupełnia ADR 0328 (właściciel zaakceptował głos, D97). | — | [0329-gps-ducking-wylacznik-cel-rondo.md](0329-gps-ducking-wylacznik-cel-rondo.md) |
| 0330 | Brzeg na ciągłej odległości, jeden rów na stronę, most w Tykocinie z kabiny, dal lasu z perspektywą powietrzną | Proposed (agent banks2-s24, gałąź `banks2-s24`), 2026-11-24. Do scalenia przez lidera. | 2026-11-24 | [0330-brzeg-ciagly-row-jeden-most-tykocin-dal-lasu.md](0330-brzeg-ciagly-row-jeden-most-tykocin-dal-lasu.md) |
| 0331 | twarz króla w Knyszynie (rzeźba głowy) i kamery kontrolne pomnika z ulicy | Proposed (agent monument2-s24, 2026-11-24). Rozwija ADR 0325 §1 i §5 („twarz geometryczna, maska z bliska”). | 2026-11-24 | [0331-twarz-krola-knyszyn-kamery-pomnika.md](0331-twarz-krola-knyszyn-kamery-pomnika.md) |
| 0332 | Horyzont: perspektywa powietrzna chmur i dali zamiast białego pasa mgły | Proposed (agent haze-s24, gałąź `haze-s24`), 2026-11-24. Do scalenia przez lidera. | 2026-11-24 | [0332-horyzont-perspektywa-powietrzna-chmur-i-dali.md](0332-horyzont-perspektywa-powietrzna-chmur-i-dali.md) |
| 0333 | Płynność PC: sonda obciążenia systemu, opt-out z power throttlingu Windows, przejazdy bramkowe bez ramki | **Proposed** (agent pacing-s24, rendering-perf, 24.11.2026; wdrożenie w gałęzi `pacing-s24`). Powiązane: D69 (bramka 3: ≤ 12 klatek > 40 ms na | — | [0333-pomiar-plynnosci-sonda-obciazenia-systemu.md](0333-pomiar-plynnosci-sonda-obciazenia-systemu.md) |
| 0334 | Mozaika upraw lata: użycia pasów z własnym albedo, wąskie podłużne działki, miedze z krzewami | Proposed, 2026-11-24 (agent fields-s24; zmiana globalna — shader terenu, generator roślinności). | 2026-11-24 | [0334-mozaika-upraw-lata-miedze.md](0334-mozaika-upraw-lata-miedze.md) |
| 0335 | Łaty asfaltu w czterech rodzajach, tylko na asfalcie; ton asfaltu na km, ślady kół, olej, piasek przy krawędzi | propozycja (gałąź `patches2-s24`, nie scalone). Źródło: krytyk build #5 (`artifacts/critic-s24-build5/CRITIC.md`, | — | [0335-laty-rodzaje-ton-asfaltu-przebarwienia.md](0335-laty-rodzaje-ton-asfaltu-przebarwienia.md) |
| 0336 | Elewacje małomiasteczkowe Tykocina: stolarka okienna ze szprosami, nadproża, cokoły i zróżnicowanie dachów | Proposed (agent `neon-tykocin-facades-s24`, gałąź `neon-tykocin-facades-s24`), 2026-11-24. Do scalenia przez lidera. | 2026-11-24 | [0336-elewacje-tykocina-okna-cokoly-dachy.md](0336-elewacje-tykocina-okna-cokoly-dachy.md) |
| 0337 | Rekwizyty uliczne: ławki z otwartymi nogami na terenie i czytelne słupki znaków (krytyk build #5, pkt 10) | Proposed (agent `neon-props-s24`, 2026-11-24). Numer zarezerwowany przez lidera. | 2026-11-24 | [0337-props-grounded-benches-sign-posts.md](0337-props-grounded-benches-sign-posts.md) |
| 0338 | mur oporowy wykopu DK8 pod rondem Szymańskiego (kafel `bialystok-kleeberga`): dylatacje, zacieki, cokół — samą teksturą, bez trójkątów | PROPOSED (2026-11-24, agent `mistral-wall-s24`, gałąź `mistral-wall-s24`; numer zarezerwowany przez lidera) | 2026-11-24 | [0338-retaining-wall-cutting-kleeberga.md](0338-retaining-wall-cutting-kleeberga.md) |
| 0339 | Las: wysokość, luki, młodniki i linia koron z modelu pokrycia terenu (NMPT GUGiK) | Proposed (agent world-builder, gałąź `forest-height-s24`), 2026-11-24. Do scalenia przez lidera. | 2026-11-24 | [0339-las-wysokosc-i-struktura-z-nmpt.md](0339-las-wysokosc-i-struktura-z-nmpt.md) |
| 0340 | Lusterka (D70): „biała płyta” to ściana kabiny, nie firanka; okienka jako szkło w obudowie; kurz przy kącie ślizgowym | Proposed, 2026-11-24 (agent mirrors-trailer-s24, gałąź `mirrors-trailer-s24`). Zmiana dotyka wspólnego shadera | 2026-11-24 | [0340-lusterka-okienka-szklo-w-obudowie-kurz-slizgowy.md](0340-lusterka-okienka-szklo-w-obudowie-kurz-slizgowy.md) |
| 0341 | Szyba z kabiny: odbicie deski z „oka lustrzanego”, maska brudu i łuki wycieraczek | Proposed (rendering-perf, windscreen-s24, 2026-11-24; numer nadany przez lidera). Źródło: krytyk | 2026-11-24 | [0341-szyba-kabiny-odbicie-deski-brud-wycieraczki.md](0341-szyba-kabiny-odbicie-deski-brud-wycieraczki.md) |
| 0342 | Lusterka na PC: MSAA tekstury, wysokość tekstury od okienka, przełącznik cieni | Proposed, 2026-11-24 (agent mirror-res-s24, gałąź `mirror-res-s24`). Zamyka otwarty pkt 1-2 ADR 0340 i P2-5 z ADR 0265. | 2026-11-24 | [0342-lusterka-pc-msaa-rozdzielczosc-okienka-cienie.md](0342-lusterka-pc-msaa-rozdzielczosc-okienka-cienie.md) |
| 0343 | Bok kabiny TRAKT: przetłoczenia, rynienka, kratka, kierunkowskaz boczny, żebra owiewki, brud boczny | Proposed, 2026-11-24 (agent cab-side-s24, gałąź `cab-side-s24`). Zmiana modelu i tekstur zewnętrza ciągnika — | 2026-11-24 | [0343-bok-kabiny-trakt-detal.md](0343-bok-kabiny-trakt-detal.md) |
| 0344 | Deska rozdzielcza kabiny TRAKT: jasne przedmioty kierowcy dla fizycznego odbicia w przedniej szybie | Proposed (`neon-dash-items-s24`, 2026-11-24; numer zarezerwowany przez lidera). | 2026-11-24 | [0344-deska-kabiny-jasne-przedmioty-odbicie-w-szybie.md](0344-deska-kabiny-jasne-przedmioty-odbicie-w-szybie.md) |
| 0345 | Nagranie przejazdu do publikacji: dźwięk gry zapisywany przez grę (`-record_audio`), obraz ffmpeg ddagrab | **Proposed** (agent recorder-s24, gameplay-ui, 24.11.2026; gałąź `recorder-s24`). Powiązane: ADR 0286 (`-audio_capture`, | — | [0345-nagranie-przejazdu-dzwiek-gry-wav.md](0345-nagranie-przejazdu-dzwiek-gry-wav.md) |
| 0346 | Bele słomy i sianokiszonki na polach mozaiki 0334 | Proposed, 2026-11-24 (neon-bales-s24; zamyka otwarty punkt ADR 0334: „bele słomy na ściernisku po prasowaniu — brak modelu”). | 2026-11-24 | [0346-bele-slomy-sianokiszonki-na-polach.md](0346-bele-slomy-sianokiszonki-na-polach.md) |
| 0347 | Skrajnia jezdni dla drzew liczona z zmierzonej siatki biblioteki (tree-clearance-s24) | Proposed, 2026-11-25 (agent tree-clearance-s24). Zastępuje §4 ADR 0308 (promienie nominalne). | 2026-11-25 | [0347-skrajnia-drzew-z-zmierzonej-siatki.md](0347-skrajnia-drzew-z-zmierzonej-siatki.md) |
| 0348 | Okna i fasady domów wiejskich / Tykocina (wnęka 8–12 cm, rama 3D, parapet, odbicie nieba, cokół, 2–3 odcienie tynku) oraz warianty płotów bez powtarzalnego żółtego płotka | Proposed (agent `neon-windows-s24`, gałąź `neon-windows-s24`), 2026-11-25. Do scalenia przez lidera. | 2026-11-25 | [0348-okna-fasady-wiejskie-tykocin-ploty.md](0348-okna-fasady-wiejskie-tykocin-ploty.md) |
| 0349 | Ulica wiejska na DW671: chodniki przy krawężniku czytane z ortofoto (village-street-s24) | Proposed, 2026-11-25 (agent village-street-s24). | 2026-11-25 | [0349-ulica-wiejska-chodniki-z-ortofoto.md](0349-ulica-wiejska-chodniki-z-ortofoto.md) |
| 0350 | Wysokość trasy z jezdni (nie z terenu pod nią) i start autopilota trasy z punktu spawnu (spawn-flip-s24) | Proposed, 2026-11-25 (agent spawn-flip-s24). Numer do potwierdzenia przez lidera (równoległe ADR). | 2026-11-25 | [0350-trasa-na-jezdni-i-start-autopilota.md](0350-trasa-na-jezdni-i-start-autopilota.md) |
| 0351 | Przewody WN: wieże dalekiego planu tylko na liniach WN i zawsze z przewodami; zmapowane wieże jako podpory w kaflu | Proposed, 2026-11-26 (agent hv-wires-s24). Numer do potwierdzenia przez lidera. | 2026-11-26 | [0351-przewody-wn-wieze-dalekiego-planu-i-podpory-na-linii.md](0351-przewody-wn-wieze-dalekiego-planu-i-podpory-na-linii.md) |
| 0352 | Drzewa: blaszki per gatunek także w zestawie działek, wariacja per drzewo, miękkie cieniowanie koron, dąb (tree-species-s24) | Proposed, 2026-11-27 (agent tree-species-s24; numer zarezerwowany przez lidera). | 2026-11-27 | [0352-drzewa-gatunki-tint-per-drzewo-dab.md](0352-drzewa-gatunki-tint-per-drzewo-dab.md) |
| 0353 | visual-qa: prawdziwi sąsiedzi za zamkniętymi szwami kafla (szlaban w osi drogi tylko w zrzutach) | Proposed, 2026-11-26 (agent world-edge-s24). Numer do potwierdzenia przez lidera (równoległe ADR). | 2026-11-26 | [0353-visual-qa-sasiedzi-za-zamknietymi-szwami.md](0353-visual-qa-sasiedzi-za-zamknietymi-szwami.md) |
| 0354 | Daleki plan jako pierścień za wczytanymi kaflami (przycinanie na piksel, własność najbliższego kafla) | Proposed, 2026-11-26 (agent horizon-ring-s24). Numer do potwierdzenia przez lidera (równoległe ADR). | 2026-11-26 | [0354-daleki-plan-pierscien-za-wczytanymi-kaflami.md](0354-daleki-plan-pierscien-za-wczytanymi-kaflami.md) |
| 0355 | Wycieraczki i pisk hamulca serwisowego | proposed (codex-audio-wipers-s24, 2026-11-27). | 2026-11-27 | [0355-wycieraczki-i-pisk-hamulca-serwisowego.md](0355-wycieraczki-i-pisk-hamulca-serwisowego.md) |
| 0356 | Źródła danych mapy KNAV | do odbioru przez lidera, 2026-11-29. Zakres R-P1-1 dla KNAV. Powiązane ADR 0003, 0076, 0230, 0271 i 0274. | 2026-11-29 | [0356-knav-zrodla-osm-bdot10k.md](0356-knav-zrodla-osm-bdot10k.md) |
| 0357 | S19 po otwarciu i dojazd DK65 do Krynic | do odbioru przez lidera | 2026-12-02 | [0357-etap7-otwarcie-s19.md](0357-etap7-otwarcie-s19.md) |
| 0358 | Skrajnia projektowa i dostęp HGV w grafie | do odbioru przez lidera | 2026-12-02 | [0358-skrajnia-i-dostep-hgv.md](0358-skrajnia-i-dostep-hgv.md) |
| 0359 | dopasowanie terenu do przyziemi regionu C | proponowany, 2026-12-03. B-035, runda 2. Powiązane ADR 0012, 0185, 0196, 0238 i 0242. | 2026-12-03 | [0359-przyziemia-regionu-c.md](0359-przyziemia-regionu-c.md) |
| 0360 | Ścisły audyt KRTG z przypiętym PBF | proponowany, 2026-12-05. Bloker buildu #12. Uzupełnia ADR 0150 i 0358 oraz §5 procedury BUILD-12. | 2026-12-05 | [0360-krtg-audyt-przypietego-pbf.md](0360-krtg-audyt-przypietego-pbf.md) |
| 0361 | 0361 — Kafel Białystok Skorupy | ⚠ brak statusu | — | [0361-kafel-bialystok-skorupy.md](0361-kafel-bialystok-skorupy.md) |
| 0362 | 0362 — Dojlidy-Kolonia | ⚠ brak statusu | — | [0362-kafel-bialystok-dojlidy-kolonia.md](0362-kafel-bialystok-dojlidy-kolonia.md) |
| 0363 | 0363. Kafel Białystok – Antoniuk | ⚠ brak statusu | — | [0363-kafel-bialystok-antoniuk.md](0363-kafel-bialystok-antoniuk.md) |
| 0364 | 0364 — Kafel Białystok Sienkiewicza | ⚠ brak statusu | — | [0364-kafel-bialystok-sienkiewicza.md](0364-kafel-bialystok-sienkiewicza.md) |
| 0365 | 0365 — Białystok Bema, pole (−1, −2) | ⚠ brak statusu | — | [0365-kafel-bialystok-bema.md](0365-kafel-bialystok-bema.md) |
| 0366 | 0366 — Białystok Piaski, pole (0, −2) | ⚠ brak statusu | — | [0366-kafel-bialystok-piaski.md](0366-kafel-bialystok-piaski.md) |
| 0367 | 0367 — Kafel Białystok Pieczurki | ⚠ brak statusu | — | [0367-kafel-bialystok-pieczurki.md](0367-kafel-bialystok-pieczurki.md) |
| 0368 | 0368 — Białystok, Bagnówka (2,0) | ⚠ brak statusu | — | [0368-kafel-bialystok-bagnowka.md](0368-kafel-bialystok-bagnowka.md) |
| 0369 | Starosielce Zachód, połączenie z Elewatorską | ⚠ brak statusu | — | [0369-kafel-bialystok-starosielce-zachod.md](0369-kafel-bialystok-starosielce-zachod.md) |
| 0370 | Kafel Białystok Dojlidy Górne | do odbioru lidera. Kafel nr 10, fala miejska 2. | — | [0370-kafel-bialystok-dojlidy-gorne.md](0370-kafel-bialystok-dojlidy-gorne.md) |
| 0371 | Kafel Białystok Dojlidy–Stoczni Gdańskiej | PROPOSED, odbiór lidera. | — | [0371-kafel-bialystok-dojlidy-stoczni.md](0371-kafel-bialystok-dojlidy-stoczni.md) |
| 0372 | kafel Białystok Dojlidy / Zabłudowska | ⚠ brak statusu | — | [0372-kafel-bialystok-dojlidy-zabludowska.md](0372-kafel-bialystok-dojlidy-zabludowska.md) |
| 0373 | kafel Białystok Pieczurki–Grabówka | proponowany. Siatka (3, −1), pole 13, fala miejska 2. | — | [0373-kafel-bialystok-pieczurki-grabowka.md](0373-kafel-bialystok-pieczurki-grabowka.md) |
| 0374 | Białystok Bacieczki Północ | proponowany. Kafel 14, fala miejska 2. Powiązane ADR 0203, 0206, 0209, 0219, 0275 i 0295. | — | [0374-kafel-bialystok-bacieczki-polnoc.md](0374-kafel-bialystok-bacieczki-polnoc.md) |
| 0375 | Białystok, Zawady Zachód | ⚠ brak statusu | — | [0375-kafel-bialystok-zawady-zachod.md](0375-kafel-bialystok-zawady-zachod.md) |
| 0376 | Krywlany i Olmonty | ⚠ brak statusu | — | [0376-kafel-bialystok-krywlany-olmonty.md](0376-kafel-bialystok-krywlany-olmonty.md) |
| 0377 | 0377 — Białystok Dojlidy / Izabelin | ⚠ brak statusu | — | [0377-kafel-bialystok-dojlidy-izabelin.md](0377-kafel-bialystok-dojlidy-izabelin.md) |
| 0378 | Bagnówka / Sowlany | ⚠ brak statusu | — | [0378-kafel-bialystok-bagnowka-sowlany.md](0378-kafel-bialystok-bagnowka-sowlany.md) |
| 0379 | 0379 — Bacieczki / Dobrzyniewo | ⚠ brak statusu | — | [0379-kafel-bialystok-bacieczki-dobrzyniewo.md](0379-kafel-bialystok-bacieczki-dobrzyniewo.md) |
| 0380 | Białystok, Dojlidy / Solniczki | ⚠ brak statusu | — | [0380-kafel-bialystok-dojlidy-solniczki.md](0380-kafel-bialystok-dojlidy-solniczki.md) |
| 0381 | Kafel Białystok Starosielce / Klepacze | ⚠ brak statusu | — | [0381-kafel-bialystok-starosielce-klepacze.md](0381-kafel-bialystok-starosielce-klepacze.md) |
| 0382 | Białystok, Bacieczki / Leńce | ⚠ brak statusu | — | [0382-kafel-bialystok-bacieczki-lence.md](0382-kafel-bialystok-bacieczki-lence.md) |
| 0383 | kafel DW676 Supraśl 01 | proponowany. Odbiór po stronie lidera etapu 4. | — | [0383-kafel-dw676-suprasl-01.md](0383-kafel-dw676-suprasl-01.md) |
| 0384 | Kafel DW676 od Jaroszówki do Ogrodniczek | ⚠ brak statusu | — | [0384-kafel-dw676-suprasl-02.md](0384-kafel-dw676-suprasl-02.md) |
| 0385 | DW676 w kaflu Supraśl 03 | proponowany. Odbiór etapu 4 prowadzi lider. Powiązane ADR 0203 i 0209. | — | [0385-kafel-dw676-suprasl-03.md](0385-kafel-dw676-suprasl-03.md) |
| 0386 | Podlaskie 104-096, pilot DK19 | ⚠ brak statusu | — | [0386-kafel-podlaskie-104-096.md](0386-kafel-podlaskie-104-096.md) |
| 0387 | DK19 przez podlaskie-104-095 | ⚠ brak statusu | — | [0387-kafel-podlaskie-104-095.md](0387-kafel-podlaskie-104-095.md) |
| 0388 | DK19 na polu podlaskie-105-095 | ⚠ brak statusu | — | [0388-podlaskie-105-095.md](0388-podlaskie-105-095.md) |
| 0389 | DK19 w podlaskie-105-094 | ⚠ brak statusu | — | [0389-podlaskie-105-094.md](0389-podlaskie-105-094.md) |
| 0390 | DK19 w podlaskie-105-093 | ⚠ brak statusu | — | [0390-kafel-podlaskie-105-093.md](0390-kafel-podlaskie-105-093.md) |
| 0391 | Zabłudów, DK19 i włączenie DW685 | ⚠ brak statusu | — | [0391-podlaskie-106-093-zabludow.md](0391-podlaskie-106-093-zabludow.md) |
| 0392 | 0392 — Zabłudów, DK19 i DW685 na polu 106-092 | ⚠ brak statusu | — | [0392-podlaskie-106-092.md](0392-podlaskie-106-092.md) |
| 0393 | 0393 — Podlaskie 106-091, DK19 na południe od Zabłudowa | ⚠ brak statusu | — | [0393-podlaskie-106-091.md](0393-podlaskie-106-091.md) |
| 0394 | DK19 na kaflu podlaskie-106-090 | ⚠ brak statusu | — | [0394-podlaskie-106-090.md](0394-podlaskie-106-090.md) |
| 0395 | DK19, podlaskie-105-090 | ⚠ brak statusu | — | [0395-podlaskie-105-090.md](0395-podlaskie-105-090.md) |
| 0396 | podlaskie-105-089, DK19 przy północno-zachodnim narożniku | ⚠ brak statusu | — | [0396-podlaskie-105-089.md](0396-podlaskie-105-089.md) |
| 0397 | DK19 w podlaskie-104-089 | ⚠ brak statusu | — | [0397-podlaskie-104-089.md](0397-podlaskie-104-089.md) |
| 0398 | Ryboły, DK19 przez podlaskie-104-088 | ⚠ brak statusu | — | [0398-podlaskie-104-088.md](0398-podlaskie-104-088.md) |
| 0399 | 0399. Podlaskie 104-087, Ryboły i skraj Wojszek | ⚠ brak statusu | — | [0399-region-podlaskie-104-087.md](0399-region-podlaskie-104-087.md) |
| 0400 | podlaskie-103-087, DK19 | ⚠ brak statusu | — | [0400-podlaskie-103-087.md](0400-podlaskie-103-087.md) |
| 0401 | DK19 przez Wojszki i Ploski | ⚠ brak statusu | — | [0401-podlaskie-103-086.md](0401-podlaskie-103-086.md) |
| 0402 | Podlaskie 103-085, DK19 | ⚠ brak statusu | — | [0402-region-podlaskie-103-085.md](0402-region-podlaskie-103-085.md) |
| 0403 | 0403 — Deniski, DK19 i S19 (podlaskie-102-085) | ⚠ brak statusu | — | [0403-podlaskie-102-085.md](0403-podlaskie-102-085.md) |
| 0404 | 0404. Chraboły, dwie jezdnie S19 na polu podlaskie-102-084 | ⚠ brak statusu | — | [0404-podlaskie-102-084.md](0404-podlaskie-102-084.md) |
| 0405 | Podlaskie 102-083, Haćki i Chraboły | ⚠ brak statusu | — | [0405-podlaskie-102-083.md](0405-podlaskie-102-083.md) |
| 0406 | S8 w polu podlaskie-070-090 | ⚠ brak statusu | — | [0406-podlaskie-070-090.md](0406-podlaskie-070-090.md) |
| 0407 | Podlaskie 070-089, S8 i Zambrów | ⚠ brak statusu | — | [0407-podlaskie-070-089.md](0407-podlaskie-070-089.md) |
| 0408 | podlaskie-069-089, S8 i DK66 | ⚠ brak statusu | — | [0408-podlaskie-069-089.md](0408-podlaskie-069-089.md) |
| 0409 | S8 przez Sędziwuje, podlaskie-069-088 | ⚠ brak statusu | — | [0409-podlaskie-069-088.md](0409-podlaskie-069-088.md) |
| 0410 | Krajewo-Korytki, S8 od północy do zachodniego szwu | ⚠ brak statusu | — | [0410-podlaskie-069-087.md](0410-podlaskie-069-087.md) |
| 0411 | S8 przez Ostrożne, podlaskie-068-087 | ⚠ brak statusu | — | [0411-podlaskie-068-087.md](0411-podlaskie-068-087.md) |
| 0412 | Ostrożne, narożnik S8 w podlaskie-068-086 | ⚠ brak statusu | — | [0412-podlaskie-068-086.md](0412-podlaskie-068-086.md) |
| 0413 | S8 w Żabikowie i Ostrożnem | ⚠ brak statusu | — | [0413-podlaskie-067-086.md](0413-podlaskie-067-086.md) |
| 0414 | 0414 — S8 w Żabikowie, podlaskie-067-085 | ⚠ brak statusu | — | [0414-podlaskie-067-085.md](0414-podlaskie-067-085.md) |
| 0415 | S8, Szumowo, podlaskie-066-085 | ⚠ brak statusu | — | [0415-podlaskie-066-085.md](0415-podlaskie-066-085.md) |
| 0416 | S8 podlaskie-066-084, karta 31 | ⚠ brak statusu | — | [0416-podlaskie-066-084.md](0416-podlaskie-066-084.md) |
| 0417 | Wyszomierz Wielki, S8 | ⚠ brak statusu | — | [0417-podlaskie-065-084.md](0417-podlaskie-065-084.md) |
| 0418 | Podlaskie 064-084, S8 i Radwany-Zaorze | ⚠ brak statusu | — | [0418-podlaskie-064-084.md](0418-podlaskie-064-084.md) |
| 0419 | S8 podlaskie-064-083, granica województw | ⚠ brak statusu | — | [0419-podlaskie-064-083.md](0419-podlaskie-064-083.md) |
| 0420 | Podlaskie 064-082, przejście S8 przez narożnik | ⚠ brak statusu | — | [0420-podlaskie-064-082.md](0420-podlaskie-064-082.md) |
| 0421 | Choroszcz i zachodni skraj S19 | ⚠ brak statusu | — | [0421-podlaskie-095-099.md](0421-podlaskie-095-099.md) |
| 0422 | Rajsk i S19, podlaskie-101-083 | ⚠ brak statusu | — | [0422-podlaskie-101-083.md](0422-podlaskie-101-083.md) |
| 0423 | S19 przy Rajsku, podlaskie-101-082 | ⚠ brak statusu | — | [0423-podlaskie-101-082.md](0423-podlaskie-101-082.md) |
| 0424 | S19 na wysokości Haciek, podlaskie-102-082 | ⚠ brak statusu | — | [0424-podlaskie-102-082.md](0424-podlaskie-102-082.md) |
| 0425 | Proniewicze, podlaskie-102-081 | ⚠ brak statusu | — | [0425-podlaskie-102-081.md](0425-podlaskie-102-081.md) |
| 0426 | S19 Bielsk Podlaski i Proniewicze | ⚠ brak statusu | — | [0426-podlaskie-102-080.md](0426-podlaskie-102-080.md) |
| 0427 | S19 pod Bielskiem Podlaskim, podlaskie-101-080 | ⚠ brak statusu | — | [0427-podlaskie-101-080.md](0427-podlaskie-101-080.md) |
| 0428 | S19 przy Augustowie i DW659 | ⚠ brak statusu | — | [0428-podlaskie-101-079.md](0428-podlaskie-101-079.md) |
| 0429 | S19 i DK66 na południe od podlaskie-101-079 | ⚠ brak statusu | — | [0429-podlaskie-101-078.md](0429-podlaskie-101-078.md) |
| 0430 | Piliki, S19 z północy na zachód | ⚠ brak statusu | — | [0430-piliki-s19.md](0430-piliki-s19.md) |
| 0431 | Piliki, S19 przez podlaskie-100-077 | ⚠ brak statusu | — | [0431-piliki-s19.md](0431-piliki-s19.md) |
| 0432 | S19 przez podlaskie-100-076 | ⚠ brak statusu | — | [0432-podlaskie-100-076.md](0432-podlaskie-100-076.md) |
| 0433 | 0433 — Knorydy, S19 z północy na zachód | ⚠ brak statusu | — | [0433-podlaskie-100-075-knorydy.md](0433-podlaskie-100-075-knorydy.md) |
| 0434 | S19 na kaflu podlaskie-099-075 | ⚠ brak statusu | — | [0434-podlaskie-099-075.md](0434-podlaskie-099-075.md) |
| 0435 | S19 przez Starowieś, podlaskie-099-074 | ⚠ brak statusu | — | [0435-podlaskie-099-074.md](0435-podlaskie-099-074.md) |
| 0436 | podlaskie-099-073, zjazd z S19 na DK19 | ⚠ brak statusu | — | [0436-podlaskie-099-073.md](0436-podlaskie-099-073.md) |
| 0437 | Boćki i Dubno, podlaskie-099-072 | ⚠ brak statusu | — | [0437-podlaskie-099-072.md](0437-podlaskie-099-072.md) |
| 0438 | Boćki, podlaskie-098-072 | ⚠ brak statusu | — | [0438-podlaskie-098-072.md](0438-podlaskie-098-072.md) |
| 0439 | Boćki, podlaskie-098-071 | ⚠ brak statusu | — | [0439-podlaskie-098-071.md](0439-podlaskie-098-071.md) |
| 0440 | Podlaskie 098-070, S19 i lokalna trasa kontrolna | ⚠ brak statusu | — | [0440-podlaskie-098-070.md](0440-podlaskie-098-070.md) |
| 0441 | podlaskie-098-069, S19 i Wandalin | ⚠ brak statusu | — | [0441-podlaskie-098-069.md](0441-podlaskie-098-069.md) |
| 0442 | Wygonowo i Wandalinek, podlaskie-097-069 | ⚠ brak statusu | — | [0442-podlaskie-097-069.md](0442-podlaskie-097-069.md) |
| 0443 | S19 Wygonowo, podlaskie-097-068 | ⚠ brak statusu | — | [0443-podlaskie-097-068.md](0443-podlaskie-097-068.md) |
| 0444 | S19 w rejonie Osmoli | ⚠ brak statusu | — | [0444-podlaskie-096-068.md](0444-podlaskie-096-068.md) |
| 0445 | Osmola i Hornowo, podlaskie-096-067 | ⚠ brak statusu | — | [0445-podlaskie-096-067.md](0445-podlaskie-096-067.md) |
| 0446 | zamknięta S19 w Malewicach | ⚠ brak statusu | — | [0446-podlaskie-095-067.md](0446-podlaskie-095-067.md) |
| 0447 | Żurobice i Jasienówka, podlaskie-095-066 | ⚠ brak statusu | — | [0447-podlaskie-095-066.md](0447-podlaskie-095-066.md) |
| 0448 | Żurobice, przerwa w ciągłości S19 | ⚠ brak statusu | — | [0448-podlaskie-094-066.md](0448-podlaskie-094-066.md) |
| 0449 | DK19 na zachód od Żurobic, podlaskie-094-065 | ⚠ brak statusu | — | [0449-podlaskie-094-065.md](0449-podlaskie-094-065.md) |
| 0450 | Żurobice, podlaskie-093-065 | ⚠ brak statusu | — | [0450-podlaskie-093-065.md](0450-podlaskie-093-065.md) |
| 0451 | Wiercień Duży, DK19 między 093-065 i 093-063 | ⚠ brak statusu | — | [0451-wiercien-duzy-dk19.md](0451-wiercien-duzy-dk19.md) |
| 0452 | DK19 przez podlaskie-093-063 | ⚠ brak statusu | — | [0452-podlaskie-093-063.md](0452-podlaskie-093-063.md) |
| 0453 | DK19 przez Leszczkę i Laskowszczyznę | ⚠ brak statusu | — | [0453-podlaskie-093-062.md](0453-podlaskie-093-062.md) |
| 0454 | Czartajew, DK19 od wschodu na południe | ⚠ brak statusu | — | [0454-podlaskie-092-062.md](0454-podlaskie-092-062.md) |
| 0455 | DK19 od Czartajewa do Siemiatycz | ⚠ brak statusu | — | [0455-podlaskie-092-061.md](0455-podlaskie-092-061.md) |
| 0456 | Siemiatycze, DK19 przez podlaskie-092-060 | ⚠ brak statusu | — | [0456-podlaskie-092-060-siemiatycze.md](0456-podlaskie-092-060-siemiatycze.md) |
| 0457 | Siemiatycze, podlaskie-093-060 | ⚠ brak statusu | — | [0457-siemiatycze-093-060.md](0457-siemiatycze-093-060.md) |
| 0458 | 0458 — Siemiatycze, DK19 przez 11 Listopada | ⚠ brak statusu | — | [0458-podlaskie-093-059.md](0458-podlaskie-093-059.md) |
| 0459 | Siemiatycze, DK19 przez Weskę i rondo DK62/DW640 | ⚠ brak statusu | — | [0459-siemiatycze-dk19-093-058.md](0459-siemiatycze-dk19-093-058.md) |
| 0460 | DK19, Turna Mała i Turna Duża | ⚠ brak statusu | — | [0460-podlaskie-093-057.md](0460-podlaskie-093-057.md) |
| 0461 | DK19 przez Bug, Turna Mała i Kózki | ⚠ brak statusu | — | [0461-podlaskie-093-056.md](0461-podlaskie-093-056.md) |
| 0462 | DK8 przez Kumiałę i Zagórze (097-117) | ⚠ brak statusu | — | [0462-podlaskie-097-117.md](0462-podlaskie-097-117.md) |
| 0463 | DK8 na polu podlaskie-097-118 | ⚠ brak statusu | — | [0463-podlaskie-097-118.md](0463-podlaskie-097-118.md) |
| 0464 | DK8, Dryga i Skindzierz | ⚠ brak statusu | — | [0464-podlaskie-097-119.md](0464-podlaskie-097-119.md) |
| 0465 | DK8 koło Chodorówki Nowej | ⚠ brak statusu | — | [0465-podlaskie-097-120.md](0465-podlaskie-097-120.md) |
| 0466 | 0466 — Łomża, podlaskie-065-099 | ⚠ brak statusu | — | [0466-lomza-podlaskie-065-099.md](0466-lomza-podlaskie-065-099.md) |
| 0467 | Łomża, podlaskie-064-099 | ⚠ brak statusu | — | [0467-podlaskie-064-099.md](0467-podlaskie-064-099.md) |
| 0468 | Łomża, podlaskie-064-098 | ⚠ brak statusu | — | [0468-podlaskie-064-098.md](0468-podlaskie-064-098.md) |
| 0469 | Łomża, obrzeże północno-zachodnie, podlaskie-064-100 | ⚠ brak statusu | — | [0469-podlaskie-064-100.md](0469-podlaskie-064-100.md) |
| 0470 | Piątnica i obrzeże Łomży, podlaskie-065-100 | ⚠ brak statusu | — | [0470-podlaskie-065-100.md](0470-podlaskie-065-100.md) |
| 0471 | • Suwałki • podlaskie-090-151 | ⚠ brak statusu | — | [0471-podlaskie-090-151.md](0471-podlaskie-090-151.md) |
| 0472 | Suwałki, podlaskie-090-150 | ⚠ brak statusu | — | [0472-podlaskie-090-150.md](0472-podlaskie-090-150.md) |
| 0473 | Suwałki, zachodnie obrzeże, podlaskie-089-151 | GIS zbudowany, odbiór szwów i Win64 oczekuje. Karta 88, plan 531, ADR 0166 i 0203. | — | [0473-podlaskie-089-151.md](0473-podlaskie-089-151.md) |
| 0474 | Suwałki, podlaskie-089-150 | ⚠ brak statusu | — | [0474-podlaskie-089-150.md](0474-podlaskie-089-150.md) |
| 0475 | · Suwałki, podlaskie-090-152 | ⚠ brak statusu | — | [0475-podlaskie-090-152-suwalki.md](0475-podlaskie-090-152-suwalki.md) |
| 0476 | Augustów, podlaskie-092-137 | ⚠ brak statusu | — | [0476-podlaskie-092-137.md](0476-podlaskie-092-137.md) |
| 0477 | Augustów, południowe obrzeże, podlaskie-092-136 | ⚠ brak statusu | — | [0477-augustow-podlaskie-092-136.md](0477-augustow-podlaskie-092-136.md) |
| 0478 | Augustów, podlaskie-093-137 | ⚠ brak statusu | — | [0478-podlaskie-093-137.md](0478-podlaskie-093-137.md) |
| 0479 | Augustów, południowo-zachodni węzeł DK8 i DK16 | ⚠ brak statusu | — | [0479-podlaskie-091-137-augustow.md](0479-podlaskie-091-137-augustow.md) |
| 0480 | Augustów, DW664, podlaskie-093-136 | ⚠ brak statusu | — | [0480-podlaskie-093-136.md](0480-podlaskie-093-136.md) |
| 0481 | Bielsk Podlaski, podlaskie-102-079 | ⚠ brak statusu | — | [0481-podlaskie-102-079.md](0481-podlaskie-102-079.md) |
| 0482 | Bielsk Podlaski, podlaskie-102-078 | ⚠ brak statusu | — | [0482-podlaskie-102-078.md](0482-podlaskie-102-078.md) |
| 0483 | Bielsk Podlaski, podlaskie-103-079 | ⚠ brak statusu | — | [0483-podlaskie-103-079.md](0483-podlaskie-103-079.md) |
| 0484 | 0484 — Bielsk Podlaski, obrzeże wschodnie, podlaskie-103-078 | ⚠ brak statusu | — | [0484-podlaskie-103-078.md](0484-podlaskie-103-078.md) |
| 0485 | Hajnówka, podlaskie-115-078 | ⚠ brak statusu | — | [0485-podlaskie-115-078.md](0485-podlaskie-115-078.md) |
| 0486 | Hajnówka i Dubiny, DW685 na polu podlaskie-115-079 | ⚠ brak statusu | — | [0486-podlaskie-115-079.md](0486-podlaskie-115-079.md) |
| 0487 | 0487 • Hajnówka i Sacharewo, podlaskie-115-077 | ⚠ brak statusu | — | [0487-podlaskie-115-077.md](0487-podlaskie-115-077.md) |
| 0488 | Hajnówka, pole 103 | ⚠ brak statusu | — | [0488-podlaskie-116-079.md](0488-podlaskie-116-079.md) |
| 0489 | Zambrów, podlaskie-071-089 | ⚠ brak statusu | — | [0489-podlaskie-071-089-zambrow.md](0489-podlaskie-071-089-zambrow.md) |
| 0490 | Zambrów, pole 105 podlaskie-071-088 | ⚠ brak statusu | — | [0490-podlaskie-071-088-zambrow.md](0490-podlaskie-071-088-zambrow.md) |
| 0491 | Zambrów, Wądołkowska i Ogrodowa | ⚠ brak statusu | — | [0491-podlaskie-070-088.md](0491-podlaskie-070-088.md) |
| 0492 | Grajewo, obrzeże północne, podlaskie-076-126 | ⚠ brak statusu | — | [0492-grajewo-076-126.md](0492-grajewo-076-126.md) |
| 0493 | Grajewo, obrzeże zachodnie, podlaskie-075-125 | ⚠ brak statusu | — | [0493-podlaskie-075-125.md](0493-podlaskie-075-125.md) |
| 0494 | Grajewo, obrzeże przemysłowe (podlaskie-076-124) | ⚠ brak statusu | — | [0494-podlaskie-076-124.md](0494-podlaskie-076-124.md) |
| 0495 | Grajewo, obrzeże podlaskie-075-126 | ⚠ brak statusu | — | [0495-podlaskie-075-126.md](0495-podlaskie-075-126.md) |
| 0496 | 0496 — Sokółka, podlaskie-111-114 | ⚠ brak statusu | — | [0496-podlaskie-111-114.md](0496-podlaskie-111-114.md) |
| 0497 | Sokółka, obrzeże DW674, podlaskie-111-113 | ⚠ brak statusu | — | [0497-podlaskie-111-113.md](0497-podlaskie-111-113.md) |
| 0498 | Sokółka, obrzeże południowe, podlaskie-110-113 | ⚠ brak statusu | — | [0498-podlaskie-110-113.md](0498-podlaskie-110-113.md) |
| 0499 | Sokółka, obrzeże północne, podlaskie-111-115 | ⚠ brak statusu | — | [0499-podlaskie-111-115.md](0499-podlaskie-111-115.md) |
| 0500 | Siemiatycze, obrzeże zachodnie, podlaskie-092-059 | ⚠ brak statusu | — | [0500-podlaskie-092-059.md](0500-podlaskie-092-059.md) |
| 0501 | 0501. Siemiatycze, obrzeże w polu podlaskie-093-061 | ⚠ brak statusu | — | [0501-podlaskie-093-061.md](0501-podlaskie-093-061.md) |
| 0502 | Siemiatycze, obrzeże zachodnie, karta 117 | ⚠ brak statusu | — | [0502-podlaskie-091-060.md](0502-podlaskie-091-060.md) |
| 0503 | Mońki, podlaskie-087-112 | ⚠ brak statusu | — | [0503-podlaskie-087-112.md](0503-podlaskie-087-112.md) |
| 0504 | Mońki, Ciesze i Przytulanka, podlaskie-089-112 | ⚠ brak statusu | — | [0504-podlaskie-089-112.md](0504-podlaskie-089-112.md) |
| 0505 | Potoczyzna i obrzeże Moniek, podlaskie-089-113 | ⚠ brak statusu | — | [0505-podlaskie-089-113.md](0505-podlaskie-089-113.md) |
| 0506 | Kolno, podlaskie-059-112 | ⚠ brak statusu | — | [0506-kolno-podlaskie-059-112.md](0506-kolno-podlaskie-059-112.md) |
| 0507 | Kolno, obrzeże i obwodnica DW647 | ⚠ brak statusu | — | [0507-kolno-podlaskie-060-112.md](0507-kolno-podlaskie-060-112.md) |
| 0508 | 0508 — Kolno, obrzeże południowe (podlaskie-059-111) | ⚠ brak statusu | — | [0508-kolno-podlaskie-059-111.md](0508-kolno-podlaskie-059-111.md) |
| 0509 | Sejny, podlaskie-103-152 | ⚠ brak statusu | — | [0509-sejny.md](0509-sejny.md) |
| 0510 | Sejny, zachodnie obrzeże, podlaskie-102-152 | ⚠ brak statusu | — | [0510-podlaskie-102-152.md](0510-podlaskie-102-152.md) |
| 0511 | Sejny, południowe obrzeże, podlaskie-103-151 | ⚠ brak statusu | — | [0511-podlaskie-103-151.md](0511-podlaskie-103-151.md) |
| 0512 | Wysokie Mazowieckie, podlaskie-079-086 | ⚠ brak statusu | — | [0512-podlaskie-079-086.md](0512-podlaskie-079-086.md) |
| 0513 | Wysokie Mazowieckie, DW678 i obrzeże wschodnie | ⚠ brak statusu | — | [0513-podlaskie-080-086.md](0513-podlaskie-080-086.md) |
| 0514 | Podlaskie 080-085, obrzeże Wysokiego Mazowieckiego | ⚠ brak statusu | — | [0514-podlaskie-080-085.md](0514-podlaskie-080-085.md) |
| 0515 | Brańsk, podlaskie-091-077 | ⚠ brak statusu | — | [0515-bransk-podlaskie-091-077.md](0515-bransk-podlaskie-091-077.md) |
| 0516 | Choroszcz, podlaskie-094-099 | ⚠ brak statusu | — | [0516-podlaskie-094-099.md](0516-podlaskie-094-099.md) |
| 0517 | Choroszcz, południowe obrzeże, podlaskie-094-098 | ⚠ brak statusu | — | [0517-podlaskie-094-098.md](0517-podlaskie-094-098.md) |
| 0518 | 0518. Ciechanowiec, pole 133, podlaskie-080-073 | ⚠ brak statusu | — | [0518-podlaskie-080-073.md](0518-podlaskie-080-073.md) |
| 0519 | Czarna Białostocka, podlaskie-103-108 | ⚠ brak statusu | — | [0519-podlaskie-103-108.md](0519-podlaskie-103-108.md) |
| 0520 | Dąbrowa Białostocka, podlaskie-104-127 | ⚠ brak statusu | — | [0520-dabrowa-bialostocka-104-127.md](0520-dabrowa-bialostocka-104-127.md) |
| 0521 | Drohiczyn, podlaskie-086-058 | ⚠ brak statusu | — | [0521-region-podlaskie-086-058.md](0521-region-podlaskie-086-058.md) |
| 0522 | Goniądz, obrzeże podlaskie-085-118 | ⚠ brak statusu | — | [0522-podlaskie-085-118.md](0522-podlaskie-085-118.md) |
| 0523 | Janów, podlaskie-101-117 | ⚠ brak statusu | — | [0523-janow-dw671.md](0523-janow-dw671.md) |
| 0524 | Jedwabne, podlaskie-072-105 | ⚠ brak statusu | — | [0524-jedwabne.md](0524-jedwabne.md) |
| 0525 | Kleszczele, podlaskie-107-069 | ⚠ brak statusu | — | [0525-kleszczele-podlaskie-107-069.md](0525-kleszczele-podlaskie-107-069.md) |
| 0526 | Podlaskie 098-115, obrzeże Korycina | ⚠ brak statusu | — | [0526-region-podlaskie-098-115.md](0526-region-podlaskie-098-115.md) |
| 0527 | Krynki, pole graniczne podlaskie-120-107 | ⚠ brak statusu | — | [0527-krynki.md](0527-krynki.md) |
| 0528 | Łapy, podlaskie-091-091 | ⚠ brak statusu | — | [0528-podlaskie-091-091-lapy.md](0528-podlaskie-091-091-lapy.md) |
| 0529 | Łapy, podlaskie-091-090 (144/160) | ⚠ brak statusu | — | [0529-podlaskie-091-090-lapy.md](0529-podlaskie-091-090-lapy.md) |
| 0530 | Lipsk, podlaskie-106-132 | ⚠ brak statusu | — | [0530-podlaskie-106-132-lipsk.md](0530-podlaskie-106-132-lipsk.md) |
| 0531 | Michałowo, podlaskie-115-094 | ⚠ brak statusu | — | [0531-podlaskie-115-094-michalowo.md](0531-podlaskie-115-094-michalowo.md) |
| 0532 | Narew, podlaskie-113-087 | ⚠ brak statusu | — | [0532-region-podlaskie-113-087.md](0532-region-podlaskie-113-087.md) |
| 0533 | Nowogród, podlaskie-058-102 | ⚠ brak statusu | — | [0533-podlaskie-058-102-nowogrod.md](0533-podlaskie-058-102-nowogrod.md) |
| 0534 | Rajgród, podlaskie-083-130 | ⚠ brak statusu | — | [0534-podlaskie-083-130.md](0534-podlaskie-083-130.md) |
| 0535 | Stawiski, podlaskie-067-110 | ⚠ brak statusu | — | [0535-stawiski.md](0535-stawiski.md) |
| 0536 | obwodnica Suchowoli, podlaskie-097-122 | ⚠ brak statusu | — | [0536-podlaskie-097-122.md](0536-podlaskie-097-122.md) |
| 0537 | Podsupraśl, pole 152, siatka (6, 4) | ⚠ brak statusu | — | [0537-podlaskie-106-104.md](0537-podlaskie-106-104.md) |
| 0538 | Szczuczyn, podlaskie-070-120 | ⚠ brak statusu | — | [0538-szczuczyn.md](0538-szczuczyn.md) |
| 0539 | • Sztabin, podlaskie-096-128 | ⚠ brak statusu | — | [0539-podlaskie-096-128-sztabin.md](0539-podlaskie-096-128-sztabin.md) |
| 0540 | 0540 Wasilków, podlaskie-101-102 | ⚠ brak statusu | — | [0540-podlaskie-101-102.md](0540-podlaskie-101-102.md) |
| 0541 | Zabłudów, wschodnie obrzeże | ⚠ brak statusu | — | [0541-podlaskie-107-093.md](0541-podlaskie-107-093.md) |
| 0542 | 0542 — Dobrzyniówka, podlaskie-107-094 | ⚠ brak statusu | — | [0542-podlaskie-107-094.md](0542-podlaskie-107-094.md) |
| 0543 | Piątnica Poduchowna i Czarnocin, podlaskie-065-101 | ⚠ brak statusu | — | [0543-podlaskie-065-101.md](0543-podlaskie-065-101.md) |
| 0544 | Wizna, podlaskie-075-101, karta 159 | ⚠ brak statusu | — | [0544-wizna-dk64.md](0544-wizna-dk64.md) |
| 0545 | Zawady, DK64, pole 160 | ⚠ brak statusu | — | [0545-podlaskie-084-099.md](0545-podlaskie-084-099.md) |
| 0546 | Kafel semantyczny i wspólna biblioteka | ⚠ brak statusu | — | [0546-kafel-runtime.md](0546-kafel-runtime.md) |
| 0547 | Zaścianki i Sobolewo, podlaskie-103-098 | ⚠ brak statusu | — | [0547-podlaskie-103-098.md](0547-podlaskie-103-098.md) |
| 0548 | Sobolewo, podlaskie-104-098 | ⚠ brak statusu | — | [0548-podlaskie-104-098.md](0548-podlaskie-104-098.md) |
| 0549 | Sobolewo, podlaskie-105-098, karta 163 | ⚠ brak statusu | — | [0549-podlaskie-105-098.md](0549-podlaskie-105-098.md) |
| 0550 | Podlaskie 105-099, DK65 przy Sobolewie | ⚠ brak statusu | — | [0550-podlaskie-105-099.md](0550-podlaskie-105-099.md) |
| 0551 | DK65, Podlaskie 106-099 | ⚠ brak statusu | — | [0551-podlaskie-106-099.md](0551-podlaskie-106-099.md) |
| 0552 | Kołodno, podlaskie-107-099 | ⚠ brak statusu | — | [0552-podlaskie-107-099.md](0552-podlaskie-107-099.md) |
| 0553 | Podlaskie 108-099, DK65 | ⚠ brak statusu | — | [0553-podlaskie-108-099.md](0553-podlaskie-108-099.md) |
| 0554 | Kołodno, podlaskie-109-099 | ⚠ brak statusu | — | [0554-podlaskie-109-099.md](0554-podlaskie-109-099.md) |
| 0555 | Podlaskie 110-099, karta 169 | ⚠ brak statusu | — | [0555-podlaskie-110-099.md](0555-podlaskie-110-099.md) |
| 0556 | Kołodno, podlaskie-110-100 | ⚠ brak statusu | — | [0556-podlaskie-110-100.md](0556-podlaskie-110-100.md) |
| 0557 | Podlaskie 111-100, DK65 | ⚠ brak statusu | — | [0557-podlaskie-111-100.md](0557-podlaskie-111-100.md) |
| 0558 | Sofipol i Załuki, podlaskie-112-100 | ⚠ brak statusu | — | [0558-podlaskie-112-100.md](0558-podlaskie-112-100.md) |
| 0559 | Podlaskie 113-100, karta 173 | ⚠ brak statusu | — | [0559-podlaskie-113-100.md](0559-podlaskie-113-100.md) |
| 0560 | Pieszczaniki i Waliły, podlaskie-113-099 | ⚠ brak statusu | — | [0560-podlaskie-113-099.md](0560-podlaskie-113-099.md) |
| 0561 | Waliły, pole 175, podlaskie-114-099 | ⚠ brak statusu | — | [0561-podlaskie-114-099.md](0561-podlaskie-114-099.md) |
| 0562 | Kapice-Lipniki, pole podlaskie-085-099 | ⚠ brak statusu | — | [0562-podlaskie-085-099.md](0562-podlaskie-085-099.md) |
| 0563 | DK65 na południe od zabudowy Walił | ⚠ brak statusu | — | [0563-podlaskie-115-099.md](0563-podlaskie-115-099.md) |
| 0564 | Waliły, podlaskie-115-098 | ⚠ brak statusu | — | [0564-podlaskie-115-098.md](0564-podlaskie-115-098.md) |
| 0565 | 0565 — Gródek i Waliły-Stacja, DK65 | ⚠ brak statusu | — | [0565-podlaskie-116-098.md](0565-podlaskie-116-098.md) |
| 0566 | Zawady-Kolonia, podlaskie-083-099 | ⚠ brak statusu | — | [0566-podlaskie-083-099.md](0566-podlaskie-083-099.md) |
| 0567 | 0567 • Targonie-Wity i DK64 | ⚠ brak statusu | — | [0567-region-podlaskie-083-100.md](0567-region-podlaskie-083-100.md) |
| 0568 | DK65 koło Gródka, podlaskie-117-098 | ⚠ brak statusu | — | [0568-podlaskie-117-098.md](0568-podlaskie-117-098.md) |
| 0569 | Targonie-Krytuły, podlaskie-082-100 | ⚠ brak statusu | — | [0569-podlaskie-082-100.md](0569-podlaskie-082-100.md) |
| 0570 | podlaskie-082-101, DK64 między szwami S i W | ⚠ brak statusu | — | [0570-podlaskie-082-101.md](0570-podlaskie-082-101.md) |
| 0571 | DK65 na polu podlaskie-118-098 | ⚠ brak statusu | — | [0571-podlaskie-118-098.md](0571-podlaskie-118-098.md) |
| 0572 | Rudniki, podlaskie-081-101 | ⚠ brak statusu | — | [0572-region-podlaskie-081-101.md](0572-region-podlaskie-081-101.md) |
| 0573 | Straszewo, podlaskie-119-098 | ⚠ brak statusu | — | [0573-podlaskie-119-098.md](0573-podlaskie-119-098.md) |
| 0574 | Grzybowce, podlaskie-119-099 | ⚠ brak statusu | — | [0574-podlaskie-119-099.md](0574-podlaskie-119-099.md) |
| 0575 | 0575 — Podlaskie 111-116, węzeł Sokółka Północ | ⚠ brak statusu | — | [0575-podlaskie-111-116.md](0575-podlaskie-111-116.md) |
| 0576 | S19, podlaskie-112-116, karta 190 | ⚠ brak statusu | — | [0576-podlaskie-112-116.md](0576-podlaskie-112-116.md) |
| 0577 | Podlaskie 080-101, DK64 między zachodnim a wschodnim szwem | ⚠ brak statusu | — | [0577-podlaskie-080-101.md](0577-podlaskie-080-101.md) |
| 0578 | podlaskie-120-099, DK65 koło Zubek | ⚠ brak statusu | — | [0578-podlaskie-120-099.md](0578-podlaskie-120-099.md) |
| 0579 | 0579 — Podlaskie 112-117, Popławce i Zadworzany | ⚠ brak statusu | — | [0579-podlaskie-112-117.md](0579-podlaskie-112-117.md) |
| 0580 | DK64 w polu podlaskie-079-101 | ⚠ brak statusu | — | [0580-podlaskie-079-101.md](0580-podlaskie-079-101.md) |
| 0581 | Skroblaki, podlaskie-121-099 | ⚠ brak statusu | — | [0581-region-podlaskie-121-099.md](0581-region-podlaskie-121-099.md) |
| 0582 | 0582. Podlaskie 079-102, DK64 między granicą południową i zachodnią | ⚠ brak statusu | — | [0582-podlaskie-079-102.md](0582-podlaskie-079-102.md) |
| 0583 | Podlaskie 097-121, obwodnica Suchowoli | ⚠ brak statusu | — | [0583-podlaskie-097-121.md](0583-podlaskie-097-121.md) |
| 0584 | Popławce, podlaskie-113-117 | ⚠ brak statusu | — | [0584-podlaskie-113-117.md](0584-podlaskie-113-117.md) |
| 0585 | pole 199, podlaskie-078-101 | ⚠ brak statusu | — | [0585-podlaskie-078-101.md](0585-podlaskie-078-101.md) |
| 0586 | Augustowo, podlaskie-100-078 | ⚠ brak statusu | — | [0586-podlaskie-100-078.md](0586-podlaskie-100-078.md) |
| 0587 | Szastały, podlaskie-099-078 | ⚠ brak statusu | — | [0587-podlaskie-099-078.md](0587-podlaskie-099-078.md) |
| 0588 | Podlasie 122-099, DK65 i granica pokrycia PRG | ⚠ brak statusu | — | [0588-podlaskie-122-099.md](0588-podlaskie-122-099.md) |
| 0589 | Podlaskie 078-102, DK64 | ⚠ brak statusu | — | [0589-podlaskie-078-102.md](0589-podlaskie-078-102.md) |
| 0590 | Grabowiec, DK66, karta 204 | ⚠ brak statusu | — | [0590-podlaskie-098-078.md](0590-podlaskie-098-078.md) |
| 0591 | Grabowiec, DK66, podlaskie-097-078 | ⚠ brak statusu | — | [0591-grabowiec-dk66.md](0591-grabowiec-dk66.md) |
| 0592 | Łosośna Wielka, podlaskie-113-118 | ⚠ brak statusu | — | [0592-podlaskie-113-118.md](0592-podlaskie-113-118.md) |
| 0593 | Łubin Kościelny, podlaskie-096-078 | ⚠ brak statusu | — | [0593-podlaskie-096-078.md](0593-podlaskie-096-078.md) |
| 0594 | podlaskie-077-101, karta 208 | ⚠ brak statusu | — | [0594-podlaskie-077-101.md](0594-podlaskie-077-101.md) |
| 0595 | Podlaskie 113-119, Cimanie i S19 | ⚠ brak statusu | — | [0595-podlaskie-113-119.md](0595-podlaskie-113-119.md) |
| 0596 | Narejki, podlaskie-123-099, karta 210 | ⚠ brak statusu | — | [0596-podlaskie-123-099.md](0596-podlaskie-123-099.md) |
| 0597 | Bobrowniki, podlaskie-123-100 | ⚠ brak statusu | — | [0597-podlaskie-123-100.md](0597-podlaskie-123-100.md) |
| 0598 | Podlaskie 102-077, DK66 na południe od Bielska Podlaskiego | ⚠ brak statusu | — | [0598-podlaskie-102-077.md](0598-podlaskie-102-077.md) |
| 0599 | Lewki i południowy wylot z Bielska Podlaskiego | ⚠ brak statusu | — | [0599-podlaskie-103-077.md](0599-podlaskie-103-077.md) |
| 0600 | Podlaskie 096-077, karta 214 | ⚠ brak statusu | — | [0600-podlaskie-096-077.md](0600-podlaskie-096-077.md) |
| 0601 | Kadłubówka i Koszewo, podlaskie-095-077 | ⚠ brak statusu | — | [0601-podlaskie-095-077.md](0601-podlaskie-095-077.md) |
| 0602 | Kruglany, podlaskie-114-119, karta 216 | ⚠ brak statusu | — | [0602-podlaskie-114-119.md](0602-podlaskie-114-119.md) |
| 0603 | Podlasie 094-077, DK66 | ⚠ brak statusu | — | [0603-podlaskie-094-077.md](0603-podlaskie-094-077.md) |
| 0604 | Bobrowniki, podlaskie-124-100 | ⚠ brak statusu | — | [0604-bobrowniki.md](0604-bobrowniki.md) |
| 0605 | podlaskie-076-101, karta 219 | ⚠ brak statusu | — | [0605-podlaskie-076-101.md](0605-podlaskie-076-101.md) |
| 0606 | Kalnica, podlaskie-093-077 | ⚠ brak statusu | — | [0606-podlaskie-093-077.md](0606-podlaskie-093-077.md) |
| 0607 | 0607 — Podlaskie 103-076, kontrola DK66 między szwami E i N | ⚠ brak statusu | — | [0607-podlaskie-103-076.md](0607-podlaskie-103-076.md) |
| 0608 | Podlaskie 104-076, Spiczki | ⚠ brak statusu | — | [0608-podlaskie-104-076.md](0608-podlaskie-104-076.md) |
| 0609 | Brańsk, podlaskie-092-077 | ⚠ brak statusu | — | [0609-podlaskie-092-077.md](0609-podlaskie-092-077.md) |
| 0610 | Wojnowce, podlaskie-114-120, karta 224 | ⚠ brak statusu | — | [0610-podlaskie-114-120.md](0610-podlaskie-114-120.md) |
| 0611 | Brańsk, podlaskie-090-077 | ⚠ brak statusu | — | [0611-bransk.md](0611-bransk.md) |
| 0612 | 0612 — Podlaskie 097-125, DK8 między szwami N i S | ⚠ brak statusu | — | [0612-podlaskie-097-125.md](0612-podlaskie-097-125.md) |
| 0613 | Kowale, podlaskie-114-121 | ⚠ brak statusu | — | [0613-kowale-podlaskie-114-121.md](0613-kowale-podlaskie-114-121.md) |
| 0614 | Podlaskie 104-075, karta 228 | ⚠ brak statusu | — | [0614-podlaskie-104-075.md](0614-podlaskie-104-075.md) |
| 0615 | Bogusze, podlaskie-108-114 | ⚠ brak statusu | — | [0615-podlaskie-108-114.md](0615-podlaskie-108-114.md) |
| 0616 | Kraśniany, podlaskie-109-115 | ⚠ brak statusu | — | [0616-podlaskie-109-115.md](0616-podlaskie-109-115.md) |
| 0617 | DW673 między Kraśnianami i Sokółką | ⚠ brak statusu | — | [0617-podlaskie-110-115.md](0617-podlaskie-110-115.md) |
| 0618 | Podlaskie 088-114, na północ od monki-e | ⚠ brak statusu | — | [0618-podlaskie-088-114.md](0618-podlaskie-088-114.md) |
| 0619 | Podlaskie 112-114, Szyszki (karta 233) | ⚠ brak statusu | — | [0619-podlaskie-112-114.md](0619-podlaskie-112-114.md) |
| 0620 | Kraśniany, podlaskie-110-116 | ⚠ brak statusu | — | [0620-podlaskie-110-116.md](0620-podlaskie-110-116.md) |
| 0621 | Hornostaje, podlaskie-087-114 | ⚠ brak statusu | — | [0621-podlaskie-087-114.md](0621-podlaskie-087-114.md) |
| 0622 | Podlaskie 112-115, Orłowicze i Buchwałowo | ⚠ brak statusu | — | [0622-podlaskie-112-115.md](0622-podlaskie-112-115.md) |
| 0623 | Bielsk Podlaski, podlaskie-103-080 | ⚠ brak statusu | — | [0623-podlaskie-103-080.md](0623-podlaskie-103-080.md) |
| 0624 | Brzóski, podlaskie-081-085 | ⚠ brak statusu | — | [0624-podlaskie-081-085.md](0624-podlaskie-081-085.md) |
| 0625 | Podlaskie 081-086, karta 239 | ⚠ brak statusu | — | [0625-podlaskie-081-086.md](0625-podlaskie-081-086.md) |
| 0626 | Podlaskie 080-087, karta 240 | ⚠ brak statusu | — | [0626-podlaskie-080-087.md](0626-podlaskie-080-087.md) |
| 0627 | Podlaskie 079-087, droga 2052B | ⚠ brak statusu | — | [0627-podlaskie-079-087.md](0627-podlaskie-079-087.md) |
| 0628 | Podlaskie 081-084, oś 2070B | ⚠ brak statusu | — | [0628-podlaskie-081-084.md](0628-podlaskie-081-084.md) |
| 0629 | Podlaskie 072-087, karta 243 | ⚠ brak statusu | — | [0629-podlaskie-072-087.md](0629-podlaskie-072-087.md) |
| 0630 | Poryte-Jabłoń, podlaskie-070-091 | ⚠ brak statusu | — | [0630-podlaskie-070-091.md](0630-podlaskie-070-091.md) |
| 0631 | Szymany, podlaskie-078-124, karta 245 | ⚠ brak statusu | — | [0631-podlaskie-078-124.md](0631-podlaskie-078-124.md) |
| 0632 | podlaskie-070-087, Zambrów, karta 246 | ⚠ brak statusu | — | [0632-podlaskie-070-087.md](0632-podlaskie-070-087.md) |
| 0633 | Grajewo, pole podlaskie-076-123 | ⚠ brak statusu | — | [0633-podlaskie-076-123.md](0633-podlaskie-076-123.md) |
| 0634 | Podlaskie 066-097, karta 248 | ⚠ brak statusu | — | [0634-podlaskie-066-097.md](0634-podlaskie-066-097.md) |
| 0635 | Grajewo, podlaskie-075-124 | ⚠ brak statusu | — | [0635-region-podlaskie-075-124.md](0635-region-podlaskie-075-124.md) |
| 0636 | DW665 na polu podlaskie-077-126 | ⚠ brak statusu | — | [0636-podlaskie-077-126.md](0636-podlaskie-077-126.md) |
| 0637 | Augustów, DW665, podlaskie-091-135 | ⚠ brak statusu | — | [0637-podlaskie-091-135.md](0637-podlaskie-091-135.md) |
| 0638 | podlaskie-076-128, Toczyłowo i Kosówka | ⚠ brak statusu | — | [0638-podlaskie-076-128.md](0638-podlaskie-076-128.md) |
| 0639 | 0639 — Augustów, DW662, pole 253 | ⚠ brak statusu | — | [0639-podlaskie-093-138.md](0639-podlaskie-093-138.md) |
| 0640 | Podlaskie 092-138, Augustów, karta 254 | ⚠ brak statusu | — | [0640-podlaskie-092-138.md](0640-podlaskie-092-138.md) |
| 0641 | Augustów, podlaskie-091-138 | ⚠ brak statusu | — | [0641-podlaskie-091-138.md](0641-podlaskie-091-138.md) |
| 0642 | Siemiatycze i Baciki, podlaskie-094-061 | ⚠ brak statusu | — | [0642-region-podlaskie-094-061.md](0642-region-podlaskie-094-061.md) |
| 0643 | Czartajew, podlaskie-091-061 | ⚠ brak statusu | — | [0643-region-podlaskie-091-061.md](0643-region-podlaskie-091-061.md) |
| 0644 | Podlaskie 094-060, Siemiatycze i Baciki Bliższe | ⚠ brak statusu | — | [0644-region-podlaskie-094-060.md](0644-region-podlaskie-094-060.md) |
| 0645 | Siemiatycze, podlaskie-091-059 | ⚠ brak statusu | — | [0645-podlaskie-091-059.md](0645-podlaskie-091-059.md) |
| 0646 | Stara Kamionka i DW674 | ⚠ brak statusu | — | [0646-podlaskie-112-112.md](0646-podlaskie-112-112.md) |
| 0647 | Zambrów, podlaskie-071-087 | ⚠ brak statusu | — | [0647-podlaskie-071-087.md](0647-podlaskie-071-087.md) |
| 0648 | podlaskie-092-135, Augustów | ⚠ brak statusu | — | [0648-podlaskie-092-135.md](0648-podlaskie-092-135.md) |
| 0649 | 0649 — Toczyłowo, podlaskie-076-127 | ⚠ brak statusu | — | [0649-podlaskie-076-127.md](0649-podlaskie-076-127.md) |
| 0650 | 0650. Suwałki, pole podlaskie-089-152 | ⚠ brak statusu | — | [0650-podlaskie-089-152.md](0650-podlaskie-089-152.md) |
| 0651 | Horodnianka, podlaskie-097-126 | ⚠ brak statusu | — | [0651-podlaskie-097-126.md](0651-podlaskie-097-126.md) |
| 0652 | Horodnianka, podlaskie-097-127 | ⚠ brak statusu | — | [0652-podlaskie-097-127.md](0652-podlaskie-097-127.md) |
| 0653 | Sztabin, podlaskie-097-128 | ⚠ brak statusu | — | [0653-podlaskie-097-128.md](0653-podlaskie-097-128.md) |
| 0654 | podlaskie-091-058, karta 268 | ⚠ brak statusu | — | [0654-podlaskie-091-058.md](0654-podlaskie-091-058.md) |
| 0655 | Karta 269, podlaskie-090-058 | ⚠ brak statusu | — | [0655-podlaskie-090-058.md](0655-podlaskie-090-058.md) |
| 0656 | podlaskie-089-058, karta 270 | ⚠ brak statusu | — | [0656-podlaskie-089-058.md](0656-podlaskie-089-058.md) |
| 0657 | Zajęczniki, DK62, podlaskie-088-058 | ⚠ brak statusu | — | [0657-podlaskie-088-058.md](0657-podlaskie-088-058.md) |
| 0658 | DK62 na wschód od Drohiczyna, podlaskie-087-058 | ⚠ brak statusu | — | [0658-podlaskie-087-058.md](0658-podlaskie-087-058.md) |
| 0659 | Podlaskie 073-087, karta 273 | ⚠ brak statusu | — | [0659-podlaskie-073-087.md](0659-podlaskie-073-087.md) |
| 0660 | podlaskie-074-087, karta 274 | ⚠ brak statusu | — | [0660-podlaskie-074-087.md](0660-podlaskie-074-087.md) |
| 0661 | Podlaskie 075-087, DK66 | ⚠ brak statusu | — | [0661-podlaskie-075-087.md](0661-podlaskie-075-087.md) |
| 0662 | Podlaskie 076-087, połączenie 7 | ⚠ brak statusu | — | [0662-podlaskie-076-087.md](0662-podlaskie-076-087.md) |
| 0663 | 0663 — Podlaskie 077-087, DK66 | ⚠ brak statusu | — | [0663-podlaskie-077-087.md](0663-podlaskie-077-087.md) |
| 0664 | 0664 — Wiśniówek, podlaskie-077-086 | ⚠ brak statusu | — | [0664-podlaskie-077-086.md](0664-podlaskie-077-086.md) |
| 0665 | Osipy, podlaskie-078-086 | ⚠ brak statusu | — | [0665-podlaskie-078-086.md](0665-podlaskie-078-086.md) |
| 0666 | Łomża, podlaskie-063-099 | ⚠ brak statusu | — | [0666-podlaskie-063-099.md](0666-podlaskie-063-099.md) |
| 0667 | Łomża, podlaskie-063-098 | ⚠ brak statusu | — | [0667-podlaskie-063-098.md](0667-podlaskie-063-098.md) |
| 0668 | podlaskie-063-097, karta 282 | ⚠ brak statusu | — | [0668-podlaskie-063-097.md](0668-podlaskie-063-097.md) |
| 0669 | Konarzyce i Boguszyce, pole 283 | ⚠ brak statusu | — | [0669-podlaskie-063-096.md](0669-podlaskie-063-096.md) |
| 0670 | podlaskie-064-096, karta 284 | ⚠ brak statusu | — | [0670-podlaskie-064-096.md](0670-podlaskie-064-096.md) |
| 0671 | Podlaskie 065-096, DK63 | ⚠ brak statusu | — | [0671-podlaskie-065-096.md](0671-podlaskie-065-096.md) |
| 0672 | 0672 — Podgórze, podlaskie-066-096 | ⚠ brak statusu | — | [0672-podlaskie-066-096.md](0672-podlaskie-066-096.md) |
| 0673 | Podlaskie 107-070, DK66 | ⚠ brak statusu | — | [0673-podlaskie-107-070.md](0673-podlaskie-107-070.md) |
| 0674 | Suchowolce, podlaskie-107-071, karta 288 | ⚠ brak statusu | — | [0674-podlaskie-107-071.md](0674-podlaskie-107-071.md) |
| 0675 | 0675 — Podlaskie 107-072, karta 289 | ⚠ brak statusu | — | [0675-region-podlaskie-107-072.md](0675-region-podlaskie-107-072.md) |
| 0676 | podlaskie-106-072, karta 290 | ⚠ brak statusu | — | [0676-podlaskie-106-072.md](0676-podlaskie-106-072.md) |
| 0677 | 0677 — Malinniki, podlaskie-106-073 | ⚠ brak statusu | — | [0677-podlaskie-106-073.md](0677-podlaskie-106-073.md) |
| 0678 | Gregorowce, podlaskie-105-073 | ⚠ brak statusu | — | [0678-podlaskie-105-073.md](0678-podlaskie-105-073.md) |
| 0679 | podlaskie-105-074, połączenie 9 | ⚠ brak statusu | — | [0679-podlaskie-105-074.md](0679-podlaskie-105-074.md) |
| 0680 | Podlaskie 104-074, karta 294 | ⚠ brak statusu | — | [0680-podlaskie-104-074.md](0680-podlaskie-104-074.md) |
| 0681 | Poryte-Jabłoń, karta 295 | ⚠ brak statusu | — | [0681-podlaskie-069-091.md](0681-podlaskie-069-091.md) |
| 0682 | Zbrzeźnica, podlaskie-068-091 | ⚠ brak statusu | — | [0682-podlaskie-068-091.md](0682-podlaskie-068-091.md) |
| 0683 | podlaskie-068-092, karta 297 | ⚠ brak statusu | — | [0683-region-podlaskie-068-092.md](0683-region-podlaskie-068-092.md) |
| 0684 | podlaskie-068-093, połączenie 10 | ⚠ brak statusu | — | [0684-podlaskie-068-093.md](0684-podlaskie-068-093.md) |
| 0685 | DK63, podlaskie-067-093 | ⚠ brak statusu | — | [0685-podlaskie-067-093.md](0685-podlaskie-067-093.md) |
| 0686 | DK63, Stare Modzele, karta 300 | ⚠ brak statusu | — | [0686-podlaskie-067-094.md](0686-podlaskie-067-094.md) |
| 0687 | Podlaskie 067-095, połączenie 10 | ⚠ brak statusu | — | [0687-podlaskie-067-095.md](0687-podlaskie-067-095.md) |
| 0688 | DK63 w polu podlaskie-066-095 | ⚠ brak statusu | — | [0688-podlaskie-066-095.md](0688-podlaskie-066-095.md) |
| 0689 | DK8 przez podlaskie-092-134 | ⚠ brak statusu | — | [0689-podlaskie-092-134.md](0689-podlaskie-092-134.md) |
| 0690 | podlaskie-093-134, karta 304 | ⚠ brak statusu | — | [0690-podlaskie-093-134.md](0690-podlaskie-093-134.md) |
| 0692 | Podlaskie 095-134, DK8 w rejonie Kolnicy | ⚠ brak statusu | — | [0692-podlaskie-095-134.md](0692-podlaskie-095-134.md) |
| 0693 | podlaskie-095-133, karta 307, połączenie 11 | ⚠ brak statusu | — | [0693-podlaskie-095-133.md](0693-podlaskie-095-133.md) |
| 0694 | DK8 przez podlaskie-096-133 | ⚠ brak statusu | — | [0694-podlaskie-096-133.md](0694-podlaskie-096-133.md) |
| 0695 | 0695 — DK8 przez podlaskie-096-132 | ⚠ brak statusu | — | [0695-podlaskie-096-132.md](0695-podlaskie-096-132.md) |
| 0696 | Podlaskie 096-131, karta 310 | ⚠ brak statusu | — | [0696-podlaskie-096-131.md](0696-podlaskie-096-131.md) |
| 0697 | podlaskie-096-130, DK8 między polami 131 i 129 | ⚠ brak statusu | — | [0697-podlaskie-096-130.md](0697-podlaskie-096-130.md) |
| 0698 | Sztabin, pole 096-129 | ⚠ brak statusu | — | [0698-podlaskie-096-129.md](0698-podlaskie-096-129.md) |
| 0699 | podlaskie-065-102, połączenie 12 | ⚠ brak statusu | — | [0699-podlaskie-065-102.md](0699-podlaskie-065-102.md) |
| 0700 | Murawy, Kisielnica, karta 314 | ⚠ brak statusu | — | [0700-podlaskie-065-103.md](0700-podlaskie-065-103.md) |
| 0701 | Kisielnica, podlaskie-066-103 | ⚠ brak statusu | — | [0701-podlaskie-066-103.md](0701-podlaskie-066-103.md) |
| 0702 | 0702 — Podlaskie 066-104, karta 316 | ⚠ brak statusu | — | [0702-podlaskie-066-104.md](0702-podlaskie-066-104.md) |
| 0703 | 0703 — S61, Górki-Sypniewo, karta 317 | ⚠ brak statusu | — | [0703-podlaskie-066-105.md](0703-podlaskie-066-105.md) |
| 0704 | S61, pole 318, podlaskie-067-105 | ⚠ brak statusu | — | [0704-podlaskie-067-105.md](0704-podlaskie-067-105.md) |
| 0705 | podlaskie-067-106, Kobylin, połączenie 12 | ⚠ brak statusu | — | [0705-podlaskie-067-106.md](0705-podlaskie-067-106.md) |
| 0706 | Karwowo, S61, karta 320 | ⚠ brak statusu | — | [0706-podlaskie-067-107.md](0706-podlaskie-067-107.md) |
| 0707 | S61, karta 321, podlaskie-067-108 | ⚠ brak statusu | — | [0707-podlaskie-067-108.md](0707-podlaskie-067-108.md) |
| 0708 | S61 w podlaskie-067-109 | ⚠ brak statusu | — | [0708-podlaskie-067-109.md](0708-podlaskie-067-109.md) |
| 0709 | DK63 w Rogienicach Wielkich i Murawach, karta 323 | ⚠ brak statusu | — | [0709-podlaskie-065-104.md](0709-podlaskie-065-104.md) |
| 0710 | podlaskie-064-104, karta 324 | ⚠ brak statusu | — | [0710-podlaskie-064-104.md](0710-podlaskie-064-104.md) |
| 0711 | DK63 przez podlaskie-064-105 | ⚠ brak statusu | — | [0711-podlaskie-064-105.md](0711-podlaskie-064-105.md) |
| 0712 | Podlaskie 063-105, połączenie 13 | ⚠ brak statusu | — | [0712-podlaskie-063-105.md](0712-podlaskie-063-105.md) |
| 0713 | Mały Płock, podlaskie-063-106 | ⚠ brak statusu | — | [0713-podlaskie-063-106.md](0713-podlaskie-063-106.md) |
| 0714 | podlaskie-063-107, połączenie 13 | ⚠ brak statusu | — | [0714-podlaskie-063-107.md](0714-podlaskie-063-107.md) |
| 0715 | DK63, Mały Płock, karta 329 | ⚠ brak statusu | — | [0715-podlaskie-062-107.md](0715-podlaskie-062-107.md) |
| 0716 | 0716 — Korzeniste, podlaskie-062-108 | ⚠ brak statusu | — | [0716-podlaskie-062-108.md](0716-podlaskie-062-108.md) |
| 0717 | 0717 — Nowe Rakowo i Stare Rakowo, podlaskie-061-108 | ⚠ brak statusu | — | [0717-podlaskie-061-108.md](0717-podlaskie-061-108.md) |
| 0718 | Borkowo, połączenie 13, karta 332 | ⚠ brak statusu | — | [0718-podlaskie-061-109.md](0718-podlaskie-061-109.md) |
| 0720 | Kolno i Borkowo, DK63 na polu podlaskie-060-110 | ⚠ brak statusu | — | [0720-podlaskie-060-110.md](0720-podlaskie-060-110.md) |
| 0721 | Kolno, karta 335, połączenie 13 | ⚠ brak statusu | — | [0721-podlaskie-060-111.md](0721-podlaskie-060-111.md) |
| 0722 | Augustów, pole 090-138 | ⚠ brak statusu | — | [0722-podlaskie-090-138.md](0722-podlaskie-090-138.md) |
| 0723 | Augustów, DK8, podlaskie-089-138 | ⚠ brak statusu | — | [0723-podlaskie-089-138.md](0723-podlaskie-089-138.md) |
| 0724 | 0724 — Mazurki, DK8 na polu podlaskie-089-139 | ⚠ brak statusu | — | [0724-podlaskie-089-139.md](0724-podlaskie-089-139.md) |
| 0725 | podlaskie-088-139, połączenie 14 | ⚠ brak statusu | — | [0725-podlaskie-088-139.md](0725-podlaskie-088-139.md) |
| 0726 | Janówka, podlaskie-088-140, karta 340 | ⚠ brak statusu | — | [0726-podlaskie-088-140.md](0726-podlaskie-088-140.md) |
| 0728 | Jabłońskie, DK8, podlaskie-087-141 | ⚠ brak statusu | — | [0728-podlaskie-087-141.md](0728-podlaskie-087-141.md) |
| 0729 | Podlaskie 087-142, DK8 przez zachodni szew | ⚠ brak statusu | — | [0729-podlaskie-087-142.md](0729-podlaskie-087-142.md) |
| 0730 | Wronowo, DK8, karta 344 | ⚠ brak statusu | — | [0730-podlaskie-086-142.md](0730-podlaskie-086-142.md) |
| 0731 | podlaskie-086-143, karta 345 | ⚠ brak statusu | — | [0731-podlaskie-086-143.md](0731-podlaskie-086-143.md) |
| 0732 | Dowspuda, podlaskie-086-144 | ⚠ brak statusu | — | [0732-podlaskie-086-144.md](0732-podlaskie-086-144.md) |
| 0733 | 0733 • Rudniki, podlaskie-086-145 | ⚠ brak statusu | — | [0733-podlaskie-086-145.md](0733-podlaskie-086-145.md) |
| 0734 | Koniecbór, pole 348, połączenie 14 | ⚠ brak statusu | — | [0734-podlaskie-087-145.md](0734-podlaskie-087-145.md) |
| 0735 | podlaskie-088-145, połączenie 14 | ⚠ brak statusu | — | [0735-podlaskie-088-145.md](0735-podlaskie-088-145.md) |
| 0736 | podlaskie-088-146, połączenie 14 | ⚠ brak statusu | — | [0736-podlaskie-088-146.md](0736-podlaskie-088-146.md) |
| 0737 | podlaskie-088-147, karta 351, połączenie 14 | ⚠ brak statusu | — | [0737-podlaskie-088-147.md](0737-podlaskie-088-147.md) |
| 0738 | Podlaskie 089-147, połączenie 14 | ⚠ brak statusu | — | [0738-podlaskie-089-147.md](0738-podlaskie-089-147.md) |
| 0739 | Podlasie 089-148, karta 353 | ⚠ brak statusu | — | [0739-podlaskie-089-148.md](0739-podlaskie-089-148.md) |
| 0740 | Papiernia, pole 354, połączenie 14 | ⚠ brak statusu | — | [0740-podlaskie-089-149.md](0740-podlaskie-089-149.md) |
| 0741 | podlaskie-094-138, Augustów | ⚠ brak statusu | — | [0741-podlaskie-094-138.md](0741-podlaskie-094-138.md) |
| 0742 | Podlaskie 095-138, karta 356, połączenie 15 | ⚠ brak statusu | — | [0742-podlaskie-095-138.md](0742-podlaskie-095-138.md) |
| 0743 | 0743 — Przewięź, podlaskie-096-138 | ⚠ brak statusu | — | [0743-podlaskie-096-138.md](0743-podlaskie-096-138.md) |
| 0744 | 0744 — Serwy, pole 358, połączenie 15 | ⚠ brak statusu | — | [0744-podlaskie-096-139.md](0744-podlaskie-096-139.md) |
| 0745 | Serwy, DK16, karta 359 | ⚠ brak statusu | — | [0745-podlaskie-096-140.md](0745-podlaskie-096-140.md) |
| 0746 | 0746 — Serwy, pole podlaskie-097-140 | ⚠ brak statusu | — | [0746-podlaskie-097-140.md](0746-podlaskie-097-140.md) |
| 0747 | Serwy, DK16, pole 361 | ⚠ brak statusu | — | [0747-podlaskie-097-141.md](0747-podlaskie-097-141.md) |
| 0748 | podlaskie-097-142, DK16 w Serwach | ⚠ brak statusu | — | [0748-podlaskie-097-142.md](0748-podlaskie-097-142.md) |
| 0749 | 0749 — Serwy, pole podlaskie-098-142 | ⚠ brak statusu | — | [0749-region-podlaskie-098-142.md](0749-region-podlaskie-098-142.md) |
| 0750 | Serski Las, karta 364, połączenie 15 | ⚠ brak statusu | — | [0750-podlaskie-098-143.md](0750-podlaskie-098-143.md) |
| 0751 | Podlaskie 099-143, DK16 | ⚠ brak statusu | — | [0751-podlaskie-099-143.md](0751-podlaskie-099-143.md) |
| 0752 | DK16 na południowo-wschodnim narożniku pola 099-144 | ⚠ brak statusu | — | [0752-podlaskie-099-144.md](0752-podlaskie-099-144.md) |
| 0753 | 0753. Frącki i Macharce, pole podlaskie-100-144 | ⚠ brak statusu | — | [0753-podlaskie-100-144.md](0753-podlaskie-100-144.md) |
| 0754 | Frącki, DK16, pole 101-144 | ⚠ brak statusu | — | [0754-podlaskie-101-144.md](0754-podlaskie-101-144.md) |
| 0755 | Frącki, połączenie 15, karta 369 | ⚠ brak statusu | — | [0755-fracki-dk16.md](0755-fracki-dk16.md) |
| 0756 | DK16 przez pole podlaskie-102-145 | ⚠ brak statusu | — | [0756-podlaskie-102-145.md](0756-podlaskie-102-145.md) |
| 0757 | 0757 — DK16 w Głębokim Brodzie, podlaskie-102-146 | ⚠ brak statusu | — | [0757-podlaskie-102-146.md](0757-podlaskie-102-146.md) |
| 0758 | podlaskie-103-146, DK16 przez las | ⚠ brak statusu | — | [0758-podlaskie-103-146.md](0758-podlaskie-103-146.md) |
| 0759 | DK16 w polu podlaskie-103-147 | ⚠ brak statusu | — | [0759-podlaskie-103-147.md](0759-podlaskie-103-147.md) |
| 0760 | Giby, karta 374, połączenie 15 | ⚠ brak statusu | — | [0760-giby-dk16.md](0760-giby-dk16.md) |
| 0761 | DK16 na południe od północnego szwu pola 103-149 | ⚠ brak statusu | — | [0761-podlaskie-103-149.md](0761-podlaskie-103-149.md) |
| 0762 | Podlaskie 103-150, karta 376 | ⚠ brak statusu | — | [0762-podlaskie-103-150.md](0762-podlaskie-103-150.md) |
| 0763 | DK66 przy Brańsku, podlaskie-089-077 | ⚠ brak statusu | — | [0763-podlaskie-089-077.md](0763-podlaskie-089-077.md) |
| 0764 | Patoki, DK66, pole 378 | ⚠ brak statusu | — | [0764-podlaskie-089-078.md](0764-podlaskie-089-078.md) |
| 0765 | Domanowo, podlaskie-088-078 | ⚠ brak statusu | — | [0765-podlaskie-088-078.md](0765-podlaskie-088-078.md) |
| 0766 | Domanowo i Mień, DK66 na karcie 380 | ⚠ brak statusu | — | [0766-podlaskie-087-078.md](0766-podlaskie-087-078.md) |
| 0767 | Podlaskie 087-079, karta 381 | ⚠ brak statusu | — | [0767-podlaskie-087-079.md](0767-podlaskie-087-079.md) |
| 0768 | 0768 — Podlaskie 086-079, DK66 przez most | ⚠ brak statusu | — | [0768-podlaskie-086-079.md](0768-podlaskie-086-079.md) |
| 0769 | podlaskie-086-080, karta 383 | ⚠ brak statusu | — | [0769-podlaskie-086-080.md](0769-podlaskie-086-080.md) |
| 0770 | podlaskie-085-080, DK66 | ⚠ brak statusu | — | [0770-podlaskie-085-080.md](0770-podlaskie-085-080.md) |
| 0771 | Wyliny-Ruś i Nowe Warele, karta 385 | ⚠ brak statusu | — | [0771-podlaskie-084-080.md](0771-podlaskie-084-080.md) |
| 0772 | Podlaskie 084-081, DK66 | ⚠ brak statusu | — | [0772-podlaskie-084-081.md](0772-podlaskie-084-081.md) |
| 0773 | DK66 w polu podlaskie-083-081 | ⚠ brak statusu | — | [0773-podlaskie-083-081.md](0773-podlaskie-083-081.md) |
| 0774 | Kuźnica, podlaskie-115-121 | ⚠ brak statusu | — | [0774-kuznica-podlaskie-115-121.md](0774-kuznica-podlaskie-115-121.md) |
| 0775 | Wizna, podlaskie-074-101 | ⚠ brak statusu | — | [0775-podlaskie-074-101.md](0775-podlaskie-074-101.md) |
| 0776 | Wizna, podlaskie-074-100 | ⚠ brak statusu | — | [0776-podlaskie-074-100.md](0776-podlaskie-074-100.md) |
| 0777 | 0777 — Podlaskie 082-081, karta 391 | ⚠ brak statusu | — | [0777-podlaskie-082-081.md](0777-podlaskie-082-081.md) |
| 0778 | Dąbrówka Kościelna, karta 392 | ⚠ brak statusu | — | [0778-podlaskie-082-082.md](0778-podlaskie-082-082.md) |
| 0779 | 0779 — Podlaskie 082-083, karta 393 | ⚠ brak statusu | — | [0779-podlaskie-082-083.md](0779-podlaskie-082-083.md) |
| 0780 | Szepietowo, karta 394 | ⚠ brak statusu | — | [0780-podlaskie-081-083.md](0780-podlaskie-081-083.md) |
| 0781 | Szepietowo, podlaskie-080-083 | ⚠ brak statusu | — | [0781-podlaskie-080-083.md](0781-podlaskie-080-083.md) |
| 0782 | podlaskie-080-084, DK66 we Włostach-Olszance | ⚠ brak statusu | — | [0782-podlaskie-080-084.md](0782-podlaskie-080-084.md) |
| 0783 | podlaskie-079-085, Wysokie Mazowieckie | ⚠ brak statusu | — | [0783-podlaskie-079-085.md](0783-podlaskie-079-085.md) |
| 0784 | Kramkowska i DK64, karta 398 | ⚠ brak statusu | — | [0784-podlaskie-073-100.md](0784-podlaskie-073-100.md) |
| 0785 | podlaskie-073-101, karta 399 | ⚠ brak statusu | — | [0785-podlaskie-073-101.md](0785-podlaskie-073-101.md) |
| 0786 | Boćki, podlaskie-098-073 | ⚠ brak statusu | — | [0786-podlaskie-098-073.md](0786-podlaskie-098-073.md) |
| 0787 | podlaskie-072-100, karta 401 | ⚠ brak statusu | — | [0787-podlaskie-072-100.md](0787-podlaskie-072-100.md) |
| 0788 | podlaskie-072-101, karta 402 | ⚠ brak statusu | — | [0788-podlaskie-072-101.md](0788-podlaskie-072-101.md) |
| 0789 | 0789 — Boćki, podlaskie-097-072 | ⚠ brak statusu | — | [0789-podlaskie-097-072.md](0789-podlaskie-097-072.md) |
| 0790 | DK64 przez pole podlaskie-071-100 | ⚠ brak statusu | — | [0790-podlaskie-071-100.md](0790-podlaskie-071-100.md) |
| 0791 | Podlaskie 097-071, karta 405 | ⚠ brak statusu | — | [0791-podlaskie-097-071.md](0791-podlaskie-097-071.md) |
| 0792 | Krasnoborki, karta 406 | ⚠ brak statusu | — | [0792-podlaskie-097-129.md](0792-podlaskie-097-129.md) |
| 0793 | Podlaskie 096-071, karta 407 | ⚠ brak statusu | — | [0793-podlaskie-096-071.md](0793-podlaskie-096-071.md) |
| 0794 | 0794 — Podlaskie 073-088, DK66 | ⚠ brak statusu | — | [0794-podlaskie-073-088.md](0794-podlaskie-073-088.md) |
| 0795 | Żelechy, DK64, karta 409 | ⚠ brak statusu | — | [0795-podlaskie-070-100.md](0795-podlaskie-070-100.md) |
| 0796 | Andryjanki, DK19, karta 410 | ⚠ brak statusu | — | [0796-podlaskie-096-070.md](0796-podlaskie-096-070.md) |
| 0797 | DK66, podlaskie-072-088 | ⚠ brak statusu | — | [0797-podlaskie-072-088.md](0797-podlaskie-072-088.md) |
| 0798 | 0798 — Podlaskie 069-100, karta 412 | ⚠ brak statusu | — | [0798-podlaskie-069-100.md](0798-podlaskie-069-100.md) |
| 0799 | podlaskie-096-069, karta 413 | ⚠ brak statusu | — | [0799-podlaskie-096-069.md](0799-podlaskie-096-069.md) |
| 0800 | Jasionowo i okolice, pole 414 | ⚠ brak statusu | — | [0800-podlaskie-097-131.md](0800-podlaskie-097-131.md) |
| 0801 | 0801 — Piotrowo, podlaskie-095-069 | ⚠ brak statusu | — | [0801-podlaskie-095-069.md](0801-podlaskie-095-069.md) |
| 0802 | podlaskie-094-069, karta 416 | ⚠ brak statusu | — | [0802-podlaskie-094-069.md](0802-podlaskie-094-069.md) |
| 0803 | podlaskie-068-100, karta 417 | ⚠ brak statusu | — | [0803-podlaskie-068-100.md](0803-podlaskie-068-100.md) |
| 0804 | DK63 Osowiec, karta 418 | ⚠ brak statusu | — | [0804-podlaskie-071-086.md](0804-podlaskie-071-086.md) |
| 0805 | podlaskie-094-068, karta 419 | ⚠ brak statusu | — | [0805-podlaskie-094-068.md](0805-podlaskie-094-068.md) |
| 0806 | Poryte-Jabłoń, karta 420 | ⚠ brak statusu | — | [0806-podlaskie-069-090.md](0806-podlaskie-069-090.md) |
| 0808 | Kleszczele, pole 422 | ⚠ brak statusu | — | [0808-kleszczele-podlaskie-107-068.md](0808-kleszczele-podlaskie-107-068.md) |
| 0809 | DK64 przez Elżbiecin, karta 423 | ⚠ brak statusu | — | [0809-podlaskie-067-100.md](0809-podlaskie-067-100.md) |
| 0810 | DK63, podlaskie-071-084 | ⚠ brak statusu | — | [0810-podlaskie-071-084.md](0810-podlaskie-071-084.md) |
| 0811 | podlaskie-094-067, karta 425 | ⚠ brak statusu | — | [0811-podlaskie-094-067.md](0811-podlaskie-094-067.md) |
| 0812 | podlaskie-071-083, karta 426 | ⚠ brak statusu | — | [0812-podlaskie-071-083.md](0812-podlaskie-071-083.md) |
| 0813 | Podlaskie 107-067, DK66 | ⚠ brak statusu | — | [0813-podlaskie-107-067.md](0813-podlaskie-107-067.md) |
| 0815 | Podlaskie 066-101, karta 429 | ⚠ brak statusu | — | [0815-region-podlaskie-066-101.md](0815-region-podlaskie-066-101.md) |
| 0816 | Czeremcha-Wieś, karta 430 | ⚠ brak statusu | — | [0816-podlaskie-107-066.md](0816-podlaskie-107-066.md) |
| 0817 | Stawiski, podlaskie-067-111 | ⚠ brak statusu | — | [0817-podlaskie-067-111.md](0817-podlaskie-067-111.md) |
| 0818 | podlaskie-067-112, karta 432 | ⚠ brak statusu | — | [0818-podlaskie-067-112.md](0818-podlaskie-067-112.md) |
| 0819 | DW648 nad S61 na zachód od Stawisk | ⚠ brak statusu | — | [0819-podlaskie-066-110.md](0819-podlaskie-066-110.md) |
| 0820 | podlaskie-067-113, karta 434 | ⚠ brak statusu | — | [0820-podlaskie-067-113.md](0820-podlaskie-067-113.md) |
| 0821 | węzeł DK66 i 1774B, podlaskie-107-065 | ⚠ brak statusu | — | [0821-podlaskie-107-065.md](0821-podlaskie-107-065.md) |
| 0822 | podlaskie-066-111, węzeł S61 i DW647 | ⚠ brak statusu | — | [0822-podlaskie-066-111.md](0822-podlaskie-066-111.md) |
| 0823 | podlaskie-067-114 | ⚠ brak statusu | — | [0823-podlaskie-067-114.md](0823-podlaskie-067-114.md) |
| 0824 | podlaskie-068-114, karta 438 | ⚠ brak statusu | — | [0824-podlaskie-068-114.md](0824-podlaskie-068-114.md) |
| 0825 | podlaskie-068-115, karta 439 | ⚠ brak statusu | — | [0825-podlaskie-068-115.md](0825-podlaskie-068-115.md) |
| 0827 | podlaskie-069-116, karta 441 | ⚠ brak statusu | — | [0827-podlaskie-069-116.md](0827-podlaskie-069-116.md) |
| 0828 | podlaskie-069-117, karta 442 | ⚠ brak statusu | — | [0828-podlaskie-069-117.md](0828-podlaskie-069-117.md) |
| 0829 | Wojsławy, podlaskie-069-118 | ⚠ brak statusu | — | [0829-podlaskie-069-118.md](0829-podlaskie-069-118.md) |
| 0830 | podlaskie-070-118, karta 444 | ⚠ brak statusu | — | [0830-podlaskie-070-118.md](0830-podlaskie-070-118.md) |
| 0831 | 0831 — S61 i dojazdy lokalne na polu podlaskie-070-119 | ⚠ brak statusu | — | [0831-podlaskie-070-119.md](0831-podlaskie-070-119.md) |
| 0832 | Czeremcha, podlaskie-108-065 | ⚠ brak statusu | — | [0832-podlaskie-108-065.md](0832-podlaskie-108-065.md) |
| 0833 | podlaskie-064-102, S61 / DK63 i łącznice DK64 | ⚠ brak statusu | — | [0833-podlaskie-064-102.md](0833-podlaskie-064-102.md) |
| 0834 | 0834 — Stawiszcze, podlaskie-108-064 | ⚠ brak statusu | — | [0834-podlaskie-108-064.md](0834-podlaskie-108-064.md) |
| 0835 | Jednaczewo, pole 449, podlaskie-063-102 | ⚠ brak statusu | — | [0835-podlaskie-063-102.md](0835-podlaskie-063-102.md) |
| 0836 | Podlaskie 063-101, karta 450 | ⚠ brak statusu | — | [0836-podlaskie-063-101.md](0836-podlaskie-063-101.md) |
| 0837 | Augustów, podlaskie-091-136 | ⚠ brak statusu | — | [0837-podlaskie-091-136.md](0837-podlaskie-091-136.md) |
| 0838 | podlaskie-063-095, karta 452 | ⚠ brak statusu | — | [0838-podlaskie-063-095.md](0838-podlaskie-063-095.md) |
| 0839 | Żarnowo Pierwsze, karta 453 | ⚠ brak statusu | — | [0839-podlaskie-090-136.md](0839-podlaskie-090-136.md) |
| 0840 | Podlaskie 063-094, kontrola DW677 i S61 | ⚠ brak statusu | — | [0840-podlaskie-063-094.md](0840-podlaskie-063-094.md) |
| 0841 | Żarnowo Drugie, DK16, pole 089-136 | ⚠ brak statusu | — | [0841-podlaskie-089-136.md](0841-podlaskie-089-136.md) |
| 0842 | Augustów, Szosa do Sejn (podlaskie-094-137) | ⚠ brak statusu | — | [0842-podlaskie-094-137.md](0842-podlaskie-094-137.md) |
| 0843 | 0843 — Podlaskie 108-063, karta 457 | ⚠ brak statusu | — | [0843-podlaskie-108-063.md](0843-podlaskie-108-063.md) |
| 0844 | DK16, podlaskie-088-136 | ⚠ brak statusu | — | [0844-podlaskie-088-136.md](0844-podlaskie-088-136.md) |
| 0845 | 0845 — Nowe Kupiski, podlaskie-062-101 | ⚠ brak statusu | — | [0845-podlaskie-062-101.md](0845-podlaskie-062-101.md) |
| 0846 | 0846 — Stare i Nowe Kupiski, podlaskie-062-100 | ⚠ brak statusu | — | [0846-podlaskie-062-100.md](0846-podlaskie-062-100.md) |
| 0847 | 0847 — Stare Kupiski, podlaskie-062-099 | ⚠ brak statusu | — | [0847-podlaskie-062-099.md](0847-podlaskie-062-099.md) |
| 0848 | Jarnuty, podlaskie-062-098 | ⚠ brak statusu | — | [0848-jarnuty-s61.md](0848-jarnuty-s61.md) |
| 0849 | Połowce, podlaskie-109-063 (karta 463) | ⚠ brak statusu | — | [0849-podlaskie-109-063.md](0849-podlaskie-109-063.md) |
| 0850 | 0850 · Podlaskie 062-097 · karta 464 | ⚠ brak statusu | — | [0850-podlaskie-062-097.md](0850-podlaskie-062-097.md) |
| 0851 | Jeziorki, podlaskie-087-136 | ⚠ brak statusu | — | [0851-podlaskie-087-136.md](0851-podlaskie-087-136.md) |
| 0852 | Augustów, pole podlaskie-090-137 | ⚠ brak statusu | — | [0852-podlaskie-090-137.md](0852-podlaskie-090-137.md) |
| 0853 | Podlaskie 062-094, karta 467 | ⚠ brak statusu | — | [0853-podlaskie-062-094.md](0853-podlaskie-062-094.md) |
| 0854 | 0854 — Podlaskie 086-136, DK16 | ⚠ brak statusu | — | [0854-podlaskie-086-136.md](0854-podlaskie-086-136.md) |
| 0855 | Ratowo-Piotrowo i MOP Chomentowo | ⚠ brak statusu | — | [0855-podlaskie-062-093.md](0855-podlaskie-062-093.md) |
| 0856 | Nowe Kupiski, podlaskie-061-100 | ⚠ brak statusu | — | [0856-podlaskie-061-100.md](0856-podlaskie-061-100.md) |
| 0857 | podlaskie-061-099, węzeł na granicy pola | ⚠ brak statusu | — | [0857-podlaskie-061-099.md](0857-podlaskie-061-099.md) |
| 0858 | Grzymały Szczepankowskie, pole (-39, -2) | ⚠ brak statusu | — | [0858-podlaskie-061-098.md](0858-podlaskie-061-098.md) |
| 0859 | Rutki, podlaskie-086-137 | ⚠ brak statusu | — | [0859-podlaskie-086-137.md](0859-podlaskie-086-137.md) |
| 0860 | podlaskie-061-093, S61 przy Chomentowie | ⚠ brak statusu | — | [0860-podlaskie-061-093.md](0860-podlaskie-061-093.md) |
| 0861 | Podlaskie 061-092, S61 i przejazd 1951B | ⚠ brak statusu | — | [0861-podlaskie-061-092.md](0861-podlaskie-061-092.md) |
| 0862 | Rutki Nowe, DK16, karta 476 | ⚠ brak statusu | — | [0862-podlaskie-085-137.md](0862-podlaskie-085-137.md) |
| 0863 | Podlaskie 061-091, karta 477 | ⚠ brak statusu | — | [0863-podlaskie-061-091.md](0863-podlaskie-061-091.md) |
| 0864 | Podlaskie 060-091, karta 478 | ⚠ brak statusu | — | [0864-podlaskie-060-091.md](0864-podlaskie-060-091.md) |
| 0865 | 0865 — Stara Jakać, kontrola S61 i DW677 | ⚠ brak statusu | — | [0865-podlaskie-060-090.md](0865-podlaskie-060-090.md) |
| 0866 | podlaskie-060-089, karta 480 | ⚠ brak statusu | — | [0866-podlaskie-060-089.md](0866-podlaskie-060-089.md) |
| 0868 | 0868. Słochy Annopolskie i Siemiatycze, pole 092-058 | ⚠ brak statusu | — | [0868-podlaskie-092-058.md](0868-podlaskie-092-058.md) |
| 0869 | Czerwone i Kolno, DK63 (058-112) | ⚠ brak statusu | — | [0869-podlaskie-058-112.md](0869-podlaskie-058-112.md) |
| 0870 | Czerwone, DK63, karta 484 | ⚠ brak statusu | — | [0870-podlaskie-058-113.md](0870-podlaskie-058-113.md) |
| 0871 | 0871 — Wincenta, DK63 na kaflu podlaskie-058-114 | ⚠ brak statusu | — | [0871-wincenta-dk63.md](0871-wincenta-dk63.md) |
| 0872 | Drohiczyn, podlaskie-085-058 | ⚠ brak statusu | — | [0872-drohiczyn-dk62.md](0872-drohiczyn-dk62.md) |
| 0873 | S61, Jankielówka i Ziółkowo, karta 487 | ⚠ brak statusu | — | [0873-podlaskie-085-142.md](0873-podlaskie-085-142.md) |
| 0874 | Korytki, S61 na polu podlaskie-085-141 | ⚠ brak statusu | — | [0874-podlaskie-085-141.md](0874-podlaskie-085-141.md) |
| 0875 | Wólka Zamkowa, podlaskie-084-058 | ⚠ brak statusu | — | [0875-podlaskie-084-058.md](0875-podlaskie-084-058.md) |
| 0876 | 0876 — Podlaskie 084-059, DK62 i dojazdy | ⚠ brak statusu | — | [0876-podlaskie-084-059.md](0876-podlaskie-084-059.md) |
| 0877 | Podlaskie 083-059, DK62 | ⚠ brak statusu | — | [0877-podlaskie-083-059.md](0877-podlaskie-083-059.md) |
| 0878 | Podlaskie 082-059, most DK62 | ⚠ brak statusu | — | [0878-podlaskie-082-059.md](0878-podlaskie-082-059.md) |
| 0879 | Wincenta, DK63, karta 493 | ⚠ brak statusu | — | [0879-podlaskie-057-114.md](0879-podlaskie-057-114.md) |
| 0880 | Planta, węzeł S61 i DK8, podlaskie-085-143 | ⚠ brak statusu | — | [0880-podlaskie-085-143.md](0880-podlaskie-085-143.md) |
| 0881 | DK62, podlaskie-082-058 | ⚠ brak statusu | — | [0881-podlaskie-082-058.md](0881-podlaskie-082-058.md) |
| 0882 | Raczki, karta 496, pole podlaskie-085-144 | ⚠ brak statusu | — | [0882-podlaskie-085-144.md](0882-podlaskie-085-144.md) |
| 0883 | Giby, DK16 na zachodnim szwie, karta 497 | ⚠ brak statusu | — | [0883-podlaskie-104-148.md](0883-podlaskie-104-148.md) |
| 0884 | Poddubówek, karta 498 | ⚠ brak statusu | — | [0884-podlaskie-088-148.md](0884-podlaskie-088-148.md) |
| 0885 | Podlaskie 104-150, karta 499 | ⚠ brak statusu | — | [0885-podlaskie-104-150.md](0885-podlaskie-104-150.md) |
| 0886 | Zielone Kamedulskie, S61 (podlaskie-088-149) | ⚠ brak statusu | — | [0886-podlaskie-088-149.md](0886-podlaskie-088-149.md) |
| 0887 | 0887 — Podlaskie 104-151, DK16 pod Sejnami | ⚠ brak statusu | — | [0887-podlaskie-104-151.md](0887-podlaskie-104-151.md) |
| 0888 | Podlasie 105-151, karta 502 | ⚠ brak statusu | — | [0888-podlaskie-105-151.md](0888-podlaskie-105-151.md) |
| 0889 | Suwałki, węzeł S61 i DW653, karta 503 | ⚠ brak statusu | — | [0889-podlaskie-088-150.md](0889-podlaskie-088-150.md) |
| 0890 | Poćkuny, karta 504, plan 422 | ⚠ brak statusu | — | [0890-podlaskie-105-152.md](0890-podlaskie-105-152.md) |
| 0891 | Suwałki, podlaskie-088-151 | ⚠ brak statusu | — | [0891-podlaskie-088-151.md](0891-podlaskie-088-151.md) |
| 0892 | podlaskie-105-153, karta 506 | ⚠ brak statusu | — | [0892-podlaskie-105-153.md](0892-podlaskie-105-153.md) |
| 0893 | Podlaskie 106-153, Ogrodniki | ⚠ brak statusu | — | [0893-podlaskie-106-153.md](0893-podlaskie-106-153.md) |
| 0894 | 0894 — Bród Nowy i zachodnie obrzeże Suwałk | ⚠ brak statusu | — | [0894-podlaskie-088-152.md](0894-podlaskie-088-152.md) |
| 0895 | Hołny Wolmera, karta 509 | ⚠ brak statusu | — | [0895-podlaskie-107-153.md](0895-podlaskie-107-153.md) |
| 0896 | Biała Woda i Suwałki, podlaskie-089-153 | ⚠ brak statusu | — | [0896-podlaskie-089-153.md](0896-podlaskie-089-153.md) |
| 0897 | Suwałki, podlaskie-090-153 | ⚠ brak statusu | — | [0897-podlaskie-090-153.md](0897-podlaskie-090-153.md) |
| 0898 | Osinki i Suwałki, karta 512 | ⚠ brak statusu | — | [0898-podlaskie-091-153.md](0898-podlaskie-091-153.md) |
| 0899 | Podlaskie 107-154, karta 513 | ⚠ brak statusu | — | [0899-podlaskie-107-154.md](0899-podlaskie-107-154.md) |
| 0900 | podlaskie-091-154, karta 514 | ⚠ brak statusu | — | [0900-podlaskie-091-154.md](0900-podlaskie-091-154.md) |
| 0901 | Bilwinowo i Węgielnia, karta 515 | ⚠ brak statusu | — | [0901-podlaskie-092-154.md](0901-podlaskie-092-154.md) |
| 0903 | Jasionowo, podlaskie-092-155 | ⚠ brak statusu | — | [0903-podlaskie-092-155.md](0903-podlaskie-092-155.md) |
| 0904 | Podlaskie 092-156, karta 518 | ⚠ brak statusu | — | [0904-podlaskie-092-156.md](0904-podlaskie-092-156.md) |
| 0905 | Podlaskie 093-156, karta 519 | ⚠ brak statusu | — | [0905-podlaskie-093-156.md](0905-podlaskie-093-156.md) |
| 0906 | podlaskie-093-157, karta 520 | ⚠ brak statusu | — | [0906-podlaskie-093-157.md](0906-podlaskie-093-157.md) |
| 0907 | podlaskie-093-158, karta 521 | ⚠ brak statusu | — | [0907-podlaskie-093-158.md](0907-podlaskie-093-158.md) |
| 0908 | 0908 — podlaskie-094-158, karta 522 | ⚠ brak statusu | — | [0908-podlaskie-094-158.md](0908-podlaskie-094-158.md) |
| 0909 | Szypliszki, karta 523 | ⚠ brak statusu | — | [0909-podlaskie-094-159.md](0909-podlaskie-094-159.md) |
| 0910 | Szypliszki, podlaskie-094-160 | ⚠ brak statusu | — | [0910-podlaskie-094-160.md](0910-podlaskie-094-160.md) |
| 0911 | podlaskie-095-160, S61 i DW662 | ⚠ brak statusu | — | [0911-podlaskie-095-160.md](0911-podlaskie-095-160.md) |
| 0912 | Sadzawki, karta 526 | ⚠ brak statusu | — | [0912-podlaskie-095-161.md](0912-podlaskie-095-161.md) |
| 0913 | Budzisko, pole 527, granica S61/A5 | ⚠ brak statusu | — | [0913-podlaskie-095-162.md](0913-podlaskie-095-162.md) |
| 0914 | Szczuczyn, podlaskie-070-121 | ⚠ brak statusu | — | [0914-podlaskie-070-121.md](0914-podlaskie-070-121.md) |
| 0915 | Szczuczyn, podlaskie-071-121 | ⚠ brak statusu | — | [0915-podlaskie-071-121.md](0915-podlaskie-071-121.md) |
| 0916 | podlaskie-072-121, karta 530 | ⚠ brak statusu | — | [0916-podlaskie-072-121.md](0916-podlaskie-072-121.md) |
| 0917 | podlaskie-072-122, węzeł S61 i DW665 | ⚠ brak statusu | — | [0917-podlaskie-072-122.md](0917-podlaskie-072-122.md) |
| 0918 | podlaskie-072-123, karta 532 | ⚠ brak statusu | — | [0918-podlaskie-072-123.md](0918-podlaskie-072-123.md) |
| 0919 | Bęćkowo, S61 i dojazdy lokalne | ⚠ brak statusu | — | [0919-podlaskie-071-123.md](0919-podlaskie-071-123.md) |
| 0920 | Chojnowo, DK58, pole 069-121 | ⚠ brak statusu | — | [0920-podlaskie-069-121.md](0920-podlaskie-069-121.md) |
| 0921 | Tarachy, podlaskie-071-124 | ⚠ brak statusu | — | [0921-podlaskie-071-124.md](0921-podlaskie-071-124.md) |
| 0922 | Czarnówek, DK58, podlaskie-068-121 | ⚠ brak statusu | — | [0922-podlaskie-068-121.md](0922-podlaskie-068-121.md) |
| 0923 | podlaskie-070-124, karta 537 | ⚠ brak statusu | — | [0923-podlaskie-070-124.md](0923-podlaskie-070-124.md) |
| 0924 | DK58, podlaskie-067-121, karta 538 | ⚠ brak statusu | — | [0924-podlaskie-067-121.md](0924-podlaskie-067-121.md) |
| 0925 | DK63 w podlaskie-072-082 | ⚠ brak statusu | — | [0925-podlaskie-072-082.md](0925-podlaskie-072-082.md) |
| 0926 | Dmochy, DK63 na polu podlaskie-072-081 | ⚠ brak statusu | — | [0926-podlaskie-072-081.md](0926-podlaskie-072-081.md) |
| 0927 | podlaskie-072-080, karta 541 | ⚠ brak statusu | — | [0927-podlaskie-072-080.md](0927-podlaskie-072-080.md) |
| 0928 | 0928 — Czyżew-Sutki, karta 542 | ⚠ brak statusu | — | [0928-podlaskie-073-080.md](0928-podlaskie-073-080.md) |
| 0929 | 0929 — Czyżew, podlaskie-073-079, karta 543 | ⚠ brak statusu | — | [0929-podlaskie-073-079.md](0929-podlaskie-073-079.md) |
| 0930 | Czyżew, podlaskie-074-079 | ⚠ brak statusu | — | [0930-podlaskie-074-079.md](0930-podlaskie-074-079.md) |
| 0931 | podlaskie-074-078, karta 545 | ⚠ brak statusu | — | [0931-podlaskie-074-078.md](0931-podlaskie-074-078.md) |
| 0932 | DK63 i dojazdy w podlaskie-074-077 | ⚠ brak statusu | — | [0932-podlaskie-074-077.md](0932-podlaskie-074-077.md) |
| 0933 | Szulborze-Kozy, karta 547, podlaskie-074-076 | ⚠ brak statusu | — | [0933-podlaskie-074-076.md](0933-podlaskie-074-076.md) |
| 0934 | Podlaskie 073-076, kontrola DK63 | ⚠ brak statusu | — | [0934-region-podlaskie-073-076.md](0934-region-podlaskie-073-076.md) |
| 0935 | Łomża, podlaskie-065-098 | ⚠ brak statusu | — | [0935-podlaskie-065-098.md](0935-podlaskie-065-098.md) |
| 0936 | 0936. Kolno – dojazd do placu od zachodu | ⚠ brak statusu | — | [0936-podlaskie-061-111.md](0936-podlaskie-061-111.md) |
| 0937 | Stary Gromadzyn, karta 551 | ⚠ brak statusu | — | [0937-podlaskie-060-113.md](0937-podlaskie-060-113.md) |
| 0938 | północny dojazd do Kolna, podlaskie-059-113 | ⚠ brak statusu | — | [0938-podlaskie-059-113.md](0938-podlaskie-059-113.md) |
| 0939 | DW647, zachodni dojazd do Kolna | ⚠ brak statusu | — | [0939-podlaskie-058-111.md](0939-podlaskie-058-111.md) |
| 0940 | Zabiele i Przymiarki, pole 554 | ⚠ brak statusu | — | [0940-podlaskie-057-111.md](0940-podlaskie-057-111.md) |
| 0941 | Suwałki, Papiernia i dojazd do strefy | ⚠ brak statusu | — | [0941-podlaskie-090-148.md](0941-podlaskie-090-148.md) |
| 0942 | Suwałki, podlaskie-090-149 | ⚠ brak statusu | — | [0942-podlaskie-090-149.md](0942-podlaskie-090-149.md) |
| 0943 | Marynowo, podlaskie-102-151 | ⚠ brak statusu | — | [0943-podlaskie-102-151.md](0943-podlaskie-102-151.md) |
| 0944 | Podlaskie 104-152, wschodni dojazd do Sejn | ⚠ brak statusu | — | [0944-podlaskie-104-152.md](0944-podlaskie-104-152.md) |
| 0945 | DW651 na północ od Sejn | ⚠ brak statusu | — | [0945-region-podlaskie-102-153.md](0945-region-podlaskie-102-153.md) |
| 0946 | podejście do Sejn od północy | ⚠ brak statusu | — | [0946-podlaskie-103-153.md](0946-podlaskie-103-153.md) |
| 0947 | Gawiniańce, podlaskie-104-153 | ⚠ brak statusu | — | [0947-podlaskie-104-153.md](0947-podlaskie-104-153.md) |
| 0948 | Dubiny, DW685 (karta 562) | ⚠ brak statusu | — | [0948-podlaskie-115-080.md](0948-podlaskie-115-080.md) |
| 0949 | 0949 — Podlaskie 116-080, dojazd do zabudowy | ⚠ brak statusu | — | [0949-podlaskie-116-080.md](0949-podlaskie-116-080.md) |
| 0950 | podlaskie-114-079, zachodni dojazd do Hajnówki | ⚠ brak statusu | — | [0950-podlaskie-114-079.md](0950-podlaskie-114-079.md) |
| 0951 | Hajnówka, podlaskie-114-078 | ⚠ brak statusu | — | [0951-podlaskie-114-078.md](0951-podlaskie-114-078.md) |
| 0952 | Hajnówka, podlaskie-116-078 | ⚠ brak statusu | — | [0952-hajnowka-116-078.md](0952-hajnowka-116-078.md) |
| 0953 | Hajnówka, pole podlaskie-116-077 | ⚠ brak statusu | — | [0953-podlaskie-116-077.md](0953-podlaskie-116-077.md) |
| 0954 | Suwałki i Krzywe, podlaskie-091-150 | ⚠ brak statusu | — | [0954-podlaskie-091-150.md](0954-podlaskie-091-150.md) |
| 0955 | 0955 — Suwałki, podlaskie-091-151 | ⚠ brak statusu | — | [0955-podlaskie-091-151.md](0955-podlaskie-091-151.md) |
| 0956 | Mała Huta i Okuniowiec, karta 570 | ⚠ brak statusu | — | [0956-podlaskie-092-151.md](0956-podlaskie-092-151.md) |
| 0957 | Lipiny, podlaskie-117-079, karta 571 | ⚠ brak statusu | — | [0957-podlaskie-117-079.md](0957-podlaskie-117-079.md) |
| 0958 | 0958 — Lipiny, DW689 na wschód od Hajnówki | ⚠ brak statusu | — | [0958-podlaskie-118-077.md](0958-podlaskie-118-077.md) |
| 0959 | Podlaskie 061-114, kandydat na przejazd S–E | ⚠ brak statusu | — | [0959-podlaskie-061-114.md](0959-podlaskie-061-114.md) |
| 0960 | 0960 — Podlasie, luki NMT i granica kraju | ⚠ brak statusu | — | [0960-podlasie-luki-nmt-prg.md](0960-podlasie-luki-nmt-prg.md) |
| 0961 | Tekstury prototypów laboratorium KTL | ⚠ brak statusu | — | [0961-ktl-tekstury-prototypow.md](0961-ktl-tekstury-prototypow.md) |
| 0962 | Cienie i osadzenie drzew w laboratorium KTL | ⚠ brak statusu | — | [0962-ktl-cienie-i-osadzenie-drzew.md](0962-ktl-cienie-i-osadzenie-drzew.md) |
| 0963 | Ciągły obrys skarpy i ażurowe pylony far-field | przyjęte w generatorze; kontrola playera po regeneracji pozostaje otwarta. | 2026-11-20 | [0963-ciagly-obrys-skarpy-i-kratownice-far-field.md](0963-ciagly-obrys-skarpy-i-kratownice-far-field.md) |
| 0964 | przekrój mostu poza obiema jezdniami | Accepted — naprawa zlecona przez właściciela, 2026-11-20, `bridge-kerb-cli`. | 2026-11-20 | [0964-mosty-przekroj-poza-jezdniami.md](0964-mosty-przekroj-poza-jezdniami.md) |
| 0965 | Budżet Low tła po wprowadzeniu kratownic | Proposed, 2026-11-21, c-regress-cli. | 2026-11-21 | [0965-far-field-low-budget-po-kratownicach.md](0965-far-field-low-budget-po-kratownicach.md) |
| 0966 | · Skórki PC (D105) | ⚠ brak statusu | — | [0966-ui-skorki.md](0966-ui-skorki.md) |
| 0967 | Przęsła linii napowietrznych w laboratorium KTL | ⚠ brak statusu | — | [0967-ktl-przewody-linii.md](0967-ktl-przewody-linii.md) |
| 0968 | Szew KTL etapu 3 ze sceną etapu 1–2 | ⚠ brak statusu | — | [0968-ktl-szew-scena.md](0968-ktl-szew-scena.md) |
| DRAFT | DRAFT B-018 — Świerk ogrodowy z konarami | propozycja, 2026-12-02. Numer po odbiorze lidera. Powiązane ADR 0124, 0132, 0163, 0170, 0187, 0308. | 2026-12-02 | [DRAFT-b018-swierk-ogrodowy.md](DRAFT-b018-swierk-ogrodowy.md) |
| DRAFT | B-037 — Równoległe parkowanie z osi drogi i sylwetki LOD2 | ⚠ brak statusu | — | [DRAFT-b037-parkowanie-przykraweznikowe.md](DRAFT-b037-parkowanie-przykraweznikowe.md) |
| DRAFT | ADR draft — Oznakowanie zamknięć krawędzi świata (B-038) | propozycja po odbiorze offline, do sprawdzenia w Win64 High po przebudowie #12. Powiązane ADR 0082, 0141, 0169 i 0353. | — | [DRAFT-b038-oznakowanie-zamkniec.md](DRAFT-b038-oznakowanie-zamkniec.md) |
| DRAFT | B-043 — Zachodni szczyt Kuronia 3 | ⚠ brak statusu | — | [DRAFT-b043-szczyt-kuronia3.md](DRAFT-b043-szczyt-kuronia3.md) |
| DRAFT | B-044 — Cokół, attyka i południowy łącznik hali przy Kuronia | propozycja do odbioru po eksporcie Dojlid. Źródła projektu to recenzje s19-0179, s20-0185 i s20-0196 oraz ADR 0185 i 0242. | — | [DRAFT-b044-hala-przy-kuronia.md](DRAFT-b044-hala-przy-kuronia.md) |
| DRAFT | B-047 — Ogrodzenie i wjazd Kuronia 3 | propozycja do odbioru po eksporcie Dojlid. | — | [DRAFT-b047-ogrodzenie-i-wjazd-kuronia3.md](DRAFT-b047-ogrodzenie-i-wjazd-kuronia3.md) |
| DRAFT | B-055 — wspólny styk pasa 09R/27L i łąki Krywlany | propozycja do integracji po fali 20. Kontrola offline wykonana. Odbiór High w Unity po odtworzeniu obu kafli. | — | [DRAFT-b055-krywlany-pas.md](DRAFT-b055-krywlany-pas.md) |
| DRAFT | B-057 · Obróbka i dojście do bram hali przy Kuronia | ⚠ brak statusu | — | [DRAFT-b057-obrobka-i-podjazd-bram.md](DRAFT-b057-obrobka-i-podjazd-bram.md) |
| DRAFT | ADR — Kotwice niwelety na szwach buildu 12 | ⚠ brak statusu | — | [DRAFT-build12-kotwice-niwelety.md](DRAFT-build12-kotwice-niwelety.md) |
| DRAFT | ADR DRAFT (numer nada lider) — D84: pełny model kabiny w każdej scenie jazdy na PC, plastik deski bez skanu skóry | propozycja (gałąź `cabin-pc-s23`), 2026-11-16. Rendery ocenia `visual-critic` — nie autor. | 2026-11-16 | [DRAFT-d84-kabina-pc-jedna-sciezka-instalacji.md](DRAFT-d84-kabina-pc-jedna-sciezka-instalacji.md) |
| DRAFT | ADR (projekt) — oferty przewozu na drogach etapu 1 | ⚠ brak statusu | — | [DRAFT-etap1-zlecenia.md](DRAFT-etap1-zlecenia.md) |
| DRAFT | ADR roboczy — dominanta Suchowoli z obwodowej DK8 | propozycja do integracji fali 24. Powiązane ADR 0070, 0203, 0221 i 0320. | — | [DRAFT-hero-dw670-suchowola.md](DRAFT-hero-dw670-suchowola.md) |
| DRAFT | ADR roboczy — hero assety Supraśla na DW676 | ⚠ brak statusu | — | [DRAFT-hero-dw676-suprasl.md](DRAFT-hero-dw676-suprasl.md) |
| DRAFT | ADR DRAFT — przeprawa DK65 i kratownice kolejowe w Osowcu | ⚠ brak statusu | — | [DRAFT-most-dk65-biebrza-osowiec.md](DRAFT-most-dk65-biebrza-osowiec.md) |
| DRAFT | ADR DRAFT — most belkowy DW678 przez Narew w Bokinach | propozycja do fali 20, gałąź `codex-hero-narew-dw678-s25`. Powiązane ADR 0067, 0317, 0320 i 0330. | — | [DRAFT-most-dw678-bokiny.md](DRAFT-most-dw678-bokiny.md) |
