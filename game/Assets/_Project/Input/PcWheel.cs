using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Game.Controls
{
    /// <summary>Menu-only reader. No driver intent, action buttons or feedback sink.</summary>
    public sealed class PedalPreview : IDisposable
    {
        struct Pedal
        {
            readonly AxisControl axis;
            AxisCalibrator travel;
            public bool Bidirectional => travel.HasSample && travel.Max - travel.Centre > .35f && travel.Centre - travel.Min > .35f;
            public AxisCalibration Capture() => travel.Covers(.9f)
                ? travel.ToPedal(travel.Centre, calibration.deadZoneLow, calibration.deadZoneHigh) : null;
            /// <summary>ZC-25: this axis swept both ways from rest — store it as a combined (throttle/brake) axis calibration.</summary>
            public AxisCalibration CaptureCombined() => travel.Covers(.9f) ? travel.ToSteering(0) : null;
            readonly AxisCalibration calibration;
            readonly bool calibrated;
            AutoPedal auto;

            public Pedal(InputDevice device, WheelAxisBinding binding, AxisCalibration saved)
            {
                travel = default;
                axis = Resolve(device, binding);
                calibration = saved ?? binding?.calibration ?? new AxisCalibration();
                calibrated = saved != null || binding?.calibrated == true;
                auto = AutoPedal.Create(binding?.expectedSpan ?? 1f);
            }

            public float? Read(Func<AxisControl, float> sample)
            {
                if (axis == null) return null;
                float raw = sample(axis);
                if (!travel.HasSample) travel.MarkCentre(raw);
                travel.Observe(raw);
                return calibrated ? WheelAxisMath.Pedal(raw, calibration)
                    : auto.Value(raw, calibration.deadZoneLow, calibration.deadZoneHigh);
            }
        }

        readonly Func<AxisControl, float> sample;
        readonly WheelSettings settings;
        readonly WheelProfileSet profiles;
        InputDevice device;
        Pedal throttle, brake, clutch;
        AxisControl combined, steer;
        AxisCalibrator wheelTravel;
        WheelDeviceProfile bound;
        public float? Steering { get; private set; }

        public bool Capture()
        {
            if (device == null || !device.added || dirty || !wheelTravel.Covers(bound.steer.expectedSpan)) return false;
            float centre = sample(steer);
            float margin = (wheelTravel.Max - wheelTravel.Min) * .3f;
            if (centre < wheelTravel.Min + margin || centre > wheelTravel.Max - margin) return false;
            wheelTravel.MarkCentre(centre);
            var record = settings.CalibrationFor(bound.id) ?? new WheelCalibrationRecord { profileId = bound.id };
            record.steer = wheelTravel.ToSteering(0);
            record.hasSteer = true;
            var gas = throttle.Capture();
            var service = brake.Capture();
            var coupling = clutch.Capture();
            // The user swept both pedals with feet initially off. Opposite excursions
            // on gas with no independent brake travel indicate combined mode.
            if (combined == null && throttle.Bidirectional && service == null)
            {
                settings.combinedAxis = true;
                // ZC-25: store the shared-axis calibration (rest + both ends) so Bind/Sample can SplitCombined
                // instead of mapping the throttle axis with the -1..1 centre-0 profile guess.
                var detected = throttle.CaptureCombined();
                if (detected != null) { record.combined = detected; record.hasCombined = true; }
            }
            if (combined != null && combinedTravel.Covers(.9f))
            {
                record.combined = combinedTravel.ToSteering(0);
                record.hasCombined = true;
            }
            if (combined == null && !settings.combinedAxis && gas != null) { record.throttle = gas; record.hasThrottle = true; }
            if (combined == null && service != null) { record.brake = service; record.hasBrake = true; }
            if (coupling != null) { record.clutch = coupling; record.hasClutch = true; }
            settings.SetCalibration(record);
            return true;
        }
        AxisCalibration combinedCalibration;
        AxisCalibrator combinedTravel;
        AutoPedal combinedAuto;
        bool combinedCalibrated;
        bool dirty = true;

        public PedalPreview(WheelSettings settings, WheelProfileSet profiles)
            : this(settings, profiles, axis => axis.ReadValue()) { }

        internal PedalPreview(WheelSettings settings, WheelProfileSet profiles, Func<AxisControl, float> sample)
        {
            this.sample = sample;
            this.settings = settings;
            this.profiles = profiles;
            InputSystem.onDeviceChange += DeviceChanged;
        }

        public void Dispose() => InputSystem.onDeviceChange -= DeviceChanged;

        void DeviceChanged(InputDevice changed, InputDeviceChange change)
        {
            if (changed is Joystick) dirty = true;
        }

        static AxisControl Resolve(InputDevice d, WheelAxisBinding binding) =>
            HidWheelDriverInput.Axis(d, binding);

        void Bind()
        {
            dirty = false;
            device = null;
            for (int pass = 0; pass < 2; pass++)
            foreach (var d in InputSystem.devices)
            {
                if (!(d is Joystick) || !d.added || !d.enabled) continue;
                var profile = string.IsNullOrEmpty(settings.profileOverride) ? null : profiles.ById(settings.profileOverride);
                if (profile == null)
                {
                    int vendor = 0, product = 0;
                    var caps = d.description.capabilities;
                    if (!string.IsNullOrEmpty(caps))
                    {
                        try
                        {
                            var hid = UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptor.FromJson(caps);
                            vendor = hid.vendorId;
                            product = hid.productId;
                        }
                        catch (ArgumentException) { } // Non-HID joystick: match by name.
                    }
                    profile = profiles.Find(vendor, product, d.description.product);
                }
                if (profile == null || (profile.id == "generic") != (pass == 1) || Resolve(d, profile.steer) == null) continue;
                device = d;
                steer = Resolve(d, profile.steer);
                bound = profile;
                wheelTravel.Reset();
                var saved = settings.CalibrationFor(profile.id);
                throttle = new Pedal(d, profile.throttle, saved?.hasThrottle == true ? saved.throttle : null);
                brake = new Pedal(d, profile.brake, saved?.hasBrake == true ? saved.brake : null);
                clutch = new Pedal(d, profile.clutch, saved?.hasClutch == true ? saved.clutch : null);
                var gasAxis = Resolve(d, profile.throttle);
                var combinedAxis = Resolve(d, profile.combined);
                combined = settings.Shared(profile, gasAxis, Resolve(d, profile.brake))
                    ? combinedAxis ?? gasAxis : null;
                combinedCalibration = WheelSettings.CombinedCalibration(profile, saved, combinedAxis != null, out combinedCalibrated);
                combinedTravel.Reset();
                combinedAuto = AutoPedal.Create(profile.combined?.expectedSpan ?? 1f);
                return;
            }
        }

        public void Read(out float? gas, out float? serviceBrake, out float? clutchPedal)
        {
            Steering = gas = serviceBrake = clutchPedal = null;
            if (!settings.enabled) return;
            if (dirty || (device != null && !device.added)) Bind();
            if (device == null || !device.enabled) return;
            float raw = sample(steer);
            wheelTravel.Observe(raw);
            var stored = settings.CalibrationFor(bound.id);
            var cal = stored?.hasSteer == true ? stored.steer : bound.steer.calibration;
            float signed = WheelAxisMath.Steer(raw, cal);
            Steering = .5f + .5f * Math.Sign(signed) * WheelAxisMath.PedalDeadZones(Math.Abs(signed), settings.centreDead, 0);
            float? Shape(float? value) => value.HasValue ? settings.Shape(value.Value) : (float?)null;
            clutchPedal = Shape(clutch.Read(sample));
            if (combined == null)
            {
                gas = Shape(throttle.Read(sample));
                serviceBrake = Shape(brake.Read(sample));
                return;
            }
            float rawCombined = sample(combined);
            if (!combinedTravel.HasSample) combinedTravel.MarkCentre(rawCombined);
            combinedTravel.Observe(rawCombined);
            if (combinedCalibrated)
            {
                WheelAxisMath.SplitCombined(rawCombined, combinedCalibration, out float t, out float b);
                gas = settings.Shape(settings.swapCombined ? b : t);
                serviceBrake = settings.Shape(settings.swapCombined ? t : b);
            }
            else
            {
                // ZC-25: shared axis not calibrated yet — plain pedal preview on this axis, brake 0.
                gas = Shape(combinedAuto.Value(rawCombined, combinedCalibration.deadZoneLow, combinedCalibration.deadZoneHigh));
                serviceBrake = 0f;
            }
        }
    }

    /// <summary>
    /// PC wheel bundle for the gameplay bridge (ADR 0263): the HID wheel input source, the force-feedback model and its
    /// output sink. The sink is <see cref="NullForceFeedbackSink"/> until a native backend exists (proposal in the ADR);
    /// <see cref="StepForceFeedback"/> runs in the fixed physics step with plain numbers from the vehicle model
    /// (Game.Controls does not reference the physics assembly). Allocation-free per step.
    /// </summary>
    public sealed class PcWheel : IDisposable
    {
        public readonly HidWheelDriverInput Input = new HidWheelDriverInput();
        public readonly ForceFeedbackModel ForceFeedback = new ForceFeedbackModel();
        public IForceFeedbackSink Sink = NullForceFeedbackSink.Instance;

        /// <summary>Loads player settings (PlayerPrefs) and the shipped profiles. Call from Awake, not a constructor.</summary>
        #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        DirectInputWheel native;
        InputDevice attempted;
#endif
        public void UpdateOutput(bool driving)
        {
            if (!driving || !Input.Connected || !Input.Enabled || !Input.Settings.forceFeedbackEnabled)
            {
                Stop();
                return;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (native != null && attempted != Input.Device) Stop();
            if (attempted == Input.Device || Sink != NullForceFeedbackSink.Instance || !Input.Settings.enableDeviceForce) return;
            attempted = Input.Device;
            HidWheelDriverInput.ReadIds(attempted, out int vid, out int pid);
            if (vid != 0x046d || (pid != 0xc24f && pid != 0xc260 && pid != 0xc262) || Input.Profile?.forceFeedback != true) return;
            var backend = new DirectInputWheel();
            try
            {
                if (backend.Open((pid << 16) | vid)) Sink = native = backend;
                else UnityEngine.Debug.LogWarning("Brak siły na kierownicy. Sprawdź sterownik i dostęp do urządzenia.");
            }
            catch (Exception ex) { UnityEngine.Debug.LogWarning("DirectInput: " + ex.Message); }
            finally { if (native == null) backend.Dispose(); }
#endif
        }

        public void Load()
        {
            Stop();
            Input.Settings = WheelSettings.Load();
            Input.Profiles = WheelProfiles.LoadDefault();
            ForceFeedback.Settings = Input.Settings.forceFeedback;
            Input.Rebind();
        }

        /// <summary>
        /// One fixed step of force feedback. <paramref name="driving"/> = the player is driving (not paused, no menu, no
        /// autopilot). Loads = normal load of the steered axle's left / right wheel end [N].
        /// </summary>
        public float StepForceFeedback(float dt, bool driving, float forwardSpeed, float aligningTorqueNm, float steeringRatio,
                                       float steeredLoadLeftN, float steeredLoadRightN, float lateral = 0,
                                       float texture = 0, float impulse = 0)
        {
            var inp = new ForceFeedbackInputs
            {
                Active = driving && Input.Enabled && Input.Connected && Input.Settings.forceFeedbackEnabled && Sink.Available,
                ForwardSpeed = forwardSpeed,
                AligningTorqueNm = aligningTorqueNm,
                SteeringRatio = steeringRatio,
                CabPerDeviceDeg = Input.CabPerDeviceDeg,
                DeviceRateDegS = Input.DeviceRateDegS,
                PastSoftLockDeg = Input.PastSoftLockDeg,
                SteeredLoadLeftN = steeredLoadLeftN,
                SteeredLoadRightN = steeredLoadRightN,
                LateralN = lateral, TextureN = texture, LateralImpulseNs = impulse,
            };
            return ForceFeedback.Step(dt, inp, Sink);
        }

        /// <summary>Removes every force now (pause, focus lost, menu, scene exit).</summary>
        public void Stop()
        {
            ForceFeedback.Reset();
            Sink.Stop();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            attempted = null;
            if (native != null)
            {
                native.Dispose();
                native = null;
                Sink = NullForceFeedbackSink.Instance;
            }
#endif
        }

        public void Dispose()
        {
            Stop();
            Input.Dispose();
        }
    }
}
