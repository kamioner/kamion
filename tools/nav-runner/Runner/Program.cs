// nav-runner console: graph quality, golden routes, timing and GC checks.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Game.Core.Navigation;
using NavRunner.Sim;
using UnityEngine;

namespace NavRunner
{
    public static class Program
    {
        const string DefaultRegion = "bialystok-industrial-c";
        const string DefaultGoldenFile = "tools/nav-runner/Golden/golden_routes.json";

        sealed record Maneuver(string Type, float TurnDeg, int Exit, float AtM, string Street);

        public static int Main(string[] args)
        {
            // Re-record only after a graph regeneration. Review the diff before committing.
            if (args.Length > 0 && args[0] == "--write-golden")
            {
                if (args.Length > 2 || (args.Length == 2 && args[1].StartsWith("--", StringComparison.Ordinal)))
                {
                    Console.Error.WriteLine("Usage: nav-runner --write-golden [golden.json]");
                    return 1;
                }
                var graph = RouteGraph.Load(DefaultRegion);
                if (graph == null) { Console.WriteLine("FAIL: region graph not loaded"); return 1; }
                return GoldenWriter.Write(graph, args.Length > 1 ? args[1] : DefaultGoldenFile, DefaultRegion);
            }

            string goldenFile = null, reportFile = null, graphFile = null, graphRegion = null;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                bool hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
                if (arg == "--report" && reportFile == null && hasValue)
                    reportFile = args[++i];
                else if (arg == "--krtg" && graphFile == null && hasValue)
                    graphFile = args[++i];
                else if (arg == "--krtg-region" && graphRegion == null && hasValue)
                    graphRegion = args[++i];
                else if (!arg.StartsWith("--", StringComparison.Ordinal) && goldenFile == null)
                    goldenFile = arg;
                else
                {
                    Console.Error.WriteLine("Usage: nav-runner [golden.json] [--krtg graph.bytes [--krtg-region region]] [--report report.json]");
                    return 1;
                }
            }
            goldenFile ??= DefaultGoldenFile;

            try
            {
                var (region, regionSource, graphInput) = IdentifyGraph(graphFile, graphRegion);
                return Run(goldenFile, graphFile, reportFile, region, regionSource, graphInput);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
            {
                Console.Error.WriteLine("FAIL: " + ex.Message);
                return 1;
            }
        }

        static (string Region, string Source, string Input) IdentifyGraph(string graphFile, string graphRegion)
        {
            if (graphFile == null)
            {
                if (graphRegion != null)
                    throw new ArgumentException("--krtg-region requires --krtg.");
                return (DefaultRegion, "resource", RouteGraph.ResourceFolder + DefaultRegion + RouteGraph.ResourceSuffix);
            }

            if (graphRegion != null && (string.IsNullOrWhiteSpace(graphRegion) || graphRegion != graphRegion.Trim()))
                throw new ArgumentException("--krtg-region requires a non-empty region ID without surrounding whitespace.");

            string name = Path.GetFileName(graphFile);
            string suffix = RouteGraph.ResourceSuffix + ".bytes";
            if (name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal))
            {
                string region = name[..^suffix.Length];
                if (graphRegion != null && graphRegion != region)
                    throw new ArgumentException($"--krtg-region '{graphRegion}' conflicts with region '{region}' in KRTG filename '{name}'.");
                return (region, "filename", graphFile);
            }
            if (graphRegion == null)
                throw new ArgumentException($"Cannot determine region from KRTG filename '{name}'. Supply --krtg-region or use '<region>{suffix}'.");
            return (graphRegion, "argument", graphFile);
        }

