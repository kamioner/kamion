using System;

namespace Game.Vehicle.Physics
{
    public enum ShiftRejection { None, RpmTooHigh, RpmTooLow }

    public enum AmtState { Idle = 0, Launch = 1, Drive = 2, ShiftTorqueRamp = 3, ShiftNeutral = 4, ShiftSync = 5, ShiftEngage = 6 }

    /// <summary>
    /// Automated manual transmission (12-speed) logic. Runs once per fixed step and commands the driveline solver.
    ///
    /// Auto mode: launch gear and launch speed from mass and grade; up-shifts only when the truck can still
    /// accelerate in the new gear (tractive force vs. grade + rolling + aero resistance); skip shifts when light;
    /// a grade bonus keeps the engine in its torque plateau on climbs; engine-brake mode holds the engine in the
    /// braking band; an over-rev guard bypasses the anti-hunting hold-off. Every shift interrupts torque
    /// (ramp-down, neutral, synchronisation by rev matching, clutch close).
    /// Manual mode: the driver picks the gear (ShiftUp/ShiftDown edges); the AMT rejects shifts that would over-rev
    /// or lug the engine, protects against stalling and still operates the clutch.
    /// Clutch thermal model: energy from slip, temperature with a first-order cooling.
    /// </summary>
    public sealed class AmtController
    {
        public readonly GearboxDefinition Def;
        readonly double _finalDrive;

        /// <summary>Engaged gear: 0 = neutral, 1..N forward, -1 reverse.</summary>
        public int Gear { get; private set; }
        public AmtState State { get; private set; }
        /// <summary>Clutch engagement command 0..1 (fraction of capacity).</summary>
        public double ClutchCommand { get; private set; }
        /// <summary>Multiplier applied to the accelerator demand (torque interruption during shifts).</summary>
        public double TorqueScale { get; private set; } = 1;
        /// <summary>Engine speed target for rev matching (rad/s), 0 = none.</summary>
        public double EngineTargetOmega { get; private set; }
        public int TargetGear { get; private set; }
        /// <summary>Up-shift in progress with the clutch open and the engine above the new gear's speed: the vehicle applies
        /// the engine brake to synchronise faster (ADR 0134, gearbox upshiftEngineBrakeSync).</summary>
        public bool SyncBrakeRequest { get; private set; }
        /// <summary>The engine brake used for the up-shift sync must be off before the clutch transmits torque again
        /// (true during ShiftEngage after a sync-braked up-shift; the vehicle releases the brake at once).</summary>
        public bool SyncBrakeCut { get; private set; }
        int _shiftFromGear;
        bool _syncBraked;
        /// <summary>Running mean of the sync time beyond shiftSyncTime of recent up-shifts [s] (feeds the shift-duration prediction).</summary>
        double _syncExtraEst;
        public int ShiftCount { get; private set; }
        public int RejectedShiftCount { get; private set; }
        // Latch across physics ticks so a slower cab refresh cannot miss the refusal.
        public ShiftRejection LastShiftRejection { get; private set; }
        public bool Manual { get; private set; }
        /// <summary>Set by the vehicle each step: ABS is currently modulating a wheel.</summary>
        public bool AbsActive;
        /// <summary>Set by the vehicle each step: the driver requests endurance braking (engine brake).</summary>
        public bool EngineBrakeRequest;
        /// <summary>
        /// Accelerator demand for the shift schedule and launch speed target (before the ASR torque cut);
        /// &lt; 0 = use the throttle input.
        /// ADR 0201b: ASR cuts the engine torque, not the driver's demand; reading the ASR-reduced torque request as a lifted
        /// pedal moved the up-shift line down (light-throttle schedule) during an ASR-limited launch.
        /// </summary>
        public double ShiftSchedulePedal = -1;
        /// <summary>
        /// Set by the vehicle each step: parking brake lever applied or spring brakes not fully released
        /// (also low circuit-3 air). Drives the drive-away interlock (ADR 0004 addendum 2026-11-10).
        /// </summary>
        public bool ParkingBrakeApplied;
        /// <summary>Drive-away interlock switch (default on). Off only to test that the brakes alone hold the truck.</summary>
        public bool ParkingInterlockEnabled = true;
        /// <summary>
        /// True while the interlock is refusing a drive-away: parking brake applied, D/R selected, accelerator
        /// pressed, (near) standstill. The clutch stays open and the accelerator is ignored (engine idles).
        /// </summary>
        public bool ParkingInterlockActive { get; private set; }

