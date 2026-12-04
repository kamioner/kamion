# ADR 0004 — Vehicle physics architecture
Status: Accepted, 2026-11-09
Decision: Pure C# solver (`Game.Vehicle.Physics`, no UnityEngine dependency) computes tire, drivetrain, brake and aero forces; PhysX handles rigid bodies and world collisions; a Unity adapter applies forces at contact points. Fixed step 100 Hz with internal substeps for wheels/drivetrain (count decided by benchmark on Samsung A). The same sources compile in a plain .NET test project (`tools/physics-runner`) so physics can be iterated and tested without the Unity editor.
Consequences: No `transform.position +=` for vehicles; no physics in Update(); zero GC allocations per step.

## Addendum 2026-11-10: parking brake drive-away interlock, trailer braked in park, shift-gap check

Context. Owner feel test (S24+, APK f6abb8b, route G3-A, 40 t, touch pedals): "when accelerating and during gear
changes the truck is braked, I cannot go fast". It was the parking brake. `DrivingLabBootstrap` and `VehicleBody`
spawn the truck parked, and the owner drove off without releasing P. The phone log (`artifacts/owner/feel-test/20261110-s24/logcat-unity.txt`)
shows `parking=toggle` only at t = 89.7 s. Before that, at full throttle, the truck reached 15.9 km/h. After the release it
reached 90 km/h. The runner reproduces it (`owner_repro_p_on_comb@laden40`, HEAD 111f437): 16.9 km/h plateau. The 4-5 up-shift
at 16.6 km/h decelerates the combination by -1.55 m/s² in the clutch-open gap (normally -0.12) with 32 kN m of
spring-brake torque on the wheels. That is the "braked during the shift" feel. Physics cause: launch gear 4 at full load
gives 2360 N m x 5.94 x 3.4 x 0.94 = 45 kN m at the drive axle, against 2 x 16 kN m of tractor spring brake (sized
from UN R13 2.3.2, VEHICLE_REFERENCE_DATA). The trailer was not braked by the tractor's parking lever at all.
Owner requirement: "nie powinienem w ogóle ruszyć jak jest P" (the truck must not move at all with P on).

Decision.
1. **AMT drive-away interlock** (`AmtController.ParkingBrakeApplied`, `ParkingInterlockActive`, `ParkingInterlockEnabled`).
   The vehicle sets the flag from the lever or from spring brakes that are not fully released (state > 0.05, which also
   covers low circuit-3 air). Below 1 m/s, with D/R selected, the AMT stays in Idle: the clutch opens, the accelerator is
   ignored (engine at idle) and the launch gear is pre-selected. After the release the launch starts once the spring
   chambers are released (~0.8 s). The interlock does nothing above 1 m/s: if P is pulled while rolling, the spring brakes
   simply brake. Production AMT trucks are commonly described as refusing to pull away against the parking brake and warning
   the driver (UNVERIFIED, no manufacturer document opened). The behaviour is a WORKING_VALUE design.
2. **Cluster warning API** (`VehicleModel.ParkingBrakeWarning`, `ParkingBrakeWarningCount`). The warning is on while
   the parking brake is applied, D/R is selected, and either the interlock refuses a drive-away or the truck rolls faster
   than 1.5 m/s. The count goes up on each rising edge (chime event, poll and compare, zero GC). The HUD/cluster hookup
   belongs to gameplay-ui (e.g. `Flash("Hamulec postojowy!")` + chime on a count change in `DrivingLabBootstrap`,
   telltale in `CabScreens`). This addendum does not do it.
3. **Trailer braked in park** (`AirDefinition.trailerControlParkBar` = 7.5 bar, WORKING_VALUE). In the park position the
   tractor hand control valve also pressurises the yellow line, as European hand control valves with a trailer-control
   function do (they have a "test" position that releases the trailer so the tractor can be checked alone; UNVERIFIED, from
   memory of the valve type, no data sheet opened). It is the physical layer behind the interlock. With the interlock
   switched off, 40 t at full throttle in launch gear 4 for 11 s gives a peak of 0.05 km/h and 28 mm wind-up
   (`park_brake_hold_no_interlock_comb`). The clutch slips and heats to 135 °C, which is why the interlock exists.
   The spring-brake torque itself is unchanged (16 kN m per tractor rear wheel end). The tractor alone still holds 40 t on 12 % (UN R13 2.3.2).
