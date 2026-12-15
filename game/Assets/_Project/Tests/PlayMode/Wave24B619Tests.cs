using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

public class Wave24B619Tests
{
    // WORKING_VALUE: synthetic metres, including the vehicle envelope and ray bounds.
    static int Cm(double m) => (int)Math.Round(100 * m, MidpointRounding.ToEven);

    [TestCase(1.0049, 5.0051, 4.005, 1)]
    [TestCase(1.0051, 5.0049, 3.995, -1)]
    public void Clearance(double grade, double soffit, double vehicle, int direction)
    {
        double Road(double x, double z) => grade + .01 * (x + z);
        var type = Type.GetType("TileLab.ContactStrip, TileLab", true);
        var point = type.GetNestedType("Point");
        var part = type.GetNestedType("Part");
        var rows = Array.CreateInstance(point, 10);
        int i = 0;
        foreach (int z in new[] { -1, 3 })
            for (int x = -2; x <= 2; x++)
                rows.SetValue(Activator.CreateInstance(point, Cm(x), Cm(Road(x, z)), Cm(z)), i++);
        var parts = Array.CreateInstance(part, 1);
        parts.SetValue(Activator.CreateInstance(part, 1UL, 0, rows), 0);

        var root = new GameObject("B619 road");
        IDisposable strip = null;
        try
        {
            var span = new GameObject("B619 span");
            span.transform.SetParent(root.transform, false);
            var box = span.AddComponent<BoxCollider>();
            box.enabled = false;
            box.size = new Vector3(3, 1, 3);
            box.center = new Vector3(0, Cm(soffit) / 100f + .5f, 1);
            strip = (IDisposable)Activator.CreateInstance(type, new object[] { parts });
            type.GetMethod("Attach").Invoke(strip, new object[] { root, new[] { box }, Vector3.zero, 20f });
            Physics.SyncTransforms();
            var mesh = root.GetComponent<MeshCollider>();
            var csv = new StringBuilder("x_m,z_m,vehicle_m,status,ref_m,hit_m,delta_mm,road_error_mm,span_error_mm,ref_margin_mm,hit_margin_mm,flip\n");
            double minRef = double.PositiveInfinity, minHit = double.PositiveInfinity;
            string first = null;
            int missing = 0, invalid = 0;
            // Last station lies outside the span and checks the missing-hit path.
            for (int z = 0; z <= 3; z++)
            foreach (int x in new[] { 0, -1, 1 })
            {
                var origin = new Vector3(x, 3, z);
                bool down = mesh.Raycast(new Ray(origin, Vector3.down), out var floor, 4);
                bool up = box.Raycast(new Ray(origin, Vector3.up), out var ceiling, 4);
                csv.Append(FormattableString.Invariant($"{x},{z},{vehicle},"));
                if (!down || !up)
                {
                    string status = down ? "NO_SPAN" : up ? "NO_ROAD" : "NO_BOTH";
                    csv.AppendLine(status + ",,,,,,,,");
                    if (z < 3 || !down) missing++;
                    continue;
                }

                double reference = soffit - Road(x, z);
                double measured = (double)ceiling.point.y - floor.point.y;
                double roadError = 1000 * (floor.point.y - Road(x, z));
                double spanError = 1000 * (ceiling.point.y - soffit);
                double delta = 1000 * (measured - reference);
                double before = 1000 * (reference - vehicle), after = 1000 * (measured - vehicle);
                bool flip = Math.Sign(before) != Math.Sign(after);
                if (flip && first == null) first = $"x={x} z={z}";
                minRef = Math.Min(minRef, reference);
                minHit = Math.Min(minHit, measured);
                csv.AppendLine(FormattableString.Invariant($"OK,{reference:F7},{measured:F7},{delta:F4},{roadError:F4},{spanError:F4},{before:F4},{after:F4},{flip}"));
                // Independent expected errors for these two profiles. WORKING_VALUE tolerance in mm.
                if (z == 3 || Math.Abs(roadError + direction * 4.9) > .01 ||
                    Math.Abs(spanError - direction * 4.9) > .01 || Math.Abs(delta - direction * 9.8) > .01)
                    invalid++;
            }

            var dir = Path.Combine(Application.dataPath, "../../artifacts/g24-przeswit-s25");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, $"profile_{direction}.csv"), csv.ToString());
            Debug.Log(FormattableString.Invariant($"B619 WORKING_VALUE vehicle={vehicle} minRef={minRef:F7} minHit={minHit:F7} first={first} missing={missing}"));
            Assert.AreEqual(0, missing);
            Assert.AreEqual(0, invalid);
            Assert.AreEqual("x=0 z=0", first);
            Assert.AreEqual(soffit - grade - .03, minRef, 1e-6);
            Assert.AreEqual(3.97 + .01 * direction, minHit, 1e-5);
        }
        finally
        {
            try { strip?.Dispose(); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
