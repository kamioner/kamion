# Vehicle reference data — tractor 4x2 + curtainsider semi-trailer (Stage 2)

Every number used by the physics model, with unit, source and status:

- **SOURCED**: taken from a cited public document.
- **DERIVED**: computed from SOURCED values or from geometry (the calculation is given).
- **WORKING_VALUE**: engineering estimate for this vehicle class, **not** backed by a cited source. These need to be replaced or confirmed later (measurement, literature, OEM data).

The data files are the authority. This table documents them:
`game/Assets/_Project/Vehicle/Physics/Definitions/Data/*.json` (`schemaVersion` 1).

The vehicle is a **generic fictional** modern EU 4x2 long-haul tractor with a high sleeper cab (docs/07, decision D6). It copies no specific OEM model. Where an OEM document is cited, it is used only as a **class reference**.

## Sources

| ID | Source |
|---|---|
| S1 | Volvo Trucks fact sheet D13K500, EU6SCR, version 10 (2025-06-16), https://stpi.it.volvo.com/STPIFiles/Volvo/FactSheet/D13K500_Eng_010_338550297.pdf. **The PDF was downloaded and its text read on 2026-11-09** (Stage 2). It states: max power 368 kW (500 hp) at 1530–1800 rpm; max torque 2500 Nm at 980–1270 rpm; max revs 2100 rpm; economy range 950–1400 rpm, optimum 1100–1300 rpm; exhaust brake (EPG) 200 kW at 2300 rpm; engine brake (VEB+) 375 kW at 2300 rpm; 12.8 dm³, 6 cylinders; dry weight about 1100 kg. Used as a **class reference** only. Status upgraded from "search summary" to **SOURCED (document opened)**. |
| S2 | ZF product data sheet "TraXon", https://www.zf.com/public/org/Product-data-sheet_TraXon-Torque_71520.pdf. **The PDF was downloaded and its text read on 2026-11-09.** Standard ratios for 12 TX 2610/3420 SO (and the Intarder variants 2611/3421): 12.92, 9.98, 7.69, 5.94, 4.57, 3.53, 2.83, 2.19, 1.68, 1.30, 1.00, 0.77; reverse R1–R4 12.03, 9.29, 2.64, 2.04. Max input torque 2600 / 3400 Nm. "ZF-Intarder with up to 4,000 Nm/600 kW braking torque/power". Class reference. Status upgraded to **SOURCED (document opened)**. |
| S3 | Council Directive 92/6/EEC, as amended by 2002/85/EC (speed limitation devices; N3 at 90 km/h). docs/04 §5 also lists the 90 km/h limiter as a fact to verify. Not re-opened in Stage 2. |
| S4 | ETRTO / ISO tyre size designation, used geometrically: 315/80 R22.5 means section width 315 mm, aspect ratio 80 %, rim diameter 22.5 in; 385/65 R22.5 likewise. |
| S5 | UN Regulation No. 13, Annex 4 (file name `UN_R013_02.pdf`; the text itself carries the "10 series of amendments" approval-mark example, so the series is 10, not "02"; errata ADR 0201), English/Japanese parallel text published by MLIT Japan, https://www.mlit.go.jp/jidosha/un/UN_R013_02.pdf, **downloaded and read 2026-11-09** (35 pages, Annexes 1–4). Verified in the text: MFDD definition; Type-IIA (para 1.8.2: laden, energy equivalent to 30 km/h on a 7 % down-gradient over 6 km, service/secondary/parking brakes not engaged; engine-brake-only tolerance ±5 km/h); secondary braking for category N: s ≤ 0.15 v + 2 v²/115 (para 2.2.1, dm ≥ 2.2 m/s²), tested for N3 from **40 km/h** (para 2.2.4) → s ≤ 33.8 m (errata ADR 0201: this row used to quote "2 v²/130" from 60 km/h, which is the M2/M3 formula; the Japanese column of the PDF prints /130 at this place, the English text says "Category N: 0.15 v + (2v2/115)" — S9 R3-151, R3-162); residual braking after a transmission failure (para 2.4.1), N3 laden from 40 km/h: s ≤ 0.15 v + (100/30)·v²/115 = **52.4 m**, dm ≥ 1.3 m/s² (S9 R3-161, page 31 viewed as an image); parking brake holds the laden vehicle on 18 % (para 2.3.1) and the towing vehicle's parking brake holds the combination on 12 % (para 2.3.2); response time: braking force on the least favourably placed axle within 0.6 s (para 4.1.1; for compressed-air systems deemed met by Annex 6, which is **not** in this document). N3 type-0 limits (engine disconnected): 60 km/h, s ≤ 0.15 v + v²/130 = 36.7 m, dm ≥ 5.0 m/s²; engine connected: 0.80 vmax (≤ 90 km/h), s ≤ 0.15 v + v²/103.5, dm ≥ 4.0 m/s² — **SOURCED** via S9 (R13 Rev.3 p. 43 and this text pp. 27–28 viewed as images, identical; R3-139…142, R3-159/160). 80→0 ≤ 61.2 m is only an extrapolation of the formula. |
| S6 | Load index table (ISO 4209 / ETRTO): load index 160 = 4500 kg per single tire. Used only as a plausibility bound for 385/65 R22.5 trailer tires; not re-opened, treat as UNVERIFIED. (Load index 156 = 4000 kg is used in S7 the same way, same status.) |
| S7 | Bridgestone M-STEER 001 datasheet, https://www.bigtyres.co.uk/media/landingpages/documents/bridgestone_m-steer-001_datasheet.pdf, **downloaded and its text read on 2026-11-09**. Rows used: 315/80 R22.5 156/150 K: overall diameter 1092 mm, static loaded radius 507 mm; 385/65 R22.5 160 K: overall diameter 1086 mm, static loaded radius 502 mm. The sheet does not state the load and pressure at which the static loaded radius was measured. The usual data-book convention is the maximum single load at its pressure, but that convention is UNVERIFIED here. Used for a secant radial stiffness (class reference, one manufacturer). |
| S8 | Hendrickson "HT Series trailer air suspensions" brochure L632, https://www.hendrickson-intl.com/getattachment/36dba227-370f-48b6-8fe3-de02635fec76/L632.pdf, **downloaded and its text read on 2026-11-09**. Used statement: HT250T is "excellent for high travel suspension applications (up to 5.9 in.)", that is 150 mm total travel for a high-travel trailer air suspension. Class reference (US product) for the order of trailer axle travel only. |
| S9 | Research package R3 "truck-parameters" (`research/cloud2/truck-parameters/`, `manifest.csv` rows R3-xxx, reviewed in `docs/reports/REVIEW-2026-11-14-s20-cloud2-r3.md`). Manufacturer data sheets (tractor 4x2 model-range sheet, tyre data books of three manufacturers) and UN R13 texts; numbers checked by the reviewer on the page images. Brand names stay in the manifest (source identification), not in game data. Used in ADR 0201: axle loads R3-012…014, tyre radii R3-108…118, R13 R3-139…162. |