        public double ClutchTempC { get; private set; } = 25;
        public double ClutchEnergyJ { get; private set; }
        public bool ClutchOverheat => ClutchTempC > Def.clutchWarnTempC;

        double _timer, _sinceUpshift = 100, _sinceShift = 100;
        double _rpmRate, _prevRpm;
        bool _rpmRateValid; // false until the first Update after construction / ForceState (no 0 -> rpm spike)
        bool _prevUp, _prevDown;
        int _manualGear;
        GearSelector _lastSelector = GearSelector.Neutral;
        /// <summary>Direction request refused above walking pace. The same latched request stays refused after the stop
        /// until the selector leaves it (B-512): the cab keeps the last button, so a stale R/D must not engage later.</summary>
        bool _selectorRejectHold;
        GearSelector _rejectedSelector;
        const double SelectorEngageSpeed = 1.0;

        /// <summary>Filter one button edge before the cab latches a direction for the HUD, cameras and driveline.</summary>
        public static GearSelector CabSelector(GearSelector current, GearSelector requested, double speed)
        {
            // The AMT can re-engage a road gear after an accidental N while rolling forward.
            if (current == GearSelector.Neutral && requested == GearSelector.Drive
                && speed >= -SelectorEngageSpeed && !double.IsInfinity(speed))
                return requested;
            return DirectionRequest.Evaluate(current, requested, true, speed, SelectorEngageSpeed).Command ?? current;
        }

        public AmtController(GearboxDefinition def, double finalDrive)
        {
            def.Validate();
            Def = def;
            _finalDrive = finalDrive;
        }

        public double GearRatio(int gear)
        {
            if (gear == 0) return 0;
            if (gear < 0) return -Def.reverseRatio;
            return Def.forwardRatios[Math.Min(gear, Def.ForwardGearCount) - 1];
        }

        /// <summary>Total ratio engine -> wheel (signed), 0 in neutral.</summary>
        public double TotalRatio => GearRatio(Gear) * _finalDrive;
        public double Efficiency => Def.efficiency;

        public void ForceState(int gear, bool clutchClosed)
        {
            LastShiftRejection = ShiftRejection.None;
            _selectorRejectHold = false;
            _lastSelector = gear > 0 ? GearSelector.Drive : (gear < 0 ? GearSelector.Reverse : GearSelector.Neutral);
            Gear = gear;
            TargetGear = gear;
            _manualGear = Math.Max(1, gear);
            State = clutchClosed && gear != 0 ? AmtState.Drive : AmtState.Idle;
            ClutchCommand = clutchClosed ? 1 : 0;
            TorqueScale = 1;
            EngineTargetOmega = 0;
            _sinceUpshift = _sinceShift = Def.shiftCooldown;
            _rpmRateValid = false;
        }

        /// <summary>Chooses the highest launch gear able to deliver the resistance force with margin.</summary>
        public int ChooseLaunchGear(double massKg, double gradeSin, double wheelRadius, double fullLoadTorqueAtLaunch)
        {
            double need = massKg * 9.81 * (Math.Max(gradeSin, 0) + 0.012) * 2.5; // 2.5x margin (WORKING_VALUE)
            int best = 1;
            for (int g = 1; g <= Math.Min(Def.maxLaunchGear, Def.ForwardGearCount); g++)
            {
                double f = fullLoadTorqueAtLaunch * 0.6 * GearRatio(g) * _finalDrive * Def.efficiency / wheelRadius;
                if (f >= need) best = g;
            }
            return best;
        }

        /// <summary>Tractive force at the wheels in a gear at an engine speed and load fraction [N].</summary>
        double Tractive(Engine engine, int gear, double omega, double load, double wheelRadius, double fdEff) =>
            engine.FullLoadTorque(omega) * load * Math.Abs(GearRatio(gear)) * _finalDrive * Def.efficiency * fdEff / wheelRadius;