4. **Standstill tyre relaxation (R6) keeps a braked wheel's own grade share.** A braked trailer wheel now relaxes towards
   Fz·tanθ (capped by its brake), not to 0. Unbraked wheels relax to 0 as before. Without this change, the braked trailer
   handed its whole grade force to the kingpin and the combination crept 6-9 mm on 12 %. `TrailerBrakeSystem.InitServiceChambers`
   starts the trailer chambers at the park pressure in scenarios that begin parked. The Unity `VehicleBody` spawn does not
   call it yet, so the trailer brakes apply about 0.5 s after the spawn (harmless).
5. **Shift-gap validation.** New runner metrics: `max_shift_retard_torque_nm` (wheel brakes + retarder + engine brake
   while an AMT shift is in progress; must be 0 unless commanded) and `min_accel_shift_gap_ms2` (worst per-gap mean dv/dt
   with the clutch open). Both are checked on `launch_flat_comb`. New scenarios: `park_brake_drive_away_comb` (P on +
   full throttle 10 s, then release), `park_brake_hold_no_interlock_comb`, `park_low_air_drive_away_comb` (2 bar, lever
   released). Each one fails on HEAD 111f437.

Consequences.
- P on, full throttle 10 s: 40 t 0.003 km/h (was 15.6), empty 0.0006 km/h (was 16.4, with a stall). Warning raised, clutch
  25-32 °C. After the release: 29 km/h 8 s after the throttle (normal launch, 40 t).
- P off, up-shifts (shift logic unchanged): 0.63 s interruption each (0.12 ramp + 0.15 neutral + 0.20 sync + 0.15 close),
  0 N m of brake/retarder/engine-brake torque in every shift. The gap deceleration is resistance only: laden
  -0.08 to -0.12 m/s² (rolling ~0.05 + aero), empty -0.09 to -0.21 m/s² (aero at 88 km/h). Instantaneous a_long swings
  of ±0.5-1 m/s² for ~0.2 s are the fifth-wheel surge when the driveline unloads, with zero net impulse.
  0-60 / 0-80 km/h: 40 t 26.9 / 46.2 s, empty 13.3 / 20.5 s, solo 9.7 / 13.8 s, all unchanged. The 40 t value is at the
  quick end of the 45-70 s expected for a 40 t / ~500 hp combination on flat (WORKING_VALUE plausibility band, no sourced
  test; the runner band stays 40-95 s, DERIVED).
- Parking on 12 %: the trailer now settles 3.5-4.8 mm after 5 s (was 1.3-3.6) and the tractor 1.0-2.1 mm (was 0.04-0.27).
  This is the relaxation moving load from the stiff initial split to the grade shares. It stops within 60 s (≤ 0.04 mm
  after 60 s). The limits are unchanged and pass (5 mm and 0.5 mm), but the trailer margin is now small.
- Feel: pressing the accelerator with P on gives an idle engine, no movement and a warning. Releasing P (~0.8 s spring
  release) and pressing again gives an ordinary launch.

## Addendum 2026-11-16 (D42): determinism of the .NET runner — scenario runs own their definitions

Context. `RobustnessTests.SameScenario_Twice_IsBitIdentical` failed now and then in CI with no physics change:
`lane_change_80@laden40` (jobs 132991506125, 133424729280: „DIFFERS (2979 sample bits, 7 check values) first: sample 21
(t = 0.22 s)”), `fuzz_flat_wet_laden40` (jobs 132970328885, 133240722071, 133452003127; first difference at 1.58 / 30.25 /
5.54 s), and once `Stage2Tests.Combination_DtVariation_IsConsistent(lane_change_80@laden40)` (job 132910519426). A rerun
passed every time. All of them are coupled combinations; the common factor is the trailer / fifth wheel, not the 40 t load.