        static int Run(string goldenFile, string graphFile, string reportFile, string region, string regionSource, string graphInput)
        {
            // Hash the same bytes that the planner uses, including when a frozen graph is supplied.
            byte[] graphBytes = graphFile == null
                ? Resources.Load<TextAsset>(graphInput)?.bytes
                : File.ReadAllBytes(graphFile);
            if (graphBytes == null) { Console.WriteLine("FAIL: region graph not loaded"); return 1; }
            var g = RouteGraph.Parse(graphBytes);
            Console.WriteLine($"region {region} ({regionSource}: {graphInput}): v{g.Version}, {g.NodeCount} nodes, {g.EdgeCount} edges, {g.RestrFrom.Length} restrictions");

            Console.WriteLine("--- graph quality report ---");
            var graphQuality = GraphReport.Scan(g);
            Console.Write(graphQuality.ToText(g));

            Console.WriteLine("--- golden routes (dump for review) ---");
            RoutePlanner planner = null;
            RoutePath p = null;
            (Vector2 From, Vector2 To)? timingProbe = region == DefaultRegion
                ? (new Vector2(-1.7f, -897.8f), new Vector2(-172f, -298f))
                : null;
            var routes = new List<object>();
            string goldenSha256 = null, goldenRegion = null, goldenError = null;
            int checkedRoutes = 0, failed = 0;
            try
            {
                byte[] goldenBytes = File.ReadAllBytes(goldenFile);
                goldenSha256 = Sha256(goldenBytes);
                using var goldenReader = new StreamReader(new MemoryStream(goldenBytes));
                using var doc = JsonDocument.Parse(goldenReader.ReadToEnd());
                if (!doc.RootElement.TryGetProperty("routes", out var goldenRoutes) ||
                    goldenRoutes.ValueKind != JsonValueKind.Array)
                    throw new FormatException("Golden file must contain a 'routes' array.");
                if (goldenRoutes.GetArrayLength() == 0)
                    throw new FormatException("Golden file 'routes' array must contain at least one route.");

                if (doc.RootElement.TryGetProperty("region", out var regionValue) &&
                    regionValue.ValueKind == JsonValueKind.String)
                    goldenRegion = regionValue.GetString();
                GoldenRegion.RequireMatch(goldenRegion, region);

                ValidateRouteIds(goldenRoutes);
                double lenTol = doc.RootElement.GetProperty("lengthTolM").GetDouble();
                double turnTol = doc.RootElement.GetProperty("turnTolDeg").GetDouble();
                double? positionTol = doc.RootElement.TryGetProperty("maneuverPositionTolM", out var tolerance)
                    ? ReadMeters(tolerance, "maneuverPositionTolM")
                    : null;
                if (positionTol == null)
                    Console.WriteLine("Legacy golden file: maneuver positions unchecked (no maneuverPositionTolM).");
                planner = new RoutePlanner(g);
                p = RoutePath.For(g);
                foreach (var r in goldenRoutes.EnumerateArray())
                {
                    var from = r.GetProperty("from");
                    var to = r.GetProperty("to");
                    var a = new Vector2(from[0].GetSingle(), from[1].GetSingle());
                    var b = new Vector2(to[0].GetSingle(), to[1].GetSingle());
                    string id = r.GetProperty("id").GetString();
                    string label = r.GetProperty("label").GetString();
                    if (!r.TryGetProperty("costS", out var cost) || cost.ValueKind != JsonValueKind.Number ||
                        !cost.TryGetDouble(out double expectedCostSeconds) ||
                        !double.IsFinite(expectedCostSeconds) || expectedCostSeconds < 0)
                        throw new FormatException($"{id}: 'costS' must be a finite, non-negative number of seconds.");

                    var st = planner.Plan(a, float.NaN, b, p);
                    if (st != PlanStatus.Ok)
                    {
                        Console.WriteLine($"{id} {label}: PLAN {st}");
                        routes.Add(new { id, label, planStatus = st.ToString(), matches = false });
                        failed++;
                        continue;
                    }

                    checkedRoutes++;
                    timingProbe ??= (a, b);
                    double expectedLengthM = r.GetProperty("lengthM").GetDouble();
                    var expectedManeuvers = r.GetProperty("maneuvers");
                    bool lengthMatches = Math.Abs(p.Length - expectedLengthM) <= lenTol;
                    bool costMatches = GoldenCost.Matches(expectedCostSeconds, p.CostSeconds);
                    if (!costMatches)
                        Console.WriteLine($"{id}: COST-MISMATCH, expected {expectedCostSeconds:G} s, actual {p.CostSeconds:G} s, tolerance {GoldenCost.ToleranceSeconds:G} s");
                    int expectedCount = expectedManeuvers.GetArrayLength();
                    bool maneuversMatch = p.ManCount == expectedCount;
                    var maneuvers = new Maneuver[p.ManCount];
                    var turnMismatchIndices = new List<int>();
                    var positionMismatchIndices = new List<int>();
                    for (int k = 0; k < p.ManCount; k++)
                    {
                        var m = new Maneuver(p.ManType[k].ToString(), p.ManTurn[k], p.ManExit[k],
                            p.S[p.ManPoint[k]], g.Names[p.ManName[k]]);
                        maneuvers[k] = m;
                        if (k >= expectedCount) continue;

                        var expected = expectedManeuvers[k];
                        if (m.Type != expected.GetProperty("type").GetString() ||
                            m.Exit != expected.GetProperty("exit").GetInt32() ||
                            m.Street != expected.GetProperty("street").GetString())
                            maneuversMatch = false;
                        double expectedTurn = expected.GetProperty("turnDeg").GetDouble();
                        if (!GoldenTurn.Matches(expectedTurn, m.TurnDeg, turnTol))
                        {
                            turnMismatchIndices.Add(k);
                            maneuversMatch = false;
                            Console.WriteLine($"{id} man[{k}]: TURN-MISMATCH, expected {expectedTurn:G}°, actual {m.TurnDeg:G}°, tolerance {turnTol:G}°");
                        }
                    }

                    for (int k = 0; k < expectedCount; k++)
                    {
                        bool hasPosition = expectedManeuvers[k].TryGetProperty("atM", out var position);
                        if (positionTol == null)
                        {
                            if (hasPosition)
                                throw new FormatException($"{id} man[{k}]: atM requires maneuverPositionTolM.");
                            continue;
                        }
                        if (!hasPosition)
                            throw new FormatException($"{id} man[{k}]: missing atM.");
                        double expectedPosition = ReadMeters(position, $"{id} man[{k}] atM");
                        if (k >= maneuvers.Length) continue;

                        float actualPosition = maneuvers[k].AtM;
                        if (Math.Abs(actualPosition - expectedPosition) <= positionTol.Value) continue;
                        positionMismatchIndices.Add(k);
                        maneuversMatch = false;
                        Console.WriteLine($"{id} man[{k}]: POSITION-MISMATCH, expected {expectedPosition:G} m, actual {actualPosition:F2} m, tolerance {positionTol.Value:G} m");
                    }

                    bool matches = lengthMatches && costMatches && maneuversMatch;
                    if (!matches) failed++;
                    routes.Add(new
                    {
                        id, label, planStatus = st.ToString(), matches, lengthMatches, costMatches, maneuversMatch,
                        lengthM = p.Length, costSeconds = p.CostSeconds, expanded = planner.LastExpanded,
                        maneuvers, expectedLengthM, lengthToleranceM = lenTol,
                        expectedCostSeconds, costToleranceSeconds = GoldenCost.ToleranceSeconds,
                        expectedManeuvers = expectedManeuvers.Clone(), turnToleranceDeg = turnTol, turnMismatchIndices,
                        maneuverPositionToleranceM = positionTol, positionMismatchIndices
                    });
                    Console.WriteLine($"{id} {label}: {p.Length:F1} m ({(lengthMatches ? "OK" : "LEN-MISMATCH")}), {p.ManCount} man ({(maneuversMatch ? "OK" : "MAN-MISMATCH")}), cost {p.CostSeconds:F0} s, expanded {planner.LastExpanded}");
                    foreach (var m in maneuvers)
                        Console.WriteLine($"    {m.Type} {m.TurnDeg:F0}° exit {m.Exit} at {m.AtM:F0} m -> {m.Street}");
                }
            }
            catch (Exception ex)
            {
                goldenError = ex.Message;
                Console.WriteLine("golden dump failed: " + goldenError);
            }
            Console.WriteLine($"golden: {checkedRoutes} planned, {failed} mismatches");

            Console.WriteLine("--- timing / GC ---");
            var timing = planner != null && timingProbe is { } probe
                ? Measure(planner, p, probe.From, probe.To)
                : null;
            bool passed = failed == 0 && goldenError == null && timing?.AllocatedBytes == 0;

            if (reportFile != null)
            {
                // Create a fresh file so a mistyped output path cannot overwrite an input or prior evidence.
                using var output = File.Open(reportFile, FileMode.CreateNew);
                JsonSerializer.Serialize(output, new
                {
                    schemaVersion = 1,
                    graph = new { region, regionSource, input = graphInput, version = g.Version, sha256 = Sha256(graphBytes), g.NodeCount, g.EdgeCount },
                    graphQuality,
                    golden = new { region = goldenRegion, sha256 = goldenSha256, planned = checkedRoutes, mismatches = failed, error = goldenError, routes },
                    timing,
                    passed
                }, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    IncludeFields = true,
                    WriteIndented = true
                });
            }
            Console.WriteLine(passed ? "ALL OK" : "FAILURES PRESENT");
            return passed ? 0 : 2;
        }

        static void ValidateRouteIds(JsonElement routes)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int position = 0;
            foreach (var route in routes.EnumerateArray())
            {
                position++;
                string id = route.ValueKind == JsonValueKind.Object &&
                    route.TryGetProperty("id", out var value) && value.ValueKind == JsonValueKind.String
                    ? value.GetString() : null;
                if (string.IsNullOrWhiteSpace(id))
                    throw new FormatException($"Golden route #{position} must have a non-blank string 'id'.");
                if (!ids.Add(id))
                    throw new FormatException($"Golden route #{position} has duplicate 'id' {JsonSerializer.Serialize(id)}.");
            }
        }

        static double ReadMeters(JsonElement value, string field)
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out double meters) ||
                !double.IsFinite(meters) || meters < 0)
                throw new FormatException($"{field} must be a finite non-negative number in meters.");
            return meters;
        }

        static string Sha256(byte[] input) => Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();

        sealed record Timing(string ForwardStatus, string ReverseStatus, double? MsPerPlan, int? Expanded, long? AllocatedBytes);

        static Timing Measure(RoutePlanner planner, RoutePath p, Vector2 a, Vector2 b)
        {
            const int plans = 20, updates = 2000;
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            var reverse = planner.Plan(b, float.NaN, a, p);
            bool reverseUsable = reverse == PlanStatus.Ok && p.Count >= 2;
            var forward = planner.Plan(a, float.NaN, b, p);
            if (!reverseUsable || forward != PlanStatus.Ok || p.Count < 2)
            {
                Console.WriteLine($"timing unavailable: unusable probe route (forward {forward}, reverse {reverse})");
                return new Timing(forward.ToString(), reverse.ToString(), null, null, null);
            }

            for (int i = 0; i < 50; i++) tr.Update(p, p.Points[i % p.Count], 0f, 10f, 0.02f, ref gd);
            var sw = new Stopwatch();
            long before = GC.GetAllocatedBytesForCurrentThread();
            sw.Start();
            for (int i = 0; i < plans; i++)
                planner.Plan(i % 2 == 0 ? a : b, float.NaN, i % 2 == 0 ? b : a, p);
            sw.Stop();
            for (int i = 0; i < updates; i++)
                tr.Update(p, p.Points[(i / 3) % p.Count] + new Vector2(1f, 0f), i * 0.5f, 10f, 0.02f, ref gd);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            double msPerPlan = sw.Elapsed.TotalMilliseconds / plans;
            Console.WriteLine($"plan: {msPerPlan:F3} ms/plan, expanded {planner.LastExpanded}; {plans} plans + {updates} updates: {bytes} B GC");
            return new Timing(forward.ToString(), reverse.ToString(), msPerPlan, planner.LastExpanded, bytes);
        }
    }
}
