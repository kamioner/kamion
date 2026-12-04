using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace PhysicsRunner.Sim
{
    /// <summary>
    /// Validation scenario (tests/physics/scenarios/*.json). A scenario with "variants" expands into one run per
    /// vehicle configuration (solo / empty / laden40 / cargo24), with id "&lt;id&gt;@&lt;variant&gt;"; checks may be
    /// restricted to a variant.
    /// </summary>
    public sealed class Scenario
    {
        internal const double EventTimeTolerance = 1e-9;

        public int schemaVersion = 1;
        public string id = "";
        public string description = "";
        /// <summary>docs/04 section 6 item number(s) this scenario covers.</summary>
        public string spec = "";
        public string vehicle = "tractor_4x2_generic";
        /// <summary>Vehicle configuration: "solo", "empty", "laden40", "cargo24".</summary>
        public string combination = "solo";
        public string[] variants = Array.Empty<string>();
        public string trailer = "curtainsider_tridem_13_6";
        public CargoSpec cargo = new CargoSpec();
        public GroundSpec ground = new GroundSpec();
        public InitialSpec initial = new InitialSpec();
        public OverrideSpec overrides = new OverrideSpec();
        /// <summary>Body footprint for the swept-path metrics (swept_*_radius_m, ADR 0280).</summary>
        public EnvelopeSpec envelope = new EnvelopeSpec();
        public double duration = 10;
        public double dt = 0.01;
        public int substeps = 4;
        /// <summary>Store every n-th sample for metrics (long soak runs).</summary>
        public int sampleEvery = 1;
        /// <summary>"none" or "wheel_lift": end the run 0.3 s after the first wheel leaves the ground.</summary>
        public string endCondition = "none";
        public DriverSpec driver = new DriverSpec();
        /// <summary>Events in nondecreasing time order, with ties applied in array order.</summary>
        public EventSpec[] events = Array.Empty<EventSpec>();
        public CheckSpec[] checks = Array.Empty<CheckSpec>();
        /// <summary>Collect telemetry without validation. Requires an empty checks list.</summary>
        public bool diagnosticOnly;
        /// <summary>Only for tests/physics/scenarios_expected_fail/: why this scenario is a known failure.</summary>
        public string expectedFailReason = "";
        /// <summary>Only for tests/physics/scenarios_expected_fail/: metrics that are expected to FAIL
        /// (ExpectedFailureTests asserts exactly these fail and all other checks pass).</summary>
        public string[] expectedFailMetrics = Array.Empty<string>();
        /// <summary>Set on expanded variants.</summary>
        public string variant = "";
        public string baseId = "";

        public static Scenario Load(string path)
        {
            var s = JsonSerializer.Deserialize<Scenario>(File.ReadAllText(path), DefinitionSet.Json);
            if (s == null) throw new FormatException(path);
            if (s.schemaVersion != 1) throw new FormatException($"{path}: unsupported schemaVersion");
            s.ValidateEvents(path);
            s.ValidateCheckCoverage(path);
            return s;
        }

        void ValidateCheckCoverage(string path)
        {
            string context = $"{path}: scenario '{id}'";
            if (checks == null || checks.Any(check => check == null))
                throw new FormatException($"{context}: checks must be an array of check objects.");
            if (diagnosticOnly)
            {
                if (checks.Length != 0)
                    throw new FormatException($"{context}: diagnosticOnly requires an empty checks list.");
                return;
            }

            var runVariants = variants.Length == 0 ? new[] { combination } : variants;
            foreach (var check in checks)
                if (!string.IsNullOrEmpty(check.variant) && !runVariants.Contains(check.variant, StringComparer.Ordinal))
                    throw new FormatException($"{context}: check '{check.metric}' targets unknown variant '{check.variant}'. Expected one of: {string.Join(", ", runVariants)}.");
            foreach (var runVariant in runVariants)
                if (!checks.Any(check => check.AppliesTo(runVariant)))
                    throw new FormatException($"{context}: no checks apply to variant '{runVariant}'. Add a check or declare diagnosticOnly for telemetry.");
        }

        void ValidateEvents(string path)
        {
            string source = $"{path}: scenario '{id}'";
            if (events == null) throw new FormatException($"{source}: events must be an array");
            if (events.Length == 0) return;

            double steps = Math.Round(duration / dt);
            if (!double.IsFinite(duration) || duration <= 0 || !double.IsFinite(dt) || dt <= 0
                || steps < 1 || steps > int.MaxValue)
                throw new FormatException($"{source}: events require a positive duration and dt with a runnable step count");

            double lastStepTime = (steps - 1) * dt;
            double previousTime = 0;
            for (int i = 0; i < events.Length; i++)
            {
                string entry = $"{source}: events[{i}]";
                EventSpec e = events[i];
                if (e == null) throw new FormatException($"{entry} must be an object");
                if (!double.IsFinite(e.t) || e.t < 0 || e.t >= duration || e.t > lastStepTime + EventTimeTolerance)
                    throw new FormatException(FormattableString.Invariant(
                        $"{entry} ('{e.type}'): t={e.t:G} must be in [0, {duration:G}) s and reachable by the last step at {lastStepTime:G} s"));
                if (e.t < previousTime)
                    throw new FormatException(FormattableString.Invariant(
                        $"{entry} ('{e.type}'): t={e.t:G} s precedes events[{i - 1}] at {previousTime:G} s; times must be nondecreasing"));
                previousTime = e.t;
            }
        }

        /// <summary>Loads scenarios, expands variants and checks that run IDs name distinct CSVs on Windows.</summary>
        public static List<Scenario> LoadAll(string dir)
        {
            var list = new List<Scenario>();
            var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var files = Directory.GetFiles(dir, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files)
            {
                var s = Load(f);
                s.baseId = s.id;
                if (s.variants.Length == 0)
                {
                    s.variant = s.combination;
                    Add(s, $"'{f}' (id)");
                    continue;
                }
                for (int i = 0; i < s.variants.Length; i++)
                {
                    var v = s.variants[i];
                    var c = Load(f);
                    c.baseId = c.id;
                    c.id = c.id + "@" + v;
                    c.combination = v;
                    c.variant = v;
                    Add(c, $"'{f}' (variants[{i}])");
                }
            }
            return list;

            void Add(Scenario scenario, string source)
            {
                if (sources.TryGetValue(scenario.id, out var first))
                    throw new FormatException($"Duplicate run ID '{scenario.id}': {first} and {source}.");
                sources.Add(scenario.id, source);
                list.Add(scenario);
            }
        }

        public bool HasTrailer => combination != "solo";
    }

    public sealed class CargoSpec
    {
        /// <summary>Overrides the preset cargo mass when > 0.</summary>
        public double massKg;
        public double cogHeight;
        public double? cogZ;
        public double cogX;
    }

    public sealed class OverrideSpec
    {
        public bool? absEnabled;
        public bool? trailerAbsEnabled;
        public bool enduranceBrakes = true;
        /// <summary>false = AMT parking-brake drive-away interlock off (tests that the brakes alone hold).</summary>
        public bool parkingInterlock = true;
        /// <summary>false = EBS fault: no load-sensing (pneumatic back-up pressure on every axle).</summary>
        public bool loadSensing = true;
        /// <summary>Initial pressure of all reservoirs [bar] (default: charged to cut-out).</summary>
        public double? initialAirBar;
        /// <summary>false = start with the trailer standing on its landing gear, uncoupled.</summary>
        public bool coupled = true;
        /// <summary>
        /// false = run without the chassis-to-ground colliders (ADR 0158). Only for a scenario whose checks were authored
        /// without them and where a collider strike is a known open decision (kerb_step_27cm: bumper corner hits the road).
        /// </summary>
        public bool bodyContact = true;
        /// <summary>Uncoupled start: kingpin distance behind the open fifth-wheel jaw [m].</summary>
        public double trailerGap = 2.0;
        /// <summary>Uncoupled start: lateral offset of the kingpin from the tractor centre line [m, + = right] (R5 hand-coupling).</summary>
        public double trailerOffset;
        /// <summary>Initial articulation (trailer yaw relative to tractor) [deg].</summary>
        public double articulationDeg;

        // ---- geometry what-if (ADR 0280): applied to a fresh in-memory copy of the production definitions; no
        // definition file is changed. Absolute values, so a scenario stays valid once the data adopts them.
        /// <summary>Trailer axle positions in the kingpin frame [m, z &lt; 0], one per axle (null = definition).
        /// The axle-group mass element ("tridem_axles_wheels_brakes") moves with the mean axle position.</summary>
        public double[] trailerAxlePositionsZ;
        /// <summary>Tractor fifth-wheel (kingpin lock point) z in the tractor frame [m, + = ahead of the rear axle] (null = definition).</summary>
        public double? fifthWheelZ;

        public bool HasGeometry => trailerAxlePositionsZ != null || fifthWheelZ.HasValue;
    }

    /// <summary>
    /// Plan-view body footprint (rectangles) used by the swept-path metrics (ADR 0280). Tractor frame: origin = rear
    /// axle, +z forward; trailer frame: origin = below the kingpin, +z forward. Defaults = art-source/truck/dims.json
    /// (front_overhang 1.45 + wheelbase 3.70, rear_overhang 0.80, cab_width 2.49; trailer +1.60 / -12.00, 2.55 wide).
    /// Mirrors are not part of the footprint (dims.json mirror_head_outer_m is outside the 2.55 m width rule too).
    /// </summary>
    public sealed class EnvelopeSpec
    {
        public double tractorFrontZ = 5.15, tractorRearZ = -0.80, tractorHalfWidth = 1.245;
        public double trailerFrontZ = 1.60, trailerRearZ = -12.00, trailerHalfWidth = 1.275;
    }

    public sealed class GroundSpec
    {
        public double gradePercent;
        /// <summary>Grade along world +X, transverse to a vehicle facing +Z [%].</summary>
        public double crossGradePercent;
        public string surface = "dry_asphalt";
        /// <summary>Optional surface for the plane at world X &gt;= 0 (right when heading along +Z).</summary>
        public string positiveXSurface;
        public BoxSpec[] boxes = Array.Empty<BoxSpec>();
    }

    public sealed class BoxSpec
    {
        public double minX, maxX, minZ, maxZ, height;
        public string surface = "dry_asphalt";
    }

    public sealed class InitialSpec
    {
        public double speedKmh;
        /// <summary>Initial gear when moving (0 = auto). Ignored when speed is 0.</summary>
        public int gear;
        public double headingDeg;
        public double x, z;
        public bool parkingBrake;
        /// <summary>Lifts the whole (equilibrium-placed) vehicle by this height before t = 0, so it starts in free fall [m] (ADR 0158).</summary>
        public double dropHeight;
    }

    public sealed class DriverSpec
    {
        /// <summary>"timeline", "circle", "speedhold", "lanechange" or "soak" (repeating drive cycle).</summary>
        public string type = "timeline";
        /// <summary>Timeline driver inputs, or an optional timeline that takes over speedhold at its first key.</summary>
        public KeySpec[] keys = Array.Empty<KeySpec>();
        public double targetKmh;
        public double radius;
        /// <summary>+1 = turn right (clockwise seen from above), -1 = left.</summary>
        public int direction = 1;
        public double steer;
        public string selector = "D";
        public int retarderLever;
        /// <summary>circle: speed ramp [km/h per s] starting at rampStart [s] (rollover threshold search).</summary>
        public double rampKmhPerS;
        public double rampStart;
        /// <summary>Time of the brake command [s]. For straightrun, coast until this time and then start the pilot's brake phase.</summary>
        public double brakeAt = -1;
        public double brakeLevel = 1;
        public bool holdSteerOnBrake;
        /// <summary>lanechange: pure-pursuit look-ahead [s of travel] (longer = smoother, less driver-induced weave).</summary>
        public double lookaheadGain = 1.6;
        /// <summary>lanechange: start distance [m], transition length [m], offset [m], double lane change, hold length [m].</summary>
        public double startDistance = 30;
        public double length = 25;
        public double offset = 3.5;
        public bool doubleChange;
        public double holdLength = 20;
        /// <summary>speedhold: use only the endurance brakes (no service brake) when above target.</summary>
        public bool enduranceOnly;
        /// <summary>speedhold: brake pumping (on/off cycles) instead of continuous braking [s period, 0 = off].</summary>
        public double pumpPeriod;
        /// <summary>soak: cycle period [s].</summary>
        public double cyclePeriod = 90;
        /// <summary>path: [x, z, vKmh] per point (sim frame), followed by the steer-axle centre (Stanley gain).</summary>
        public double[][] path;
        public double stanleyGain = 1.5;
        // ---- fuzz: seeded pseudo-random driver input sequences (property-based invariants) ----
        /// <summary>fuzz: PRNG seed (repeatable).</summary>
        public long seed = 1;
        /// <summary>fuzz: min/max duration of one held input set [s].</summary>
        public double holdMinS = 0.4, holdMaxS = 2.0;
        /// <summary>fuzz: route the steering through the game's touch chain (TouchSteeringWheel -> SteeringColumn) with random drag gestures.</summary>
        public bool touchChain;

        // ---- touch: the game's touch steering chain (TouchSteeringWheel drag -> SteeringColumn) driven by a finger (ADR 0149).
        /// <summary>touch: "replay" (fingerKeys) or "human" (delayed preview lane keeper moving the thumb, lane change per startDistance/length/offset).</summary>
        public string touchMode = "human";
        /// <summary>touch replay: [t s, finger x mm (right +), held 0/1] keys, linear between keys.</summary>
        public double[][] fingerKeys;
        /// <summary>touch human: perception-action delay [s] (human ~0.2-0.3 s).</summary>
        public double humanDelayS = 0.25;
        /// <summary>touch human: neuromuscular lag of the thumb [s].</summary>
        public double neuroTauS = 0.1;
        /// <summary>touch human: preview time [s] (aim point = v x preview ahead).</summary>
        public double previewS = 1.0;
        /// <summary>touch human: thumb travel per metre of previewed lateral error [mm/m].</summary>
        public double fingerGainMmPerM = 2.0;
        /// <summary>touch: override of SteeringFeel.dragLatAccelMatchKmh (-1 = shipped steering_feel.json, 0 = ADR 0135 curve).</summary>
        public double touchLatAccelMatchKmh = -1;
        /// <summary>touch: override of SteeringFeel.dragLatAccelCapAboveMatch (-1 = shipped, 0 = off (ADR 0149 r2), 1 = on).</summary>
        public int touchCapAbove = -1;
    }

    public sealed class KeySpec
    {
        public double t;
        public double throttle;
        public double brake;
        public double steer;
        public bool parkingBrake;
        public string selector = "D";
        public int retarderLever;
        public bool manual;
        public bool shiftUp, shiftDown;
    }

    public sealed class EventSpec
    {
        public double t;
        /// <summary>"couple_arm", "uncouple", "landing_gear_up", "landing_gear_down", "leak".</summary>
        public string type = "";
        /// <summary>leak: reservoir index (0 supply, 1 front, 2 rear, 3 park/trailer, 4 trailer reservoir).</summary>
        public int circuit;
        public double lpm;
    }

    public sealed class CheckSpec
    {
        public string metric = "";
        /// <summary>Optional metric argument (e.g. target speed for time_to_kmh).</summary>
        public double arg;
        public double from;
        public double to;
        public double? min;
        public double? max;
        /// <summary>Restricts the check to one variant ("" = all).</summary>
        public string variant = "";
        /// <summary>Source of the expected value / tolerance, or WORKING_VALUE rationale.</summary>
        public string source = "";
        /// <summary>SOURCED / DERIVED / WORKING_VALUE.</summary>
        public string status = "WORKING_VALUE";

        internal bool AppliesTo(string runVariant) => string.IsNullOrEmpty(variant) || variant == runVariant;
    }
}