Cause (runner, not the physics). `ScenarioRunner.Setup` built every scenario from the one cached `ScenarioRunner.Defs`,
and the models keep references to their definitions (`FifthWheel.Def`, `VehicleModel.Def`, `TrailerModel.Def`).
`TouchSteeringTests.Residual_PlateFrictionSweep_Diagnostic` set `s.Combo.FifthWheel.Def.plateFrictionCreepRateDegS` to
0 / 0.25 / 0.5 / 2 / 4 deg/s for 20 s runs and put the shipped 1.0 back in `finally`, which wrote into the shared cache.
xUnit runs test classes in parallel in one process, so any combination scenario running on another thread at the same
time (the plate-friction creep acts from the first steering input, t = 0.22 s in the lane change) used a different
fifth-wheel friction in one of its two runs. Solver, `Dictionary` order, time, random numbers and JIT tiering were
checked and excluded: the same scenario gives the same bits in a fresh process with `DOTNET_TieredCompilation=0`,
`DOTNET_JITMinOpts=1`, `DOTNET_TieredPGO=0`, and `DOTNET_EnableAVX2=0`, and the FuzzDriver is seeded. Secondary: `Defs` used
`_defs ??= Load()`, which is a race on the first call (two threads can each get their own instance, and then
`ApplyGeometry`'s `ReferenceEquals` guard misses and edits a copy that another run is using).

Decision.
- `Setup(sc, opt, defs: null)` loads a fresh, run-private `DefinitionSet` (0.68 ms each, measured with 200 loads; a run takes
  about 200 ms). A test that changes a definition through its model now changes only its own run. The shared `Defs`
  stays only for tests that read definitions. It is a `Lazy<T>` (thread-safe first load), and the docs say not to modify it.
- The diagnostic test no longer saves and restores the value. It sets it on its own run.
- Regression tests (`RobustnessTests`): `Setup_DefinitionsArePrivateToTheRun` and
  `SameScenario_Twice_IsBitIdentical_WhileAnotherThreadTweaksDefinitions`. The second runs the bit comparison of
  `lane_change_80@laden40` while a second thread builds combinations and changes their fifth-wheel definitions. Without the fix
  both fail 20 / 20, with the signature from CI (first difference at sample 22, t = 0.23 s, 2978 bits).
- The game is not affected. Unity builds one vehicle from its own definitions and has no parallel test runs. The parallel
  xUnit run in CI stays as it is: parallel runs are now a check of run isolation, not something to work around.

Proof (loops of `dotnet test tools/physics-runner/Tests -c Release`, 4 vCPU, .NET 8.0.428, numbers in the PR):
- `RobustnessTests` + `TouchSteeringTests.Residual_PlateFrictionSweep_Diagnostic` in one process (xUnit runs them in parallel
  as in CI): before the fix **198 / 200** iterations failed (`fuzz_flat_wet_laden40` DIFFERS); after the fix **0 / 200**.
- `RobustnessTests` alone: 0 / 200 before and 0 / 200 after. On its own the class does not show the bug, which is why CI saw it only rarely.
- Full suite (as in CI): 0 / 30 before (287 tests; the CI rate is a few failures over about 100 runs) and 0 / 30 after (289 tests).

## Aneks 2026-12-03 · B-070

Właściciel wybrał **wariant B** dla AMT. `maxLaunchGear` wynosi 2 w danych TRAKT i w wartości domyślnej definicji. `clutchMaxTorque` pozostaje przy 4000 Nm jako `WORKING_VALUE` po porównaniu z 3400 Nm (P5). Przy 4000 Nm przejście z limitu 4 na 2 obniżyło energię poślizgu 40 t z 329,39 do 141,47 kJ na płaskim, z 308,03 do 193,28 kJ pod +6% i z 279,62 do 128,37 kJ na −6%. Przy limicie 2 zmiana 4000 → 3400 Nm oszczędziła 3,47–5,24 kJ dla 40 t i dodała 2,36–7,00 kJ dla pustego zestawu. Próba 3400 Nm skróciła start pustego zestawu na +6% do 15 km/h z 6,76 do 4,89 s i usunęła zarejestrowaną redukcję. Maksymalne polecenie sprzęgła na etapie ruszania w tych próbach wyniosło 0,51 przy 4000 Nm i 0,61 przy 3400 Nm. Symulacja obejmuje pojedyncze starty na suchym, do pierwszego wejścia AMT w `Drive`. Pojemność cieplna i tolerancje odczucia jazdy wymagają osobnego odbioru.

Przy 2/4000 cztery dotychczasowe bramki runnera zgłosiły regresje. Pusty zestaw ma jedną redukcję na +6% oraz większą amplitudę kołysania przy zmianie biegu na płaskim, odpowiednio 4,38° przy pełnym pedale (limit 4,0°) i 4,14° przy 60% (limit 3,8°). Zestaw 40 t na +6% osiąga 15 km/h po 5,97 s wobec 4,96 s i dotychczasowej bramki 4,39–5,29 s. Wymaga to kontroli jazdy lidera według ADR 0024 i 0134. CSV runnera zawiera `clutch_slip_power_w` z solvera. Dane i metoda pomiaru są w `artifacts/codex-owner-dec-truck-s25`.

### Integracja B-070 z main

Pomiar B-078 odtworzył cztery regresje przy zmianie samego limitu biegu. Po integracji cel obrotów ruszania uwzględnia pozycję pedału przed cięciem ASR, a sprzęgło nadal dostosowuje przekazywany moment do żądania ograniczonego przez ASR. Pusty zestaw na +6% przestał redukować 2→1 po domknięciu sprzęgła.

Na podjeździe blisko ogranicznika obrotów AMT może pominąć jeden bieg z przełożenia startowego, kiedy prognoza z prędkości drogowej po odcinku z otwartym sprzęgłem nadal sięga istniejącego minimum skip-shiftu i wygenerowany w nowym biegu moment daje wymagany zapas przyspieszenia. Przy stabilnych lub rosnących obrotach i dostatecznej sile napędowej próg przeciążenia silnika na niskich biegach pomija dodatek za nachylenie. Dla 40 t na +6% sekwencja 2→3→4 do 15 km/h zmieniła się na 2→4, a czas skrócił się z 5,97 do 5,06 s przy bramce 4,39–5,29 s. Profil przerwy momentu ADR 0134 zachowano.

W danych TRAKT tłumienie pochylenia kabiny wynosi 0,9 (`WORKING_VALUE`, wcześniej 0,5). Pusty zestaw na płaskim osiągnął 3,62° przy pełnym pedale (limit 4,0°) i 3,69° przy 60% (limit 3,8°). Współczynnik 0,5 nadal obowiązuje w przechyle i ruchu pionowym.

Limit ruszania 2 i robocze 4000 Nm pozostają w danych. Na +6% energia poślizgu do pierwszego stanu Drive wzrosła z 3,15 do 52,03 kJ dla pustego zestawu i z 193,21 do 219,74 kJ dla 40 t. Próba 3400 Nm na poprawionym sterowniku dała odpowiednio 53,10 i 214,32 kJ. Obie nastawy przeszły 65 kontroli w sześciu przebiegach, a próba 3400 Nm dała mieszany wynik energetyczny zależnie od masy i pedału. Odbiór jazdy Win64 pozostaje `UNVERIFIED`. Telemetria, obliczenia i raport są w `artifacts/codex-truck-merge-s25`.

## Aneks 2026-12-04 · B-277

Runner sprawdza pokrycie wszystkich wariantów scenariusza przy wczytywaniu JSON. Kontrola ograniczona do wariantu
musi wskazywać wariant tego scenariusza, a każdy przebieg walidacyjny musi mieć co najmniej jedną kontrolę. Brak
pokrycia lub pomyłka w nazwie kończą się błędem konfiguracji przed zapisaniem CSV.

`diagnosticOnly` deklaruje przebieg do zebrania telemetrii z pustą listą kontroli. Raport zapisuje go ze statusem
diagnostycznym poza licznikiem walidacji. Scenariusze swept-path używają tego trybu, a właściwą ocenę przejazdu
wykonuje ich skrypt na wyeksportowanych danych. Scenariusze odsłuchu A/B z ADR 0232 używają tego trybu do zebrania
telemetrii dla syntezy dźwięku. Szczegóły uruchomienia opisuje sekcja 1 [walidacji fizyki](../PHYSICS_VALIDATION.md).
