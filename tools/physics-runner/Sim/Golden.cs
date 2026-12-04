using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace PhysicsRunner.Sim
{
    /// <summary>
    /// Golden telemetry (tests/golden/): small CSV subsets (10 Hz, selected columns) of key scenarios, compared
    /// with per-column tolerances from tests/golden/tolerances.json. A column passes when at most
    /// maxOutlierFraction of the samples differ by more than abs + rel * |golden| (shift timing can move a
    /// single step). Regenerate with `physics-runner --update-golden` and review the diff.
    /// </summary>
    public static class Golden
    {
        public static readonly string[] Ids =
        {
            "launch_6pct_uphill_comb@laden40",
            "brake_80_0_dry_abs_comb@laden40",
            "brake_80_0_wet_abs_comb@laden40",
            "brake_80_0_wet_noabs_comb@empty",
            "downhill_7pct_brake_cruise_60@laden40",
            "lane_change_80@laden40",
            "jackknife_wet_curve_noabs@empty",
            "brake_80_0_dry",
            "launch_0_80_flat",
        };

        public static readonly string[] Columns =
        {
            "t", "speed_kmh", "rpm", "gear", "a_long", "a_lat", "yaw_rate_dps", "articulation_deg", "kingpin_fz",
            "air_front_bar", "air_rear_bar", "air_trailer_res_bar", "retarder_torque", "engine_brake_torque",
            "front_L_p_bar", "rear_L_p_bar", "front_L_fz", "rear_L_fz",
        };

        public static string Dir => Path.Combine(RepoPaths.Root, "tests", "golden");
        static string FileFor(string id, string directory) => Path.Combine(directory, id.Replace('@', '_') + ".csv");
        /// <summary>Decimation: 10 Hz for short runs, 2 Hz for runs longer than 40 s (keeps the files small).</summary>
        static int EveryFor(string id) => Suites.Find(id).duration > 40 ? 50 : 10;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Write(string id, string telemetryCsv, string goldenDirectory = null)
        {
            goldenDirectory ??= Dir;
            var (header, rows) = Read(telemetryCsv, "Fresh telemetry");
            int Every = EveryFor(id);
            var idx = Columns.Select(c => header[c]).ToArray();
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", Columns));
            for (int i = Every - 1; i < rows.Count; i += Every)
            {
                var r = rows[i];
                sb.AppendLine(string.Join(",", idx.Select(j => r[j].ToString("G6", Inv))));
            }
            Directory.CreateDirectory(goldenDirectory);
            File.WriteAllText(FileFor(id, goldenDirectory), sb.ToString());
        }

        public sealed class ColumnResult
        {
            public string Column = "";
            public double MaxDiff;
            public double OutlierFraction;
            public bool Passed;
            public override string ToString() => $"{Column}: max |diff| {MaxDiff:G4}, outliers {OutlierFraction * 100:F1}% {(Passed ? "ok" : "FAIL")}";
        }

        /// <summary>Compares a fresh telemetry CSV with the golden file. Returns per-column results.</summary>
        public static List<ColumnResult> Compare(string id, string telemetryCsv, string goldenDirectory = null)
        {
            goldenDirectory ??= Dir;
            var (gh, grows) = Read(FileFor(id, goldenDirectory), "Golden telemetry");
            var (h, rows) = Read(telemetryCsv, "Fresh telemetry");
            var tol = LoadTolerances(goldenDirectory);
            var res = new List<ColumnResult>();
            int Every = EveryFor(id);
            int n = Math.Min(grows.Count, rows.Count / Every);
            foreach (var col in Columns)
            {
                if (col == "t") continue;
                int gi = gh[col], ci = h[col];
                var (abs, rel) = tol.Columns.TryGetValue(col, out var tv) ? (tv[0], tv[1]) : (tol.DefaultAbs, tol.DefaultRel);
                int outliers = 0; double maxd = 0;
                for (int k = 0; k < n; k++)
                {
                    double g = grows[k][gi];
                    double v = rows[k * Every + Every - 1][ci];
                    double d = Math.Abs(v - g);
                    maxd = Math.Max(maxd, d);
                    if (d > abs + rel * Math.Abs(g)) outliers++;
                }
                double frac = n > 0 ? outliers / (double)n : 1;
                res.Add(new ColumnResult { Column = col, MaxDiff = maxd, OutlierFraction = frac, Passed = frac <= tol.MaxOutlierFraction && grows.Count * Every <= rows.Count + Every });
            }
            return res;
        }

        sealed class Tolerances
        {
            public double DefaultAbs = 0.1, DefaultRel = 0.02, MaxOutlierFraction = 0.03;
            public Dictionary<string, double[]> Columns = new Dictionary<string, double[]>();
        }

        static Tolerances LoadTolerances(string goldenDirectory)
        {
            var t = new Tolerances();
            string p = Path.Combine(goldenDirectory, "tolerances.json");
            if (!File.Exists(p)) return t;
            using var doc = JsonDocument.Parse(File.ReadAllText(p), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
            var root = doc.RootElement;
            if (root.TryGetProperty("defaultAbs", out var a)) t.DefaultAbs = a.GetDouble();
            if (root.TryGetProperty("defaultRel", out var r)) t.DefaultRel = r.GetDouble();
            if (root.TryGetProperty("maxOutlierFraction", out var m)) t.MaxOutlierFraction = m.GetDouble();
            if (root.TryGetProperty("columns", out var cols))
                foreach (var c in cols.EnumerateObject())
                    t.Columns[c.Name] = new[] { c.Value[0].GetDouble(), c.Value[1].GetDouble() };
            return t;
        }

        static (Dictionary<string, int> header, List<double[]> rows) Read(string path, string role)
        {
            var lines = File.ReadAllLines(path);
            if (lines.Length == 0 || string.IsNullOrWhiteSpace(lines[0]))
                throw new InvalidDataException($"{role} CSV '{path}' has no header.");
            var names = lines[0].Split(',');
            var header = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < names.Length; i++)
                if (!header.TryAdd(names[i], i))
                    throw new InvalidDataException($"{role} CSV '{path}' has duplicate header '{names[i]}'.");
            var missing = Columns.Where(c => !header.ContainsKey(c)).ToArray();
            if (missing.Length > 0)
                throw new InvalidDataException($"{role} CSV '{path}' is missing required columns: {string.Join(", ", missing)}.");
            var indices = Columns.Select(column => (Column: column, Index: header[column])).ToArray();
            var rows = new List<double[]>(lines.Length - 1);
            // Validate required values even in rows outside the sampled comparison.
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                var fields = lines[i].Split(',');
                var values = new double[fields.Length];
                foreach (var (column, index) in indices)
                {
                    if (index >= fields.Length)
                        throw new InvalidDataException($"{path}: line {i + 1}, column '{column}': missing value.");
                    if (!double.TryParse(fields[index], NumberStyles.Float, Inv, out double value))
                        throw new InvalidDataException($"{path}: line {i + 1}, column '{column}': invalid number '{fields[index]}'.");
                    if (!double.IsFinite(value))
                        throw new InvalidDataException($"{path}: line {i + 1}, column '{column}': non-finite value '{fields[index]}'.");
                    values[index] = value;
                }
                rows.Add(values);
            }
            return (header, rows);
        }
    }
}