Literature quoted in check rationales but **not opened** (UNVERIFIED): static rollover threshold of laden tractor-semitrailers about 0.3–0.45 g (UMTRI / Winkler); rearward amplification of tractor-semitrailers about 1.0–1.3; EU weights and dimensions (Directive 96/53/EC: 13.6 m semitrailer, 2.55 m width, kingpin-to-rear 12.0 m, front swing radius 2.04 m, drive axle 11.5 t, tridem 24 t, 40 t GCW).

## Mass and geometry (`tractor_4x2_generic.vehicle.json`)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Curb mass (sum of mass elements) | 7500 | kg | WORKING_VALUE | Task brief (~7.5 t), typical for this class. There is no cited OEM document. |
| Mass breakdown (frame 900 @ z 2.10, engine+gearbox 1500 @ 3.30, cab 1300 @ 3.90, front axle+wheels 800 @ 3.70, rear axle+duals 1100 @ 0, fuel 600 @ 1.80, misc 600 @ 2.60, fifth wheel 200 @ 0.43, cooling/bumper/underrun 500 @ 4.40) | — | kg, m | WORKING_VALUE, calibrated (ADR 0201b) | Sum 7500 kg (unchanged). Positions and masses are engineering estimates; the split is **calibrated** so that the lever rule gives the S9 axle loads (R3-013/014). Changes in ADR 0201b: frame centre 1.6 → 2.10 m, length 6.0 → 5.8 m (DERIVED from art-source/truck/dims.json: frame end 0.80 m behind the rear axle, frame front ~0.15 m behind the 1.45 m front overhang → −0.80…5.00 m); rear axle + duals 1300 → 1100 kg (R3-022: 13 t drive axle 680 kg without wheels, SOURCED; + 4 wheel/tyre assemblies and air-suspension arms, WORKING); cooling + bumper + front underrun 300 → 500 kg; misc (air tanks, batteries, aftertreatment, AdBlue) z 1.5 → 2.6 m (behind the front wheels, under the cab back at 2.75 m). Before ADR 0201b the split gave 64 / 36 % (65.5 / 34.5 % without fuel). |
| Centre of mass (vehicle frame) | x 0, y 1.10, z 2.64 (no fuel: y 1.13, z 2.71) | m | DERIVED | Mass-weighted mean of the elements (`MassProperties.Compute`). Was y 1.09, z 2.37 before ADR 0201b |
| Static axle loads | with fuel: front 5350, rear 2150 (71.3 / 28.7 %); **without fuel: front 5058, rear 1842 (73.3 / 26.7 %)** | kg | DERIVED (target SOURCED) | Lever rule from the CoM and the axle positions (runner: 5350 / 2150 kg). Target S9 R3-013/014 (0 l fuel): front 5030, rear 1815–1840 kg, front share 73.2–73.5 % over the wheelbase range 3500–3800 mm (WB 3700: 5030 / 1835 = 73.3 %). Game without fuel 6900 kg vs 6845–6870 kg: front +0.6 %, rear +0.1…+1.5 %, share inside the sheet range. Before ADR 0201b: 4812 / 2688 (64 / 36 %). |
| Inertia tensor | computed | kg m² | DERIVED | Box elements plus the parallel-axis theorem. It is **not** taken from a collider. |
| Wheelbase | 3.70 | m | WORKING_VALUE | Typical 4x2 long-haul tractor; no cited OEM document |
| Front track (wheel centres) | 2.04 | m | WORKING_VALUE | |
| Rear track (dual-pair centres) | 1.82 | m | WORKING_VALUE | |
| Aero CdA (solo tractor) | 7.4 | m² | WORKING_VALUE | Cd ≈ 0.8 × A ≈ 9.3 m² (2.55 m width × ~3.65 m effective height) |
| Air density | 1.2 | kg/m³ | DERIVED | ISA sea level at ~20 °C |