        /// <summary>
        /// Update once per fixed step.
        /// drivelineOmega: mean driven-wheel speed (rad/s). resistanceForce: grade + rolling + aero resistance [N]
        /// (positive opposes forward motion), used by the mass/grade-aware shift strategy.
        /// </summary>
        public void Update(double dt, in DriverInput input, double vehicleSpeed, double drivelineOmega, Engine engine,
            double massKg, double gradeSin, double wheelRadius, double resistanceForce = 0, double finalDriveEfficiency = 0.97)
        {
            double throttle = MathUtil.Clamp01(input.Throttle);
            double engOmega = engine.Omega;
            double rpm = engOmega * MathUtil.RadSToRpm;
            double idle = engine.IdleOmega;
            _sinceUpshift += dt; _sinceShift += dt;
            SyncBrakeRequest = false; SyncBrakeCut = false;
            if (!_rpmRateValid) { _prevRpm = rpm; _rpmRate = 0; _rpmRateValid = true; }
            double rr = (rpm - _prevRpm) / dt;
            _rpmRate += (rr - _rpmRate) * Math.Min(1.0, dt / 0.15);
            _prevRpm = rpm;

            // --- mode & manual requests (edge-triggered) ---
            if (input.ManualMode != Manual)
            {
                LastShiftRejection = ShiftRejection.None;
                Manual = input.ManualMode;
                _manualGear = Gear > 0 ? Gear : Math.Max(1, _manualGear);
            }
            bool upEdge = input.ShiftUp && !_prevUp, downEdge = input.ShiftDown && !_prevDown;
            _prevUp = input.ShiftUp; _prevDown = input.ShiftDown;

            // --- selector handling ---
            if (input.Selector != _lastSelector)
            {
                if (_selectorRejectHold && input.Selector == _rejectedSelector)
                {
                    // Same request still held after a high-speed refusal: do not engage it once the truck stops.
                }
                else
                {
                    bool slow = Math.Abs(vehicleSpeed) < SelectorEngageSpeed;
                    // From Neutral, Drive is allowed while rolling forward so an accidental N does not
                    // leave the truck without a gear until walking pace. Reverse stays gated: the single
                    // reverse ratio would over-rev if engaged well above walking pace.
                    bool rollingDrive = input.Selector == GearSelector.Drive
                        && _lastSelector == GearSelector.Neutral
                        && vehicleSpeed >= -SelectorEngageSpeed;
                    if (input.Selector == GearSelector.Neutral || slow || rollingDrive)
                    {
                        LastShiftRejection = ShiftRejection.None;
                        Gear = 0; State = AmtState.Idle; ClutchCommand = 0; _lastSelector = input.Selector;
                        _selectorRejectHold = false;
                    }
                    else
                    {
                        // Keep every refused request latched out, including requests from Neutral (B-512).
                        _selectorRejectHold = true;
                        _rejectedSelector = input.Selector;
                    }
                }
            }
            else _selectorRejectHold = false;

            if (_lastSelector == GearSelector.Neutral)
            {
                Gear = 0; ClutchCommand = 0; TorqueScale = 1; EngineTargetOmega = 0; State = AmtState.Idle;
                return;
            }

            bool reverse = _lastSelector == GearSelector.Reverse;
            bool ebMode = EngineBrakeRequest && throttle < 0.02 && !reverse;

            // --- drive-away interlock (ADR 0004 addendum 2026-11-10) ---
            // Modern AMTs do not pull away against applied spring brakes: the 40 t combination otherwise drags
            // through the tractor spring brakes in the launch gear (4th: ~45 kN m at the drive axle vs 32 kN m of
            // spring brake). At (near) standstill with the parking brake applied the clutch stays open and the
            // accelerator is ignored; the vehicle raises a warning. Above walking pace (P pulled while rolling,
            // emergency use) the gearbox is left alone and the spring brakes just brake.
            bool interlock = ParkingInterlockEnabled && ParkingBrakeApplied && Math.Abs(vehicleSpeed) < 1.0
                && (State == AmtState.Idle || State == AmtState.Launch || State == AmtState.Drive);
            ParkingInterlockActive = interlock && throttle > 0.02;
            if (interlock && (State != AmtState.Drive || throttle > 0.02))
            {
                State = AmtState.Idle;
                TorqueScale = 0; EngineTargetOmega = 0;
                ClutchCommand = MathUtil.MoveTowards(ClutchCommand, 0, dt * 6);
                if (Manual)
                {
                    if (upEdge) _manualGear = Math.Min(_manualGear + 1, Def.maxLaunchGear);
                    if (downEdge) _manualGear = Math.Max(_manualGear - 1, 1);
                }
                // Pre-select the launch gear (cluster shows it, clutch open) so the release is an ordinary launch.
                if (Gear == 0 || Manual || reverse)
                    Gear = reverse ? -1 : Manual ? _manualGear
                        : ChooseLaunchGear(massKg, gradeSin, wheelRadius, engine.FullLoadTorque(Def.launchRpmFull * MathUtil.RpmToRadS));
                return;
            }

            switch (State)
            {
                case AmtState.Idle:
                {
                    TorqueScale = 1; EngineTargetOmega = 0;
                    ClutchCommand = MathUtil.MoveTowards(ClutchCommand, 0, dt * 6);
                    int launch;
                    if (reverse) launch = -1;
                    else if (Manual)
                    {
                        if (upEdge) _manualGear = Math.Min(_manualGear + 1, Def.maxLaunchGear);
                        if (downEdge) _manualGear = Math.Max(_manualGear - 1, 1);
                        launch = _manualGear;
                    }
                    else launch = ChooseLaunchGear(massKg, gradeSin, wheelRadius, engine.FullLoadTorque(Def.launchRpmFull * MathUtil.RpmToRadS));
                    if (!reverse && Gear == 0 && Math.Abs(vehicleSpeed) >= 2.0)
                    {
                        // Re-engaging Drive from Neutral at road speed: a launch gear would over-rev.
                        int road = GearForRoadSpeed(drivelineOmega, ebMode, engine);
                        if (road > 0) { Gear = road; _manualGear = road; }
                        else Gear = launch;
                    }
                    else if (Math.Abs(vehicleSpeed) < 2.0 || Gear == 0) Gear = launch;
                    if (throttle > 0.02 && !engine.Stalled) State = AmtState.Launch;
                    else if (!reverse && Gear > 0 && Math.Abs(vehicleSpeed) >= 2.0 && input.Brake < 0.05 && !AbsActive)
                    {
                        // Rolling in D without throttle: pick the matching gear and close the clutch (coasting / engine braking).
                        double minRpm = ebMode ? Def.engineBrakeDownshiftRpm : Def.downshiftRpmLight + 150;
                        int g = BestGearForSpeed(drivelineOmega, minRpm, ebMode ? Def.engineBrakeUpshiftRpm : Def.upshiftRpmFull);
                        if (g > 0) { Gear = g; _manualGear = g; State = AmtState.Launch; }
                    }
                    break;
                }
                case AmtState.Launch:
                {
                    TorqueScale = 1; EngineTargetOmega = 0;
                    if (AbsActive) { State = AmtState.Idle; break; }
                    // Launch speed rises with the force the start needs (heavy / uphill).
                    double needF = massKg * 9.81 * (Math.Max(gradeSin, 0) + 0.008);
                    double haveF = Tractive(engine, Math.Max(1, Math.Abs(Gear)), Def.launchRpmFull * MathUtil.RpmToRadS, 1.0, wheelRadius, finalDriveEfficiency);
                    double loadFrac = haveF > 0 ? MathUtil.Clamp01(needF / haveF) : 0;
                    // ASR limits available torque. Dropping the launch speed target at the same time lets
                    // the clutch lock near idle while the driver still needs torque to pull away.
                    double launchPedal = ShiftSchedulePedal >= 0 ? MathUtil.Clamp01(ShiftSchedulePedal) : throttle;
                    double launchOmega = (MathUtil.Lerp(Def.launchRpmLight, Def.launchRpmFull, launchPedal) + Def.launchRpmLoadBonus * loadFrac * launchPedal) * MathUtil.RpmToRadS;
                    double slip = engOmega - Math.Abs(TotalRatio) * Math.Abs(drivelineOmega);
                    if (throttle < 0.02 && Math.Abs(vehicleSpeed) < 2.0)
                    {
                        State = AmtState.Idle;
                        break;
                    }
                    double ff = engine.FullLoadTorque(engOmega) * throttle / Def.clutchMaxTorque;
                    double cmd = ff + 0.01 * (engOmega - launchOmega);
                    if (throttle < 0.02) cmd = 1; // rolling engagement (coast / engine brake)
                    // Creep function: with a small pedal the clutch transmits a fixed creep torque at idle
                    // (manoeuvring, coupling); the idle governor supplies it.
                    else if (throttle < Def.creepPedal) cmd = Math.Max(cmd, Def.creepTorqueNm / Def.clutchMaxTorque);
                    bool antiStall = engOmega < idle * 0.95;
                    if (antiStall) cmd = Math.Min(cmd, ClutchCommand - dt * AntiStallOpenRate); // anti-stall
                    cmd = MathUtil.Clamp01(cmd);
                    ClutchCommand = MathUtil.MoveTowards(ClutchCommand, cmd, dt * (antiStall ? AntiStallOpenRate : 4.0));
                    // Close only when the clutch is synchronous AND the drive wheels are not spinning (the
                    // engine-to-road slip, referenced to vehicle speed, is small): a launch with wheelspin keeps slipping the clutch.
                    double roadSlip = engOmega - Math.Abs(TotalRatio) * Math.Abs(vehicleSpeed) / wheelRadius;
                    if (Math.Abs(slip) < 4.0 && Math.Abs(drivelineOmega) > 0.5 && roadSlip < 0.15 * engOmega + 8.0)
                    {
                        State = AmtState.Drive;
                        _sinceShift = 0;
                    }
                    break;
                }
                case AmtState.Drive:
                {
                    TorqueScale = 1; EngineTargetOmega = 0;
                    ClutchCommand = MathUtil.MoveTowards(ClutchCommand, 1, dt * 3);
                    // Anti-stall: open the clutch when the engine is dragged down to idle without throttle,
                    // and whenever ABS is regulating (wheel lock must not drag the engine down).
                    if ((engOmega < idle * 1.05 && throttle < 0.05) || AbsActive)
                    {
                        State = AmtState.Idle;
                        break;
                    }
                    if (engOmega < idle * 0.9 && (Gear == -1 || Gear <= Def.maxLaunchGear))
                    {
                        State = AmtState.Launch;
                        break;
                    }
                    if (reverse) break;
                    if (Manual) ManualDrive(rpm, upEdge, downEdge, engine);
                    else AutoDrive(rpm, ShiftSchedulePedal >= 0 ? MathUtil.Clamp01(ShiftSchedulePedal) : throttle, ebMode, engine, massKg, gradeSin, wheelRadius, resistanceForce, finalDriveEfficiency, vehicleSpeed);
                    break;
                }
                case AmtState.ShiftTorqueRamp:
                    _timer += dt;
                    if (Def.shiftTorqueRampInTime > Def.shiftClutchCloseTime)
                    {
                        // ADR 0134: smooth (smoothstep) torque fade-out, no jerk step at the start or end of the fade.
                        double u = MathUtil.Clamp01(_timer / Def.shiftTorqueRampTime);
                        TorqueScale = 1 - u * u * (3 - 2 * u);
                    }
                    else TorqueScale = 1 - MathUtil.Clamp01(_timer / Def.shiftTorqueRampTime);
                    if (_timer >= Def.shiftTorqueRampTime) { State = AmtState.ShiftNeutral; _timer = 0; }
                    break;
                case AmtState.ShiftNeutral:
                    _timer += dt;
                    TorqueScale = 0;
                    ClutchCommand = MathUtil.MoveTowards(ClutchCommand, 0, dt / Math.Max(0.02, Def.shiftNeutralTime * 0.5));
                    // Up-shift: the engine brake pulls the engine down towards the new gear's speed once the clutch is open.
                    SyncBrakeRequest = Def.upshiftEngineBrakeSync && TargetGear > _shiftFromGear && ClutchCommand <= 0;
                    _syncBraked |= SyncBrakeRequest;
                    if (_timer >= Def.shiftNeutralTime) { Gear = 0; State = AmtState.ShiftSync; _timer = 0; }
                    break;
                case AmtState.ShiftSync:
                {
                    _timer += dt;
                    ClutchCommand = 0;
                    TorqueScale = 0;
                    EngineTargetOmega = Math.Max(idle, Math.Abs(GearRatio(TargetGear) * _finalDrive * drivelineOmega));
                    double syncErrRpm = (engOmega - EngineTargetOmega) * MathUtil.RadSToRpm;
                    SyncBrakeRequest = Def.upshiftEngineBrakeSync && TargetGear > _shiftFromGear && syncErrRpm > 20;
                    _syncBraked |= SyncBrakeRequest;
                    // ADR 0134: with engine-brake sync the clutch closes only once the engine is near the new gear's speed
                    // (or after shiftSyncMaxExtraTime): closing on a 200-300 rpm overspeed dumps the engine inertia into the
                    // driveline as a jolt that rocks the chassis, the trailer and the cab.
                    bool synced = !Def.upshiftEngineBrakeSync || Math.Abs(syncErrRpm) < Def.shiftSyncToleranceRpm || _timer >= Def.shiftSyncTime + Def.shiftSyncMaxExtraTime;
                    if (_timer >= Def.shiftSyncTime && synced)
                    {
                        if (Def.upshiftEngineBrakeSync && TargetGear > _shiftFromGear)
                            _syncExtraEst += 0.5 * (Math.Max(0, _timer - Def.shiftSyncTime) - _syncExtraEst);
                        Gear = TargetGear; State = AmtState.ShiftEngage; _timer = 0; SyncBrakeRequest = false;
                    }
                    break;
                }
                case AmtState.ShiftEngage:
                    _timer += dt;
                    SyncBrakeCut = _syncBraked;
                    EngineTargetOmega = 0;
                    double f = MathUtil.Clamp01(_timer / Def.shiftClutchCloseTime);
                    ClutchCommand = f;
                    // ADR 0134: the engine torque comes back on a smoothstep over shiftTorqueRampInTime (no jerk step at
                    // either end), so the chassis and the sprung cab are not kicked into a pitch oscillation on every shift.
                    double rampIn = Math.Max(Def.shiftTorqueRampInTime, Def.shiftClutchCloseTime);
                    if (Def.shiftTorqueRampInTime > Def.shiftClutchCloseTime)
                    {
                        double u = MathUtil.Clamp01(_timer / rampIn);
                        TorqueScale = u * u * (3 - 2 * u);
                    }
                    else TorqueScale = f;
                    if (_timer >= rampIn)
                    {
                        State = AmtState.Drive; TorqueScale = 1; ClutchCommand = 1;
                    }
                    break;
            }
        }

