using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PhysicsRunner.Sim;

namespace PhysicsRunner
{
    /// <summary>
    /// Runs every scenario in tests/physics/scenarios, writes telemetry CSVs and a summary to
    /// artifacts/physics/&lt;timestamp&gt;/.
    /// Usage: dotnet run -c Release --project tools/physics-runner/Runner [-- options]
    ///   --only &lt;id|baseId&gt;   run one scenario (all variants when a base id is given)
    ///   --out &lt;dir&gt;          output folder
    ///   --scenarios &lt;dir&gt;    scenario folder (default tests/physics/scenarios)
    ///   --max-launch-gear &lt;n&gt;  override the TRAKT AMT start-gear limit for an A/B run
    ///   --no-multi           skip the multi-run checks (repeatability, dt / substep sweeps)
    ///   --update-golden      rewrite tests/golden/*.csv from this run (then review the diff!)
    ///   --bench              cost per step of the full 40 t combination (no CSV)
    ///   --input-feel [&lt;dir&gt;] [--feel &lt;json&gt;]  PC keyboard / pad steering chain in the loop (drive-feel-s24)
    ///   --touch-evidence [&lt;dir&gt;]  touch steering chain in the loop (ADR 0149)
    ///   --body-hz / --contact-hz &lt;Hz&gt;  positive contact frequency (ADR 0165 / 0228)
    ///   --body-zeta / --contact-zeta &lt;ratio&gt;  non-negative damping ratio
    ///   --no-coupling-contact / --elastic-landing  pre-0228 comparison flags
    ///   --robustness         M34: soak metrics, bit-determinism, dt 1/50..1/120 + substep tables, CPU step
    ///                        profile, cargo-CoG 5x5 grid, mass x surface matrix, seeded kerb fuzz -> robustness.md
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string only = null, outDir = null, scenDir = null;
            string inputFeelDir = null, touchEvidenceDir = null, feel = null;
            bool multi = true, updateGolden = false, bench = false, robustness = false;
            bool noCouplingContact = false, elasticLanding = false;
            double? bodyHz = null, bodyZeta = null, contactHz = null, contactZeta = null;
            int? maxLaunchGear = null;
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string option = args[i];
                    bool HasValue() => i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
                    string ReadValue()
                    {
                        if (!HasValue() || string.IsNullOrWhiteSpace(args[i + 1]))
                            throw new ArgumentException($"{option} requires a value.");
                        return args[++i];
                    }