## Tire 315/80 R22.5 (`tire_315_80_r22_5.tire.json`)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Nominal unloaded diameter | 1.0755 | m | DERIVED | S4: 22.5 × 25.4 + 2 × 0.80 × 315 mm |
| Geometric (loaded) radius `radius` — contact rays, suspension hardpoint, visual contact-patch plane | 0.51 | m | WORKING_VALUE | Between the static loaded radius at rated load (0.500–0.507 m: S9 R3-108…110, S7) and the unloaded radius (0.538 m S4 geometry, 0.539–0.546 m S9 diameters). Used only for geometry since ADR 0201. |
| Effective rolling radius `rollingRadius` — wheel speed ↔ road speed, tire force ↔ wheel torque (drive, brake, rolling resistance), AMT/rpm, audio shaft rpm | 0.524 | m | DERIVED (S9) | ADR 0201. Rolling circumference / 2π from three data books for 315/80 R22.5 (S9 R3-108 3294 mm → 0.5243 m; R3-109 3319 mm → 0.5282 m; R3-110 3272 mm → 0.5208 m; R3-117 range 0.521–0.528 m). 0.524 = the R3-108 card, mid-range. Before ADR 0201 one radius 0.51 m was used for both roles (−2.7 % against 0.524: speed and rpm at a given wheel speed were 2.7 % off). Loader rule: 0 = use `radius`; else must be in [radius, 1.15 radius]. |
| Width | 0.315 | m | SOURCED | S4 |
| Wheel inertia per tire (tire + rim + hub + rotor) | 20 | kg m² | WORKING_VALUE | ≈ 70 kg tire at r ≈ 0.45 m plus rim and rotor |
| Radial stiffness per tire | 1.0e6 | N/m | WORKING_VALUE | S7 dimensions imply 39 mm of deflection (546 − 507 mm). Assuming 4000 kg (LI 156) at that deflection gives a secant of 1.006e6 N/m. The load and pressure behind the static radius are UNVERIFIED. S9 R3-125 gives 0.8803e6 N/m at 850 kPa for another 315/80 R22.5 in the same load-index class (39.2 kN nominal). The JSON is 13.6% above that reference. The force–deflection curve, operating pressure and radial damping of the in-game tire are UNVERIFIED. See B-073 in [PHYSICS_VALIDATION.md](PHYSICS_VALIDATION.md#6i-b-073-trailer-tare-and-tire-stiffness). |
| Peak μ, dry asphalt, at nominal load | 0.80 | – | WORKING_VALUE | Truck tires are usually quoted at 0.7–0.9 on dry asphalt; no cited source |
| μ load sensitivity | −0.08 per unit (Fz/Fz0 − 1) | – | WORKING_VALUE | |
| Nominal load Fz0 | 30 | kN | WORKING_VALUE | About the steer-axle load per tire |
| Longitudinal slip stiffness / Fz at Fz0 | 12 | 1/– | WORKING_VALUE | |
| Cornering stiffness / Fz at Fz0 | 7 | 1/rad | WORKING_VALUE | |
| Load exponents (K ∝ Fz^p), long. / lat. | 0.85 / 0.7 | – | WORKING_VALUE | Degressive stiffness. This is the source of understeer (see PHYSICS_VALIDATION). |
| MF shape Cx, Ex / Cy, Ey | 1.65, 0 / 1.35, −0.5 | – | WORKING_VALUE | Typical Pacejka-like shapes |
| Relaxation length x / y | 0.30 / 0.50 | m | WORKING_VALUE | |
| Low-speed damping time constant | 0.030 | s | WORKING_VALUE | Chosen for stability and damping at standstill (tuned) |
| Low-speed damping fade-out speed | 3.0 | m/s | WORKING_VALUE | |
| Rolling resistance coefficient | 0.0055 | – | WORKING_VALUE | Plausible for C3 long-haul tires. The EU tyre-label class limits (Reg. (EU) 2020/740) were not verified. |
| Pneumatic trail at zero slip | 0.06 | m | WORKING_VALUE | Used for the steering-feedback estimate only |

Wet asphalt friction scale: **0.625**, so nominal peak μ = 0.5. Status: WORKING_VALUE in both `AnalyticGround` and Unity's `SurfaceTable`. See [B-079](reports/B-079-GRIP.md) for the application of these tables, surface references, and matched stop tests.

## Suspension

| Parameter | Front (parabolic leaf) | Rear (air, 4 bellows, levelled) | Unit | Status | Derivation |
|---|---|---|---|---|---|
| Wheel rate per side (at reference load) | 250 000 | 73 000 | N/m | DERIVED from WORKING | Front: k = m_corner (2π f)² gives 237 kN/m for f = 1.5 Hz at the new solo load (5350 kg); 250 kN/m keeps the **coupled solo bounce/pitch mode of the feel-tested tractor** (ADR 0134): sprung 2-DOF model 1.483 / 1.80 Hz vs 1.489 / 1.78 Hz before (front 1.54 Hz by the corner formula). Rear: the air spring rate is proportional to the bellows force; 73 kN/m at the new solo reference load (2150 kg) is the **same bellows** as 91 kN/m at 2688 kg (k/F 6.92 vs 6.90 1/m, 1.3 Hz at any load), so empty and laden rear rates are unchanged. ADR 0201b; before 213 000 / 91 000. |
| Reference load (static position at mid travel) | solo static | solo static | – | DERIVED | Front steel spring: a heavier load sags (40 t: +1.85 t front axle = +3.6 cm at 250 kN/m, still clear of the bump stop). |
| Air spring rate scaling | – | k × (bellows force / reference load) | – | WORKING_VALUE | Air spring stiffness ∝ bellows pressure, so the natural frequency stays ~1.3 Hz at any load |
| Height levelling: time constant / deadband | – | 8 s / 8 mm | – | WORKING_VALUE | One levelling valve per axle (symmetric, does not fight roll). The bellows force is also the EBS load signal. |
| Cubic progression | 2.0e6 | 1.5e6 | N/m³ | WORKING_VALUE | |
| Travel (bump to droop) | 0.18 | 0.20 | m | WORKING_VALUE | Trailer axles also 0.20 m. That is more than the 150 mm that S8 quotes for a *high-travel* trailer air suspension, so the droop is not too short (kerb-strike analysis in PHYSICS_VALIDATION §3a). |
| Bump-stop clearance / quadratic rate | 0.025 / 4e7 | 0.015 / 4e7 | m, N/m² | WORKING_VALUE | Rear: 25 → 15 mm (ADR 0201b) = +10 mm free jounce before the bump stop (85 mm from the static ride height). With the drive axle 20 % lighter (solo) the 14 cm kerb strike drove the rear bump stop hard enough to throw the rear axle (single-wheel unload 0.19 s > 0.15 s, Fz peak/static 4.18); with 15 mm: 0.11 s, 3.66 (before ADR 0201b: 0.12 s, 3.94). No travel data in the open sheets (S9 R3-157 UNVERIFIED) |
| Bump-stop unloading hysteresis (`bumpStopHysteresis`) | 4 | 4 | s/m | WORKING_VALUE | ADR 0228: while the stop extends its force is rate·b²·(1 + h·ḃ) ≥ 0 (Hunt–Crossley form, J. Appl. Mech. 42(2), 1975); compression stays elastic (kerb Fz peaks unchanged). Trailer axles also 4. 0.5 m drop, 40 t: 68 % → 39 % of the drop energy in the first rebound, no second take-off. No measured stop hysteresis |
| Damper bump / rebound | 10 000 / 20 000 | 5000 / 10000 | N s/m | DERIVED from WORKING | Front: ζ ≈ 0.3 of sqrt(k m) at the new solo load (×1.11, ADR 0201b; was 9000 / 18000). Rear unchanged (damper hardware sized for the laden axle; solo ζ rises 0.35 → 0.43); rebound is twice bump |
| Damper knee / high-speed slope factor | 0.3 / 0.4 | 0.3 / 0.4 | m/s, – | WORKING_VALUE | |
| Anti-roll stiffness (axle) | 222 000 | 240 000 | N m/rad | WORKING_VALUE | ADR 0201b: scaled with the solo static axle load (front ×1.11, rear ×0.80) so that each axle keeps its roll stiffness per unit load (axle roll frequency); was 200 000 / 300 000 |

### Cab suspension (`cab`, camera only)

3-DOF cab (heave, pitch, roll) on mounts at (0, 1.15, 3.925) m (pitch/roll pivot = cab body bottom plane = dims.json cab_mount_height_m / cab_mount_z_m, ADR 0014; was 1.5 m; no effect on the validated cab metrics because the core only uses the point for sampling the chassis motion), excited by the chassis specific force at the mount point and by the chassis angular acceleration. Pitch 1.5 Hz, roll 1.6 Hz, heave 1.8 Hz, ζ 0.5 (ADR 0134, was 0.35: per-shift cab nod overshoot; WORKING_VALUE), gain h/r_g² 0.55 rad/s² per m/s². Soft progressive stops from 80 % of ±4° / ±4° / ±50 mm (no hard clamp). Status: WORKING_VALUE. Measured: about 3° cab pitch in an ABS stop (3.1–3.4° after ADR 0134), 43–46 mm heave over a 7 cm speed bump at 15 km/h. ADR 0201b: cab parameters **unchanged** (the per-shift eye nod returned below 4° after the AMT shift-schedule fix: empty combination 3.64°, was 3.79° before ADR 0201b and 4.37–4.52° with the new axle loads and the old AMT logic).

## Engine (`diesel_r6_13l_368kw.engine.json`)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Configuration | 13 l inline-6 diesel | – | WORKING_VALUE | Class per docs/04 §2.6 and the task brief (S1 class: 12.8 dm³ R6) |
| Peak torque plateau | 2500 Nm @ 980–1270 rpm | N m | SOURCED (class reference) | S1 (opened) |
| Rated power | 368 kW @ 1530–1800 rpm | kW | SOURCED (class reference) | S1 |
| Torque at 1530 / 1800 rpm | 2297 / 1952 | N m | DERIVED | T = P / ω from 368 kW |
| Max engine speed | 2100 | rpm | SOURCED (class reference) | S1 |
| Torque at 500 / 600 / 800 / 950 / 1400 / 1900 / 2100 rpm | 900 / 1200 / 1900 / 2450 / 2420 / 1800 / 1500 | N m | WORKING_VALUE | Shape interpolation; the governor fades torque between 1900 and 2100 rpm |
| Motoring drag 0 / 600 / 1000 / 1500 / 2000 / 2400 rpm | 60 / 90 / 130 / 190 / 260 / 320 | N m | WORKING_VALUE | |
| Rotating inertia | 3.5 | kg m² | WORKING_VALUE | |
| Idle / stall | 600 / 350 | rpm | WORKING_VALUE | |
| Turbo lag (NA fraction / boost τ) | 0.45 / 0.35 s | – | WORKING_VALUE | |
| Economy band (for gearing check) | 950–1400 (optimum 1100–1300) | rpm | SOURCED (class reference) | S1 |
| Engine brake (VEB+ class) total retarding torque at 2300 rpm | 1557 | N m | DERIVED from SOURCED | S1: 375 kW at 2300 rpm → 375 000 / 240.9 rad/s. Test `EnduranceBrakes_MatchClassReference` checks 375 kW. |
| Engine brake torque at 800 / 1000 / 1200 / 1500 / 1800 / 2100 / 2400 rpm | 300 / 650 / 900 / 1150 / 1350 / 1500 / 1557 | N m | WORKING_VALUE | Shape only; total including motoring drag. The EPG-only figure (S1: 200 kW at 2300 rpm) is not modelled separately. |
| Engine brake actuation τ | 0.25 | s | WORKING_VALUE | |
| Overrun limit while engine braking | 2400 | rpm | WORKING_VALUE | The AMT up-shifts at 2250 rpm in engine-brake mode |

## Gearbox and driveline (`amt12_od_class.gearbox.json`; id was `amt12_od_traxon_class` until ADR 0201)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Forward ratios 1–12 | 12.92, 9.98, 7.69, 5.94, 4.57, 3.53, 2.83, 2.19, 1.68, 1.30, 1.00, 0.77 | – | SOURCED | S2 (opened): TraXon standard ratio set |
| Reverse ratio | 12.03 | – | SOURCED | S2 (R1; R2–R4 9.29 / 2.64 / 2.04 not used) |
| Gearbox efficiency | 0.97 | – | WORKING_VALUE | |
| Final drive ratio | 3.40 | – | DERIVED | Chosen so that 12th gear runs inside the S1 optimum band 1100–1300 rpm. With the rolling radius 0.524 m (ADR 0201): 23.6 m/s / 0.524 m × 0.77 × 3.40 = 118.0 rad/s = **1126 rpm at 85 km/h**, 1193 rpm at 90 km/h (S9 R3-107: 1127 rpm). Before ADR 0201 (r 0.51 m): 1158 / 1225 rpm. Still inside the band; ratio unchanged. |
| Final drive efficiency | 0.97 | – | WORKING_VALUE | |
| Clutch capacity | 4000 | N m | WORKING_VALUE | About 1.6 × peak engine torque |
| Clutch thermal: heat capacity / cooling τ / warning | 25 000 J/K / 300 s / 250 °C | – | WORKING_VALUE | Energy from slip power; measured 37 °C peak for a 40 t start on 6 % |
| Shift phases (torque fade-out / neutral / sync / clutch close / torque fade-in) | 0.20 / 0.15 / 0.20 (+ ≤ 0.30 until synchronised) / 0.15 / 0.35 | s | WORKING_VALUE | ADR 0134 (was 0.12 / 0.15 / 0.20 / 0.15 with the torque tied to the clutch, ~0.6 s). Fade-out and fade-in are smoothstep curves (no jerk step); full drive torque is back ~0.9 s after the shift starts, the clutch-open gap is unchanged |
| Up-shift synchronisation | engine brake (VEB+) applied while the clutch is open and the engine is > 20 rpm above the new gear's speed; clutch closes within 40 rpm (or after 0.30 s extra); engine brake released before the clutch closes | – | WORKING_VALUE | ADR 0134. Engine drag alone (~190 N m, 3.5 kg m²) slows the engine only ~520 rpm/s, so the clutch used to close 200–300 rpm above synchronous speed and dump the engine inertia into the driveline as a jolt. Using the engine/exhaust brake to speed up up-shift synchronisation is described for production AMTs (UNVERIFIED, no manufacturer document opened) |
| Light-load skip shift | two-gear up-shift at > 50 % pedal when the engine lands ≥ max(950 rpm, lugging guard = down-shift line − 150) and the truck still accelerates ≥ 1.5 m/s² × pedal in the target gear | rpm, m/s² | WORKING_VALUE | ADR 0134. 950 rpm: S1 fact-sheet curve still gives 2450 of 2500 N m (plateau from 980 rpm). Skip-shifting when lightly loaded is a documented behaviour of production truck AMTs (Volvo I-Shift press test drive, truckinginfo.com, "Test drive: Volvo's I-Shift, a smooth operator"; class reference, not this gearbox). Empty combination on flat at full pedal: 4-6-8-9 instead of 4-5-6-7-8-9 |
| Up-shift rpm (light → full throttle) | 1250 → 1750 | rpm | WORKING_VALUE | Triggered on the rpm predicted at the end of the torque ramp (rpm rate × 0.27 s) |
| Down-shift rpm (light → full) | 850 → 1100 (+200 on climbs > 2.5 % at > 50 % pedal) | rpm | WORKING_VALUE | Grade bonus keeps the engine in the torque plateau |
| Min rpm after up-shift (light → full) | max(950 → 1250, down-shift line + 100) | rpm | WORKING_VALUE | Includes the speed lost during the interruption ((resistance / mass) × 0.545 s); prevents hunting |
| Up-shift acceptance (≥ 30 % pedal) | acceleration in the new gear ≥ 0.10 × pedal | m/s² | WORKING_VALUE | Mass/grade/aero-aware (tractive force vs resistance). At the governor (over-rev guard) the next gear needs ≥ 0, otherwise the engine stays on the governor (ADR 0024) |
| Down-shift hold (≥ 30 % pedal, not engine-brake mode) | acceleration in the current gear ≥ 0.10 × pedal (same force balance as the up-shift acceptance) | m/s² | WORKING_VALUE | Mirror of the up-shift acceptance, no new parameter; lugging guard (line − 150 rpm) judged on rpm + max(0, rpm rate) × 0.545 s still forces the down-shift (ADR 0024) |
| Max skip / up→down hold-off / same-direction hold-off | 2 gears / 1.0 s / 0.3 s | – | WORKING_VALUE | Over-rev guard (> governor − 50 rpm) bypasses both |
| Launch rpm (light → full) + load bonus / max launch gear | 800 → 1100 + 250 × required-force fraction / 4 | rpm, – | WORKING_VALUE | The launch gear is chosen from mass and grade with a 2.5× force margin |
| Creep (pedal < 0.15) | 500 | N m | WORKING_VALUE | Clutch torque at idle for manoeuvring / coupling |
| Shift-schedule pedal | driver accelerator (after the speed limiter, **before** the ASR torque cut) | – | WORKING_VALUE (logic) | ADR 0201b. The ASR factor scales the engine torque request; before, the AMT read that request as the pedal, so an ASR-limited launch moved the up-shift line to the light-throttle schedule (1600 instead of 1750 rpm) and suppressed the light-load skip shift (empty combination 4-5-7 instead of 4-6-8; eye nod 4.5° > 4°). Production AMTs schedule on the accelerator position (class behaviour, UNVERIFIED). |
| Anti-stall clutch opening in Launch (engine < 0.95 × idle) | 8 | 1/s | WORKING_VALUE | ADR 0201b; was 2/s (target) with a 4/s slew. Full stroke ≈ 0.125 s, the order of the 0.15 s clutch phases of a shift. At 2/s an ASR torque cut at crawl speed (laden reversing at the articulation stop) let the engine fall ~1500 rpm/s while the clutch was still at 0.7–0.9 and stalled it. |
| Engine-brake mode down / up-shift | 1500 / 2250 | rpm | WORKING_VALUE | Keeps VEB+ in its effective band |
| Manual mode: min rpm after a requested shift / protection down-shift | 750 / 650 | rpm | WORKING_VALUE | Over-revving down-shifts are refused |
| Speed limiter | 90 | km/h | SOURCED | S3 |
| Limiter band (fuelling fade) | 2 | km/h | WORKING_VALUE | |
| Overrun protection offset above the limiter (engine brake + retarder, PI as the brake cruise; 0 = off) | 4 | km/h | WORKING_VALUE | ADR 0082; that series trucks do this on their own is UNVERIFIED. Settles at 94 km/h on a 2–5 % descent at 40 t |
| Differential | open | – | WORKING_VALUE | No diff lock yet |

## Air brake system (tractor `air`, `brakes`, per-axle fields)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Compressor delivery | 450 NL/min at 2000 rpm, ∝ engine speed, −3 % per bar back-pressure | – | WORKING_VALUE | Charging from empty at 1200 rpm: spring brakes released after 163 s, cut-out after 378 s (test) |
| Governor cut-out / cut-in | 12.5 / 11.0 | bar | WORKING_VALUE | APU-class |
| Reservoirs supply / circuit 1 front / circuit 2 rear / circuit 3 spring brakes + trailer | 30 / 20 / 30 / 20 | L | WORKING_VALUE | |
| Protection valve opening | 7.0 | bar | WORKING_VALUE | A burst circuit drains the supply only down to this |
| Trailer supply (red) limit / control (yellow) max | 8.5 / 7.5 | bar | WORKING_VALUE | |
| Low-pressure warning | 5.5 | bar | WORKING_VALUE | R13 warning threshold not verified |
| Spring brake: release starts / complete | 3.0 / 5.5 | bar | WORKING_VALUE | Air loss in circuit 3 applies the spring brakes progressively |
| Max chamber pressure / pad threshold | 8.5 / 0.4 | bar | WORKING_VALUE | |
| Chamber volume front / rear / trailer | 0.8 / 1.0 / 1.0 | L | WORKING_VALUE | Air consumption per application |
| Build-up τ front / rear | 0.18 / 0.22 | s | WORKING_VALUE | Measured 75 % times 0.25 / 0.31 s (vehicle at rest) ≤ 0.6 s (S5 4.1.1) |
| Build-up trailer (two cascaded lags) | 0.15 + 0.20 | s | WORKING_VALUE | Measured 0.53–0.54 s ≤ 0.6 s (S5 4.1.1) |
| Release τ front / rear / trailer | 0.25 / 0.28 / 0.30 | s | WORKING_VALUE | |
| Service brake torque per wheel end front / rear / trailer | 20 000 / 24 000 / 18 000 | N m | WORKING_VALUE | Laden rear needs ≥ 23.1 kN m to reach μ = 0.8 (DERIVED: 55 kN × 0.8 × 0.524 m rolling radius, ADR 0201; was 22.4 kN m with 0.51 m) |
| Spring brake torque per wheel end, tractor rear | 16 000 | N m | DERIVED + WORKING margin | S5 2.3.2: the tractor alone must hold 40 t on 12 %: 40 t × 9.81 × 0.119 × 0.524 m / 2 = 12.2 kN m (rolling radius, ADR 0201; was 11.9 kN m with 0.51 m) → margin ×1.31 (was ×1.35); runner `park_12pct*` scenarios still hold |
| Spring brake torque per wheel end, trailer axles 1–2 | 12 000 | N m | WORKING_VALUE | |
| Trailer control (yellow) line with the parking lever in park | 7.5 | bar | WORKING_VALUE | European hand control valve with trailer control brakes the trailer in park (UNVERIFIED, data sheet not opened); ADR 0004 addendum 2026-11-10 |
| AMT drive-away interlock: parking brake counts as applied above / launch allowed below | spring state 0.05 / 1.0 m/s | – | WORKING_VALUE | Design rule, production behaviour UNVERIFIED; ADR 0004 addendum 2026-11-10 |
| EBS load sensing (laden axle load / minimum factor) | rear 112.8 kN / 0.25; trailer axles 78.5 kN / 0.2; front none | – | WORKING_VALUE | Signal = levelled bellows force |
| ABS: release slip / re-apply slip | 0.16 / 0.06 (+0.6 m/s slip-speed floor) | – | WORKING_VALUE | |
| ABS: wheel decel (hold) / re-accel (end dump) | 12 / 4 | m/s² | WORKING_VALUE | |
| ABS: dump τ / slow re-apply factor / cut-out speed | 0.045 s / ×3 / 1.5 m/s | – | WORKING_VALUE | Loop runs every wheel substep (2.5 ms) |
| ABS layout | tractor 4S/4M; trailer 2 modulators (per side), all wheels sensed, select-low | – | WORKING_VALUE | |
| Trailer reservoir / emergency apply / release | 80 L / 3.5 / 4.5 bar | – | WORKING_VALUE | Red-line loss → trailer service brakes from the reservoir |
| Trailer relay gain | 1.13 | – | WORKING_VALUE | 7.5 bar control → 8.5 bar chamber |
| Background consumption | 8 | NL/min | WORKING_VALUE | Air suspension, actuators |
| Brake blending | first 15 % of pedal travel = endurance brakes only | – | WORKING_VALUE | |
| Hill start aid max hold / ASR slip threshold | 2.0 s / 0.15 | – | WORKING_VALUE | |

## Retarder (`retarder`, Intarder class)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Maximum braking torque / power at the gearbox output | 4000 / 600 | N m / kW | SOURCED (class reference) | S2 (opened): "up to 4,000 Nm/600 kW" |
| Full torque above propshaft speed | 900 rpm (≈ 50 km/h); ∝ n² below | rpm | WORKING_VALUE | Hydrodynamic characteristic |
| Lever | 0 off, 1 engine brake, 2–5 engine brake + retarder 25/50/75/100 % | – | WORKING_VALUE | |
| Fill / drain τ | 0.4 / 0.3 | s | WORKING_VALUE | |
| Brake cruise (downhill speed control) | PI on speed error, 0.35 + 0.08 /s per km/h | – | WORKING_VALUE | Holds 60.0 km/h on 7 % with 40 t (test) |
| Cut-off | throttle, ABS on the drive axle, < 1 m/s, reverse (retarder) | – | WORKING_VALUE | Without ABS the retarder can lock the drive axle on wet (jackknife scenario) |

## Steering

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Max road-wheel angle (virtual centre) | 40 | deg | WORKING_VALUE | |
| Max steer rate (road wheel) | 30 | deg/s | WORKING_VALUE | |
| Ackermann factor | 1.0 | – | WORKING_VALUE | Full Ackermann, with the rear axle as the reference line |
| Steering ratio (handwheel / road wheel) | 20 | – | WORKING_VALUE | |

## Fifth wheel and coupling (`fifthWheel`)

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Jaw position (tractor frame) | (0, 1.15, 0.68) | m | WORKING_VALUE | 0.68 m ahead of the drive axle (was 0.55 until ADR 0019: 1.45 + 3.70 − 0.55 + 12.00 = 16.60 m exceeded the 16.50 m limit of 96/53/EC Annex I 1.1; now 16.47 m); 1.15 m height = dims.json fifth_wheel_height_m (brief class range 1.10-1.15 m; ISO 1726 not opened, UNVERIFIED). Was 1.20 until ADR 0014 |
| Pitch (fore/aft plate) limit | ±12 | deg | WORKING_VALUE | Soft stop, 10 Hz, damping ratio `stopDampingRatio` 0.7 (also the roll stop) |
| Stop recovery rate (`stopRecoveryRateDegS`) | 0.5 | deg/s | WORKING_VALUE | ADR 0201b F2: pitch / roll / articulation stops do not rebound: soft spring-damper on approach, the push-out rate is capped. Derivation: the row inertia is ≤ the tractor's largest principal inertia 22 719 kg m², so the KE a stop can give is ≤ ½·22 719·(0.5°/s)² = 0.87 J (≤ 1 J free-flight criterion). The old elastic stop returned up to 4.5 kJ of a 58 kJ plate-pitch impact. A 1° stop crush recovers in ≥ 2 s while unloaded (rubber/steel stop hysteresis, not measured) |
| Roll coupling stiffness / damping / hard limit | 1.0e7 N m/rad / 2.0e5 N m s/rad / ±4° | – | WORKING_VALUE | Implicit soft constraint (unconditionally stable) |
| Articulation limit | first body contact at **117.12°** (level combination) | deg | DERIVED (ADR 0228) | Physical contact of the trailer body with the cab / mudguards / frame from the `bodyBoxes` (see below): trailer side wall on the cab rear corner (x 1.245 m, 2.07 m ahead of the kingpin). The angular stop `yawLimitDeg` ±90° (3 Hz, ζ 1) is only the fallback for definitions without body boxes |
| Tractor-trailer contact (`contactFrequencyHz` / `contactDampingRatio`) | 5 Hz / 0.3 | – | WORKING_VALUE | ADR 0228: implicit spring-damper per contact point on max(two-body point mass, articulation inertia / arm²). No measured crush stiffness; bounded by penetration ≤ 7 cm while the drive axle pushes and jerk ≤ 0.35 m/s per step at a 35 km/h jackknife (sweep in the ADR) |
| Contact recovery speed / friction / margin | 0.05 m/s / 0.3 / 0.05 m | – | WORKING_VALUE | No rebound (restitution ~0, crushing panels); μ painted steel / GRP on aluminium UNVERIFIED; speculative margin covers 55°/s at 2.4 m radius |
| Steering feedback during body contact (`steering.contactFeedbackLagS` / `contactFeedbackHoldS`) | 0.5 / 0.5 | s | WORKING_VALUE (feel decision) | ADR 0228 × ADR 0263 (H11): while the tractor and trailer bodies touch and 0.5 s after, `VehicleModel.AligningTorqueTotal` (input of the wheel force feedback and the touch-wheel return) is a first-order lag of the raw tyre value (`AligningTorqueRaw`); then it converges back and hands over (< 1 N m). The tyre forces on the vehicle are not filtered. Without it the cab contact reversed the FFB output −0.75 → +1.0 in ~0.1 s (aligning torque −0.9 → +2.3 kN m in 80 ms, 40 t); with it ≤ 0.49 N m per 10 ms at the rim (xUnit `JackknifeForceFeedbackTests`). No source for a steering-system response to a cab impact |
| Plate friction | μ 0.08 × kingpin load × 0.35 m | – | WORKING_VALUE | Greased plate. Order of magnitude: patent US 6045148 (semi-trailer coupling) specifies friction-lining segments with μ 0.1–0.2 for "comfortable sliding" (design target for a non-greased lining, not a measurement of a greased plate); patent US 5746438 calls grease the usual way to cut plate friction and links high break-away friction to trailer swing. No measured greased-plate μ found (UNVERIFIED) |
| Plate creep rate (`plateFrictionCreepRateDegS`) | 1.0 | deg/s | WORKING_VALUE | ADR 0151: below the break-away torque the plate friction is viscous (torque ∝ relative yaw rate, full at 1 deg/s) instead of an ideal stick. The ideal stick held a released 40 t combination at −0.41° articulation turning 0.43 deg/s with straight wheels for 20 s; a real plate under road vibration and kingpin play creeps. 1 deg/s: residual < 0.01° within ~8 s (`straight_after_steer_pulse`); 0.25–4 deg/s all return (sweep in ADR 0151) |
| Capture window | 0.05 m horizontal, 0.12 m vertical, < 1.5 m/s | – | WORKING_VALUE | |
| Jaw engagement | 0.4 s compliant phase, 4 Hz critically damped | – | WORKING_VALUE | Spreads the coupling bump (measured ≤ 62 kN, dv ≤ 0.14 m/s per step) |
| Baumgarte factor / speed cap / iterations | 0.2 / 0.5 m/s / 8 | – | Solver setting | Max kingpin separation in all scenarios 0.16 mm |
| Tyre contact tilt limit (`SolverSettings.maxContactTiltDeg`) | 72.5 | deg | WORKING_VALUE (solver setting) | ADR 0201b F2: no tyre contact when the ground-surface normal is more than 72.5° (acos 0.3, the existing F/cos clamp in `WheelGroup`) from the suspension axis. The raycast travel S = d/cos(tilt) − r is hypersensitive near 90°: a lying combination got 1.6 MN per wheel and +52 kJ of work in one 10 ms step. Beyond the limit the chassis colliders carry the body |

### Body boxes (`bodyBoxes`, ADR 0228)

One geometry source for the chassis-ground contact of the .NET runner (`ground`: mirror of the graybox PhysX BoxColliders) and
the tractor-trailer contact of the coupling solver (`coupling`). DERIVED from art-source/truck/dims.json and the graybox builder
constants; `tests/physics/test_dims_sync.py` recomputes every box, EditMode `BodyBoxGeometryTests` compares them with the built
colliders. Vehicle frame (tractor: origin under the rear axle; trailer: origin under the kingpin), centre / size in m.

| Box | Centre (x, y, z) | Size (x, y, z) | ground | coupling |
|---|---|---|---|---|
| Tractor Frame | 0, 0.86, 2.175 | 0.85, 0.22, 5.95 | yes | yes |
| Tractor Cab | 0, 2.45, 3.925 | 2.49, 2.60, 2.35 | yes | yes |
| Tractor Bumper | 0, 0.60, 5.05 | 2.45, 0.50, 0.20 | yes | no |
| Tractor Mudguard_L / _R | ∓0.91, 1.12, 0 | 0.70, 0.03, 1.20 | no | yes |
| Trailer Body | 0, 2.61, −5.178 | 2.55, 2.78, 13.6 | yes | no (since H11) |
| Trailer BodyCoupling | 0, 2.61, −5.2 | 2.55, 2.78, 13.556 | no | yes |
| Trailer Nose | 0, 2.61, 1.6 | 2.438, 2.78, 0.044 | no | yes |
| Trailer Beams | 0, 1.06, −7.239 | 1.2, 0.28, 9.278 | yes | yes |
| Trailer RearUnderrun | 0, 0.475, −11.728 | 2.35, 0.15, 0.12 | yes | yes |

Swing clearance: the flat graybox trailer front corner is 2.063 m from the kingpin (front wall 1.622 m = cargo front + 0.05 m) vs
cab back 2.07 m → 7 mm; it touched the cab in tight turns with plate pitch / roll (review P1, s22 #113). Since H11 the
**coupling outline follows the art model's rounded front**: front swing radius **2.0294 m** (DERIVED: measured in the Blender
export, `art-source/truck/trailer/export/trailer_manifest.json` `measured.front_swing`; legal limit 2.04 m, Directive 96/53/EC
Annex I 1.6). BodyCoupling = full width up to z₁ = √(R² − 1.275²) = 1.578 m, Nose = z₁ … 1.622 m at half width √(R² − 1.622²)
= 1.219 m (both rounded down to the mm, corners at 2.0287 / 2.0290 m). Clearance to the cab back **4.1 cm**: no contact up to
110° articulation for |relative plate pitch| ≤ 1.13° or |relative roll| ≤ 1.44° (xUnit `FrontClearance_ToleratesPlatePitchAndRoll`).
The `Body` box stays the ground collider (PhysX mirror of the graybox). Capacity: `CouplingContact.MaxPoints` 64 = 4 tractor ×
4 trailer coupling boxes × 4; more boxes fail at setup (FormatException).

## Semi-trailer (`curtainsider_tridem_13_6.trailer.json`)

Frame: origin on the ground below the kingpin, axles at negative z.

| Parameter | Value | Unit | Status | Source / derivation |
|---|---|---|---|---|
| Body length / width | 13.6 / 2.55 | m | SOURCED via docs/04 §5 | EU legal maximum (Directive 96/53/EC, UNVERIFIED) |
| Kingpin height | 1.15 | m | WORKING_VALUE | Matches the fifth wheel; one source art-source/truck/dims.json (ADR 0014) |
| Kingpin to front wall | 1.6 | m | DERIVED | Front swing radius √(1.6² + 1.275²) = 2.04 m (96/53/EC limit, UNVERIFIED; box bound, the model's rounded corner measures 2.029 m) |
| Cargo bay (front wall inner face z / length / width / height) | 1.572 / 13.512 / 2.50 / 2.58 | m | WORKING_VALUE | Synced to the model (dims.json trailer_cargo_*, ADR 0019): clear height under the top rail 2.58 m (≈ 2.66 m under the roof bows); floor 1.30 + 2.58 = 3.88 m leaves 12 cm below the 4.00 m roof top. Was 1.55 / 13.5 / 2.48 / 2.70 (floor + height = 4.00 m, no roof) |
| Body mass element | centre y 2.65, size y 2.70 | m | WORKING_VALUE | Spans floor top 1.30 → roof top 4.00 (was centre 2.60) |
| Empty mass (sum of elements) | 7000 | kg | WORKING_VALUE | Frame 2200 + floor 1100 + body/curtains/roof/walls/doors 1300 + tridem/wheels/brakes 2250 + landing gear/miscellaneous 150. Individual component weights and the equipment accounting are UNVERIFIED. |
| Empty CoG / static kingpin load | z −5.917 m / 1572 kg | – | DERIVED | Lever rule over the tridem centre (7.63 m, ADR 0280 §10; was −5.89 m / 1645 kg at 7.70 m) |
| Tridem axle positions | −6.32 / −7.63 / −8.94 (1.31 m spacing) | m | SOURCED | Kingpin → centre axle 7 630 mm and spread 1 310 / 1 310 mm: seven public manufacturer datasheets of 3-axle 13.6 m road semi-trailers (ADR 0280 §7; makers named only there). Owner decision D79 with correction: 7.70 m (missed the 96/53/EC Annex I 1.5 ring by ~5 cm, tridem scrub) → 7.60 m (WORKING) → 7.63 m. Ring at 7.63 m: outer 12.486, inner 5.309 / 5.312, width 7.177 / 7.170 m (ADR 0280 §10.2). The spread must stay > 1.3 m (tridem limit 24 t only for 1.3 < d ≤ 1.4 m, Annex I 3.3.2). |
| Track (wide-base single wheel centres) | 2.04 | m | WORKING_VALUE | |
| Air suspension rate per side / reference | 79 000 N/m at empty static load (1.5 Hz) | – | DERIVED from WORKING | Interconnected bellows (one levelling group: equal axle loads) |
| Dampers bump / rebound, anti-roll per axle | 9000 / 18000 N s/m, 400 000 N m/rad | – | WORKING_VALUE | |
| Landing gear legs | z −2.2 m, ±0.95 m, 4e6 N/m, 6e4 N s/m, μ 0.6; lowered foot −0.07 m (lifts the nose off the plate), raised +0.45 m, crank 0.05 m/s | – | WORKING_VALUE | |
| Trailer drag area share | 1.5 | m² | WORKING_VALUE | Combination CdA 4.3 + 1.5 = 5.8 m² (Cd ≈ 0.58 × A ≈ 10 m²) |

The [ADR 0280 §7 reference sheet](https://www.krone-trailer.com/fileadmin/media/downloads/EN/Pritschensattelauflieger/Datenblaetter/Profi_Liner/Profi_Liner_4-CS_GB.pdf) gives approx. 6160 kg for a standard curtainsider with the same 7630 mm kingpin-to-centre distance, 1310/1310 mm axle spread and six 385/65 R22.5 tires. It lists a sliding roof, plywood floor, disc brakes and landing legs. The generic JSON is 840 kg heavier. S9 R3-028 gives 6240 kg for STANDARD (difference 760 kg) and 6560 kg for MAXIMA (difference 440 kg). R3-029 spans 5630–7810 kg across the family. The 7000 kg model is within that family span. The allocation of the 840 kg difference to equipment remains UNVERIFIED. ADR 0280 §10 supplies the current geometry and model loads.

### Tire 385/65 R22.5 (`tire_385_65_r22_5.tire.json`)

Same model and shape factors as 315/80 R22.5 (all WORKING_VALUE) except: geometric (loaded) radius 0.515 m (unloaded 0.536 m by S4 geometry; static loaded 0.498–0.502 m S9 R3-114…116), effective rolling radius **0.524 m** (DERIVED S9, ADR 0201: rolling circumference 3293 / 3302 / 3277 mm → 0.5241 / 0.5255 / 0.5216 m, R3-114…116, R3-118 range 0.522–0.526 m), width 0.385 m (S4), wheel inertia 22 kg m², radial stiffness 1.1e6 N/m (DERIVED, S7: 543 − 502 = 41 mm at 4500 kg (LI 160, S6) → 1.08e6 N/m secant), nominal load 35 kN (S6 bound 44 kN per tire), rolling resistance 0.0050.

### Load cases (runner presets; cargo is not part of the trailer data)

| Preset | Cargo | GCW | Axle loads front / drive / tridem | Kingpin |
|---|---|---|---|---|
| solo | – | 7.5 t | 5.35 / 2.15 / – t (ADR 0201b; was 4.81 / 2.69) | – |
| empty | 0 | 14.5 t | 5.64 / 3.43 / 5.43 t (runner, tridem 7.63 m, ADR 0280 §10; 7.70 m: 5.65 / 3.45 / 5.40, ADR 0201b) | 1.57 t |
| laden40 | 25.5 t, uniform over the bay, CoG 2.3 m (floor 1.30 + 1.0) | **40.0 t** | 7.18 / 10.07 / 22.75 t (runner, tridem 7.63 m, ADR 0280 §10; 7.70 m: 7.20 / 10.26 / 22.55, ADR 0201b) | 9.75 t |
| cargo24 | 24 t | 38.5 t | – | – |

The 40 t validation set uses GCW = 40.0 t exactly (the legal maximum, worst case). Limits (Directive 96/53/EC Annex I, consolidated text CELEX 01996L0053-20190814, read 2026-11-16 for ADR 0280): drive axle 11.5 t (3.4.1), non-driving single axle 10 t (3.1), tri-axle of a semi-trailer 24 t for an axle distance 1.3 < d ≤ 1.4 m (3.3.2; 21 t for d ≤ 1.3 m, 3.3.1). The laden40 loads 7.18 / 10.07 / 22.75 t (tridem 7.63 m, ADR 0280 §10) are all within them, and the front axle is inside the 7.5 t plated limit (S9 R3-016; margin 0.32 t). Cargo CoG height and position are scenario parameters (rollover scenarios use 1.9 m and 2.6 m).

**Axle-load check against a manufacturer sheet (ADR 0201 → 0201b, S9).** One 4x2 tractor model-range sheet (S9 R3-012…016, wheelbase 3500–3800 mm): kerb 6845–6870 kg (oil, water, AdBlue, **0 l fuel**, no driver), front axle 5030 kg, rear 1815–1840 kg (**73 / 27 %**; front share 73.2–73.5 % across the range); plated 7.5 / 11.5 t, GCW 40 t. ADR 0201 found the game at 4.52 / 2.38 t without fuel (65.5 / 34.5 %) and an uncalibrated shift experiment broke 4/135 scenarios. **ADR 0201b** recalibrated the mass split (table above): without fuel **5.06 / 1.84 t = 73.3 / 26.7 %** (inside the sheet range), with the 600 kg fuel element 5.35 / 2.15 t, laden40 7.20 / 10.26 / 22.55 t inside every SOURCED limit. Front leaf rate, anti-roll bars and front dampers were rescaled with the new axle loads (frequency criterion), the rear air spring is unchanged hardware, the rear free jounce +10 mm, and two AMT logic gaps exposed by the lighter drive axle were fixed (shift schedule from the driver pedal, not the ASR-cut torque request; faster anti-stall clutch opening). 135/135 runner scenarios pass with unchanged tolerances (ADR 0201b).

## Solver settings (not vehicle data)

| Parameter | Value | Status |
|---|---|---|
| Fixed step | 0.01 s (100 Hz) | ADR 0004 |
| Wheel/driveline substeps | 4 (2.5 ms); ABS and chamber pressures also run per substep | WORKING_VALUE. Benchmark on the Samsung A is still pending (ADR 0004). |
| Contact rays per wheel / arc | 15 rays over ±63° | WORKING_VALUE |
| Constraint iterations (clutch + brakes) | 4 | WORKING_VALUE |
| Fifth-wheel iterations | 8 | WORKING_VALUE |
| Low-speed tire deflection cap | 1.2 × deflection at peak force below 3 m/s | WORKING_VALUE (removes the stored-slide rebound after a locked stop) |