        /// <summary>
        /// Anti-stall clutch opening rate in Launch [1/s] (ADR 0201b; was 2/s target offset + 4/s slew): full stroke in
        /// ~0.125 s, the same order as the 0.15 s clutch phases of a shift. At 2/s an ASR torque cut at crawl speed let the
        /// engine fall ~1500 rpm/s while the clutch was still at 0.7-0.9 and stalled it (reverse_dock_s_maneuver_comb@laden40).
        /// </summary>
        const double AntiStallOpenRate = 8.0;

        void AutoDrive(double rpm, double throttle, bool ebMode, Engine engine, double massKg, double gradeSin,
            double wheelRadius, double resistance, double fdEff, double speed)
        {
            double govRpm = engine.Def.governorStartRpm;
            bool overRev = !ebMode && rpm > govRpm - 50 && throttle > 0.05;
            bool ebOverRev = ebMode && rpm > Def.engineBrakeUpshiftRpm;
            if (!overRev && !ebOverRev && _sinceShift < Def.sameDirectionCooldown) return;

            // ---------- up-shift ----------
            double upRpm = ebMode ? Def.engineBrakeUpshiftRpm : MathUtil.Lerp(Def.upshiftRpmLight, Def.upshiftRpmFull, throttle);
            // Predict where the engine will be when the torque comes back (shift duration x rpm rate).
            double shiftDur = Def.shiftTorqueRampTime + Def.shiftNeutralTime;
            double rpmPred = rpm + Math.Max(0, _rpmRate) * shiftDur;
            // Effective down-shift line (incl. grade bonus): an up-shift must land clearly above it, or it hunts.
            double downLine = MathUtil.Lerp(Def.downshiftRpmLight, Def.downshiftRpmFull, throttle);
            if (gradeSin > Def.gradeDownshiftThreshold && throttle > 0.5) downLine += Def.gradeDownshiftBonusRpm;
            // Speed lost during the torque interruption (resistance only, no drive) -> rpm after the shift is lower.
            // + the extra engine-brake synchronisation time the last up-shifts actually needed (running mean; ADR 0134 review P2).
            double totalShift = Def.shiftTorqueRampTime + Def.shiftNeutralTime + Def.shiftSyncTime + Math.Max(Def.shiftClutchCloseTime, Def.shiftTorqueRampInTime) * 0.5
                + _syncExtraEst;
            double dv = Math.Max(0, resistance) / Math.Max(massKg, 1) * totalShift;
            double speedFactor = speed > 0.5 ? Math.Max(0.5, 1 - dv / speed) : 1;
            if (Gear < Def.ForwardGearCount && (rpmPred > upRpm || overRev || ebOverRev))
            {
                double minAfter = ebMode ? Def.engineBrakeDownshiftRpm + 100 : Math.Max(MathUtil.Lerp(Def.minRpmAfterUpshiftLight, Def.minRpmAfterUpshiftFull, throttle), downLine + 100);
                int best = 0;
                for (int k = 1; k <= Def.maxSkip && Gear + k <= Def.ForwardGearCount; k++)
                {
                    double after = rpm * GearRatio(Gear + k) / GearRatio(Gear) * (ebMode ? 1 : speedFactor);
                    // Light-load skip shift (ADR 0134): a light combination with a firm pedal skips a gear when the engine
                    // still lands in the full-torque plateau and the truck keeps accelerating strongly in the target gear.
                    // It must also land at or above the lugging guard (down-shift line - 150, incl. the grade bonus), or it hunts (6 % climb).
                    bool lightSkip = false;
                    if (k == 2 && !ebMode && throttle > 0.5 && Def.skipShiftMinRpmAfter > 0 && after < minAfter
                        && after >= Math.Max(Def.skipShiftMinRpmAfter, downLine - 150))
                    {
                        double fSkip = Tractive(engine, Gear + k, after * MathUtil.RpmToRadS, throttle, wheelRadius, fdEff);
                        lightSkip = (fSkip - resistance) / Math.Max(massKg, 1) >= Def.skipShiftMinAccel * throttle;
                    }
                    bool lowGearSkip = false;
                    if (k == 2 && Gear <= Def.maxLaunchGear && overRev && gradeSin > Def.gradeDownshiftThreshold
                        && after < minAfter && !lightSkip && Def.skipShiftMinRpmAfter > 0)
                    {
                        // Near the governor on a climb, test whether a skip from a launch gear can reach
                        // the torque band. Predict from road speed over the open-clutch portion only.
                        double coastTime = Def.shiftNeutralTime * 0.5 + Def.shiftSyncTime + _syncExtraEst;
                        double coastSpeed = Math.Max(0, speed - Math.Max(0, resistance) / Math.Max(massKg, 1) * coastTime);
                        after = coastSpeed / wheelRadius * GearRatio(Gear + k) * _finalDrive * MathUtil.RadSToRpm;
                        lowGearSkip = after >= Def.skipShiftMinRpmAfter;
                    }
                    if (after < minAfter && !lightSkip && !lowGearSkip && !(k == 1 && (overRev || ebOverRev))) continue;
                    if (!ebMode && throttle > 0.3)
                    {
                        // Mass/grade awareness: the truck must still accelerate in the new gear.
                        double fAfter = Tractive(engine, Gear + k, after * MathUtil.RpmToRadS, throttle, wheelRadius, fdEff);
                        double accel = (fAfter - resistance) / Math.Max(massKg, 1);
                        // At the governor the next gear is taken even with little reserve, but only if it can at
                        // least hold the speed: on a steep climb the engine stays on the governor instead of
                        // up-shifting into a gear that drops back down (4-5-4 hunting at 12 %, ADR 0024).
                        if (accel < Def.minAccelAfterUpshift * throttle && !(k == 1 && overRev && accel >= 0)) continue;
                    }
                    best = Gear + k;
                }
                if (best > 0) { BeginShift(best); return; }
            }

            // ---------- down-shift ----------
            if (Gear <= 1) return;
            double downRpm;
            if (ebMode)
            {
                if (speed < 15 / 3.6) return; // no engine-brake downshifts at walking pace
                downRpm = Def.engineBrakeDownshiftRpm;
            }
            else
            {
                downRpm = MathUtil.Lerp(Def.downshiftRpmLight, Def.downshiftRpmFull, throttle);
                if (gradeSin > Def.gradeDownshiftThreshold && throttle > 0.5) downRpm += Def.gradeDownshiftBonusRpm;
            }
            // Down-shift hold while pulling (ADR 0024). The up-shift only picks a gear in which the truck still
            // accelerates by at least minAccelAfterUpshift x throttle; the down-shift is the exact mirror: while the
            // same force balance (full-load torque x throttle in the current gear minus grade + rolling + aero) still
            // gives that acceleration, the engine is pulling, not lugging, and a shift would only cost a torque
            // interruption on the grade and bring the up-shift straight back (3-2-3 after an ASR-limited hill start,
            // 5-4-5 on 12 %). Model-based on purpose: the measured rpm trend is distorted for ~0.5 s after every clutch
            // close. If the model is optimistic (ASR, wrong mass) the engine keeps falling and the lugging guard below
            // fires; it judges the engine speed one shift duration ahead (mirror of the up-shift rpm prediction), so a
            // fast-rising engine just after the launch clutch closes is not "lugging", a falling one downshifts at once.
            // Not in engine-brake mode: there a rising rpm means the truck runs away downhill and wants the lower gear.
            bool pulling = !ebMode && throttle > 0.3 &&
                (Tractive(engine, Gear, rpm * MathUtil.RpmToRadS, throttle, wheelRadius, fdEff) - resistance) / Math.Max(massKg, 1)
                >= Def.minAccelAfterUpshift * throttle;
            double rpmDown = ebMode ? rpm : rpm + Math.Max(0, _rpmRate) * totalShift;
            // Give the low gears time to pull through the grade bonus after a skip.
            // A falling engine speed or insufficient tractive force still triggers the normal guard.
            double luggingRpm = pulling && Gear <= Def.maxLaunchGear + Def.maxSkip && _rpmRate >= 0
                ? Math.Min(downRpm, Def.downshiftRpmFull)
                : downRpm;
            bool lugging = rpmDown < luggingRpm - 150;
            if (rpm < downRpm && (lugging || (!pulling && _sinceUpshift > Def.shiftCooldown)))
            {
                double ceiling = ebMode ? Def.engineBrakeUpshiftRpm - 100 : MathUtil.Lerp(Def.upshiftRpmLight, Def.upshiftRpmFull, throttle) - 100;
                int target = Gear - 1;
                for (int k = 1; k <= Def.maxSkip && Gear - k >= 1; k++)
                {
                    double after = rpm * GearRatio(Gear - k) / GearRatio(Gear);
                    if (after > ceiling && k > 1) break;
                    target = Gear - k;
                    if (after >= downRpm + 150) break;
                }
                BeginShift(target);
            }
        }