                    double ReadContactValue(bool allowZero)
                    {
                        string value = ReadValue();
                        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
                            || !double.IsFinite(result) || result < 0 || (!allowZero && result == 0))
                        {
                            string range = allowZero ? "non-negative" : "positive";
                            throw new ArgumentException($"{option} requires a finite {range} number, got '{value}'.");
                        }
                        return result;
                    }

                    switch (option)
                    {
                        case "--only": only = ReadValue(); break;
                        case "--out": outDir = ReadValue(); break;
                        case "--scenarios": scenDir = ReadValue(); break;
                        case "--no-multi": multi = false; break;
                        case "--update-golden": updateGolden = true; break;
                        case "--bench": bench = true; break;
                        case "--robustness": robustness = true; break;
                        case "--max-launch-gear":
                            string value = ReadValue();
                            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int gear) || gear < 1)
                                throw new ArgumentException($"{option} requires a positive integer, got '{value}'.");
                            maxLaunchGear = gear;
                            break;
                        // ADR 0165: chassis-ground contact spring-damper sweep.
                        case "--body-hz": bodyHz = ReadContactValue(allowZero: false); break;
                        case "--body-zeta": bodyZeta = ReadContactValue(allowZero: true); break;
                        // ADR 0228: tractor-trailer body contact sweep and pre-0228 comparison.
                        case "--contact-hz": contactHz = ReadContactValue(allowZero: false); break;
                        case "--contact-zeta": contactZeta = ReadContactValue(allowZero: true); break;
                        case "--no-coupling-contact": noCouplingContact = true; break;
                        case "--elastic-landing": elasticLanding = true; break;
                        case "--input-feel":
                            inputFeelDir = HasValue() ? ReadValue() : Path.Combine("artifacts", "drive-feel-s24", "input");
                            break;
                        case "--touch-evidence":
                            touchEvidenceDir = HasValue() ? ReadValue() : Path.Combine("artifacts", "steer-r2", "evidence");
                            break;
                        case "--feel": feel = ReadValue(); break;
                        default: throw new ArgumentException($"Unknown argument '{option}'.");
                    }
                }
                if (feel != null && inputFeelDir == null)
                    throw new ArgumentException("--feel requires --input-feel.");
            }
            catch (ArgumentException error)
            {
                Console.Error.WriteLine(error.Message);
                return 2;
            }

            if (updateGolden)
            {
                var overrides = new (string Option, bool Active)[]
                {
                    ("--max-launch-gear", maxLaunchGear.HasValue),
                    ("--body-hz", bodyHz.HasValue),
                    ("--body-zeta", bodyZeta.HasValue),
                    ("--contact-hz", contactHz.HasValue),
                    ("--contact-zeta", contactZeta.HasValue),
                    ("--no-coupling-contact", noCouplingContact),
                    ("--elastic-landing", elasticLanding),
                };
                var active = overrides.Where(entry => entry.Active).Select(entry => entry.Option).ToArray();
                if (active.Length > 0)
                {
                    Console.Error.WriteLine($"Diagnostic model overrides cannot be used with --update-golden: {string.Join(", ", active)}.");
                    return 2;
                }
            }

            const string amtId = "amt12_od_class";
            if (maxLaunchGear.HasValue)
            {
                var gearbox = DefinitionSet.LoadDirectory(RepoPaths.DefinitionsDir).Gearboxes[amtId];
                if (maxLaunchGear.Value > gearbox.ForwardGearCount)
                {
                    Console.Error.WriteLine("--max-launch-gear must name a forward gear.");
                    return 2;
                }
            }
            if (bodyHz.HasValue) BodyGroundContact.DefaultHertz = bodyHz.Value;
            if (bodyZeta.HasValue) BodyGroundContact.DefaultDampingRatio = bodyZeta.Value;

            if (bodyHz.HasValue) BodyGroundContact.DefaultHertz = bodyHz.Value;
            if (bodyZeta.HasValue) BodyGroundContact.DefaultDampingRatio = bodyZeta.Value;

            DefinitionSet LoadRunDefinitions()
            {
                if (!noCouplingContact && !elasticLanding && !contactHz.HasValue && !contactZeta.HasValue && !maxLaunchGear.HasValue) return null;
                // ScenarioRunner uses a private set per run. Its shared reference definitions are read-only.
                var defs = DefinitionSet.LoadDirectory(RepoPaths.DefinitionsDir);
                if (maxLaunchGear.HasValue) defs.Gearboxes[amtId].maxLaunchGear = maxLaunchGear.Value;
                foreach (var d in defs.Vehicles.Values)
                {
                    if (contactHz.HasValue) d.fifthWheel.contactFrequencyHz = contactHz.Value;
                    if (contactZeta.HasValue) d.fifthWheel.contactDampingRatio = contactZeta.Value;
                    if (noCouplingContact)
                        foreach (var box in d.bodyBoxes) box.coupling = false;
                    if (elasticLanding)
                        foreach (var axle in d.axles) axle.suspension.bumpStopHysteresis = 0;
                }
                if (elasticLanding)
                {
                    foreach (var d in defs.Trailers.Values)
                        foreach (var axle in d.axles) axle.suspension.bumpStopHysteresis = 0;
                }
                return defs;
            }
            if (bench) { Bench(LoadRunDefinitions()); return 0; }
            if (robustness)
            {
                outDir ??= Path.Combine(RepoPaths.ArtifactsDir, "physics", DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-robustness");
                Directory.CreateDirectory(outDir);
                var report = Robustness.RunAll();
                File.WriteAllText(Path.Combine(outDir, "robustness.md"), report);
                Console.WriteLine(report);
                Console.WriteLine($"written {Path.Combine(outDir, "robustness.md")}");
                return 0;
            }
            if (inputFeelDir != null)
                return PcInputEvidence.WriteAll(Path.GetFullPath(inputFeelDir, RepoPaths.Root), feel == null ? null : Path.GetFullPath(feel));
            if (touchEvidenceDir != null)
                return TouchEvidence.WriteAll(Path.GetFullPath(touchEvidenceDir, RepoPaths.Root));

            scenDir ??= RepoPaths.ScenariosDir;
            List<Scenario> scenarios;
            try
            {
                scenarios = Scenario.LoadAll(scenDir);
            }
            catch (FormatException error)
            {
                Console.Error.WriteLine(error.Message);
                return 2;
            }
            if (only != null)
                scenarios = scenarios.Where(sc => sc.id == only || sc.baseId == only).ToList();
            if (scenarios.Count == 0)
            {
                Console.Error.WriteLine(only == null
                    ? $"No scenarios found in '{scenDir}'."
                    : $"No scenarios match --only '{only}' in '{scenDir}'.");
                return 2;
            }

            if (updateGolden && scenarios.Any(sc => sc.diagnosticOnly))
            {
                Console.Error.WriteLine("--update-golden cannot be used with diagnosticOnly scenarios.");
                return 2;
            }

            string commit = GitSha();
            outDir ??= Path.Combine(RepoPaths.ArtifactsDir, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            outDir = Path.GetFullPath(outDir, RepoPaths.Root);
            Directory.CreateDirectory(outDir);
            Console.WriteLine($"physics-runner  commit={commit}  out={outDir}");

            var md = new StringBuilder();
            md.AppendLine($"# Physics validation run {DateTime.Now:yyyy-MM-dd HH:mm}  (commit {commit})");
            md.AppendLine();
            if (maxLaunchGear.HasValue)
            {
                md.AppendLine($"Diagnostic override: {amtId}.maxLaunchGear = {maxLaunchGear.Value}");
                md.AppendLine();
            }
            md.AppendLine("| scenario | metric | value | min | max | status | source |");
            md.AppendLine("|---|---|---|---|---|---|---|");
            var timings = new StringBuilder();
            int failed = 0, run = 0, checks = 0, diagnostics = 0, diagnosticFailures = 0;
            foreach (var sc in scenarios)
            {
                var sw = Stopwatch.StartNew();
                var r = ScenarioRunner.Run(sc, new RunOptions { CsvPath = Path.Combine(outDir, sc.id + ".csv"), Commit = commit },
                    LoadRunDefinitions());
                sw.Stop();
                timings.AppendLine($"| {sc.id} | {r.StepsExecuted} | {r.MeanStepMicros:G10} |");
                if (sc.diagnosticOnly)
                {
                    diagnostics++;
                    if (r.NanDetected) diagnosticFailures++;
                    string status = r.NanDetected ? "DIAGNOSTIC FAILED (NaN detected)" : "DIAGNOSTIC (telemetry only)";
                    Console.WriteLine($"[{status}] {sc.id}  ({sw.Elapsed.TotalSeconds:F1}s wall)");
                    md.AppendLine($"| {sc.id} | — | — | — | — | {status} | — |");
                    continue;
                }

                run++;
                Console.WriteLine($"[{(r.Passed ? "PASS" : "FAIL")}] {sc.id}  ({sw.Elapsed.TotalSeconds:F1}s wall)");
                foreach (var c in r.Checks)
                {
                    checks++;
                    Console.WriteLine("    " + c);
                    md.AppendLine($"| {sc.id} | {c.Spec.metric}{(c.Spec.arg != 0 ? "(" + c.Spec.arg + ")" : "")}{(c.Spec.from != 0 || c.Spec.to != 0 ? $" [{c.Spec.from}..{(c.Spec.to > 0 ? c.Spec.to.ToString() : "end")} s]" : "")} | {c.Value:G4} | {Fmt(c.Spec.min)} | {Fmt(c.Spec.max)} | {(c.Passed ? "PASS" : "**FAIL**")} | {c.Spec.status}: {c.Spec.source} |");
                }
                if (!r.Passed) failed++;
                if (updateGolden && Golden.Ids.Contains(sc.id))
                {
                    try
                    {
                        Golden.Write(sc.id, Path.Combine(outDir, sc.id + ".csv"));
                    }
                    catch (InvalidDataException ex)
                    {
                        Console.Error.WriteLine($"Cannot update golden for {sc.id}: {ex.Message}");
                        return 1;
                    }
                    Console.WriteLine($"    golden updated: tests/golden/{sc.id}.csv");
                }
            }

            md.AppendLine();
            md.AppendLine("## Scenario step timing");
            md.AppendLine();
            md.AppendLine("| scenario | executed steps | mean us per step |");
            md.AppendLine("|---|---|---|");
            md.Append(timings);

            if (run > 0 && only == null && multi && scenDir == RepoPaths.ScenariosDir && !maxLaunchGear.HasValue)
            {
                md.AppendLine();
                md.AppendLine("## Multi-run checks");
                var rep = Suites.Repeatability("launch_0_80_flat", new[] { 0.0, 37.0, 113.0 },
                    i => Path.Combine(outDir, $"repeatability_run{i + 1}.csv"));
                foreach (var s in rep) { Console.WriteLine("  repeatability " + s); md.AppendLine($"- repeatability {s}"); }
                var sweeps = new List<Suites.SpreadResult>
                {
                    Suites.DtSweep("launch_0_80_flat", "time_to_kmh", 80, new[] { 1 / 50.0, 1 / 60.0, 1 / 100.0, 1 / 120.0 }),
                    Suites.DtSweep("brake_80_0_dry", "stop_distance_m", 0, new[] { 1 / 50.0, 1 / 60.0, 1 / 100.0, 1 / 120.0 }),
                    Suites.DtSweep("circle_r25_20kmh", "lat_accel_ms2", 0, new[] { 1 / 50.0, 1 / 60.0, 1 / 100.0, 1 / 120.0 }),
                    Suites.DtSweep("brake_80_0_dry_abs_comb@laden40", "stop_distance_m", 0, new[] { 1 / 50.0, 1 / 60.0, 1 / 100.0, 1 / 120.0 }),
                    Suites.DtSweep("lane_change_80@laden40", "max_articulation_deg", 0, new[] { 1 / 50.0, 1 / 60.0, 1 / 100.0, 1 / 120.0 }),
                    Suites.DtSweep("launch_flat_comb@laden40", "time_to_kmh", 60, new[] { 1 / 50.0, 1 / 60.0, 1 / 100.0, 1 / 120.0 }),
                    Suites.SubstepSweep("brake_80_0_dry", "stop_distance_m", 0, new[] { 2, 4, 8 }),
                    Suites.SubstepSweep("brake_80_0_dry_abs_comb@laden40", "stop_distance_m", 0, new[] { 2, 4, 8 }),
                };
                foreach (var s in sweeps) { Console.WriteLine("  " + s); md.AppendLine($"- {s}"); }
                var b = Bench(LoadRunDefinitions());
                md.AppendLine($"- cost: {b}");
            }

            string summary = run == 0 ? "No scenario validation performed." :
                failed == 0 ? $"ALL {run} SCENARIOS PASSED ({checks} checks)" : $"{failed} OF {run} SCENARIO(S) FAILED";
            if (diagnostics > 0)
                summary += Environment.NewLine + $"Diagnostic runs: {diagnostics} ({diagnosticFailures} failed).";

            md.AppendLine().AppendLine(summary);
            File.WriteAllText(Path.Combine(outDir, "summary.md"), md.ToString());
            Console.WriteLine(summary);
            return failed == 0 && diagnosticFailures == 0 ? 0 : 1;
        }

        /// <summary>Mean / p99 cost of one fixed step (models + constraint + integration), full 40 t combination, Release.</summary>
        static string Bench(DefinitionSet defs = null)
        {
            var sc = Suites.Find("lane_change_80@laden40");
            var s = ScenarioRunner.Setup(sc, new RunOptions(), defs);
            var driver = ScenarioRunner.CreateDriver(sc, s, out _);
            int n = 30000;
            var times = new double[n];
            double t = 0;
            var sw = new Stopwatch();
            for (int i = 0; i < n + 2000; i++)
            {
                var inp = driver.Update(t, 0.01, s);
                sw.Restart();
                s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, inp, s.Ground);
                ScenarioRunner.StepBodies(s, 0.01);
                sw.Stop();
                if (i >= 2000) times[i - 2000] = sw.ElapsedTicks * 1e6 / Stopwatch.Frequency;
                t += 0.01;
            }
            Array.Sort(times);
            string r = $"full 40 t combination (10 wheel ends x 15 rays, 4 substeps, fifth wheel 8 it.), desktop Release: mean {times.Average():F1} us/step, p50 {times[n / 2]:F1}, p99 {times[(int)(n * 0.99)]:F1}, max {times[n - 1]:F1} us";
            Console.WriteLine("  bench " + r);
            return r;
        }

        static string Fmt(double? v) => v.HasValue ? v.Value.ToString("G4") : "";

        static string GitSha()
        {
            try
            {
                var psi = new ProcessStartInfo("git", "rev-parse --short HEAD")
                {
                    RedirectStandardOutput = true, UseShellExecute = false, WorkingDirectory = RepoPaths.Root,
                };
                using var p = Process.Start(psi);
                string s = p!.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit();
                return string.IsNullOrEmpty(s) ? "unknown" : s;
            }
            catch { return "unknown"; }
        }
    }
}