        void Reject(ShiftRejection reason)
        {
            LastShiftRejection = reason;
            RejectedShiftCount++;
        }

        void ManualDrive(double rpm, bool upEdge, bool downEdge, Engine engine)
        {
            double maxRpm = engine.Def.maxRpm;
            if (upEdge && Gear < Def.ForwardGearCount)
            {
                double after = rpm * GearRatio(Gear + 1) / GearRatio(Gear);
                if (after >= Def.manualMinRpmAfterShift) { BeginShift(Gear + 1); _manualGear = Gear + 1; return; }
                Reject(ShiftRejection.RpmTooLow);
            }
            if (downEdge && Gear > 1)
            {
                double after = rpm * GearRatio(Gear - 1) / GearRatio(Gear);
                if (after <= maxRpm) { BeginShift(Gear - 1); _manualGear = Gear - 1; return; }
                Reject(ShiftRejection.RpmTooHigh);
            }
            // Protection: a manual box would stall here; the AMT downshifts on its own.
            if (rpm < Def.manualProtectDownshiftRpm && Gear > 1 && _sinceShift > Def.sameDirectionCooldown)
            {
                BeginShift(Gear - 1);
                _manualGear = Gear - 1;
            }
        }

        /// <summary>Clutch heating from the slip power of the last step [W].</summary>
        public void UpdateClutchThermal(double slipPowerW, double dt, double ambientC = 25)
        {
            ClutchEnergyJ += slipPowerW * dt;
            ClutchTempC += (slipPowerW / Def.clutchHeatCapacity - (ClutchTempC - ambientC) / Def.clutchCoolingTimeConstant) * dt;
        }

        /// <summary>Road gear for a rolling engagement: comfort window first, otherwise the highest gear under max rpm.</summary>
        int GearForRoadSpeed(double drivelineOmega, bool ebMode, Engine engine)
        {
            double minRpm = ebMode ? Def.engineBrakeDownshiftRpm : Def.downshiftRpmLight + 150;
            double maxRpm = ebMode ? Def.engineBrakeUpshiftRpm : Def.upshiftRpmFull;
            int g = BestGearForSpeed(drivelineOmega, minRpm, maxRpm);
            if (g > 0) return g;
            int best = 0;
            for (int i = 1; i <= Def.ForwardGearCount; i++)
            {
                double rpm = Math.Abs(GearRatio(i) * _finalDrive * drivelineOmega) * MathUtil.RadSToRpm;
                if (rpm <= engine.Def.maxRpm) best = i;
                else break;
            }
            return best;
        }

        public int BestGearForSpeed(double drivelineOmega, double minRpm) => BestGearForSpeed(drivelineOmega, minRpm, Def.upshiftRpmFull);

        public int BestGearForSpeed(double drivelineOmega, double minRpm, double maxRpm)
        {
            int best = 0;
            for (int g = 1; g <= Def.ForwardGearCount; g++)
            {
                double rpm = Math.Abs(GearRatio(g) * _finalDrive * drivelineOmega) * MathUtil.RadSToRpm;
                if (rpm >= minRpm && rpm < maxRpm) best = g;
            }
            return best;
        }

        void BeginShift(int target)
        {
            LastShiftRejection = ShiftRejection.None;
            if (target > Gear) _sinceUpshift = 0;
            _sinceShift = 0;
            _shiftFromGear = Gear;
            _syncBraked = false;
            TargetGear = target;
            State = AmtState.ShiftTorqueRamp;
            _timer = 0;
            ShiftCount++;
        }
    }
}
