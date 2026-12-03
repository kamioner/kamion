using System;
using Game.Controls;
using Game.Core;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace SpawnRunner.Tests
{
    public sealed class FloatingOriginLoopTests
    {
        const int Cycles = 10_000;
        // All float operands in the fixtures stay below 4096 m. Use the largest spacing below
        // that limit, and account separately for double arithmetic on the EPSG:2180 coordinates.
        static readonly double HalfFloatUlp = (4096d - MathF.BitDecrement(4096f)) / 2d;
        static readonly double DoubleSlack = 8d * (Math.BitIncrement(800_000d) - 800_000d);
        static readonly double PlacementTolerance = 4d * HalfFloatUlp + DoubleSlack;
        static readonly double RelativeTolerance = 2d * PlacementTolerance;
        static readonly double StepTolerance = 2d * HalfFloatUlp + DoubleSlack;

        [TestCase(false, TestName = "FloatingOriginLoopTests.UnevenIntegralAnchors")]
        [TestCase(true, TestName = "FloatingOriginLoopTests.UnevenFractionalAnchors")]
        public void LoopKeepsManagedPlacementWithinFloatBudget(bool fractional)
        {
            // Synthetic EPSG:2180 anchors (E, N, H). The fractional case probes rounding
            // at offsets between representable floats. Wz stays fixed at A as in WorldStreamer.
            var a = (E: fractional ? 770000.127 : 770000d, N: 593100d, H: 154.321);
            var b = (E: fractional ? 771795.33178 : 771795d, N: 593815d, H: 198.467);
            var c = (E: fractional ? 770430.691 : 770431d, N: 594890d, H: 126.573);
            var d = (E: 771338.219, N: 594473.367, H: 211.895);
            var anchors = new[] { a, b, c };
            var point = (E: 770821.987, N: 593921.739, H: 170.123);
            var safe = (point.E, point.N, H: point.H + 0.25);
            var first = WorldPosition(a, point);
            var safeStart = WorldPosition(a, safe);
            var path = new PathFollowerDriverInput { Enabled = true };
            path.SetPath(new[] { ToFloat(first) + new Vector3(-2f, 0f, 0f), ToFloat(first) });
            float routeLength = path.Length;
            var poses = new SafePoseBuffer(2);
            poses.Record(1f, ToFloat(safeStart), 32f);
            poses.Record(2f, ToFloat(safeStart) + new Vector3(1f, 0f, 0f), 67f);
            var tile = Tile(a);
            var lateTile = Tile(d);
            var previous = a;
            var previousRoute = ToFloat(first);
            var previousSafe = ToFloat(safeStart);
            var maxima = new double[8];
            var shiftCount = FloatingOrigin.ShiftCount;

            FloatingOrigin.Moved += path.Offset;
            try
            {
                for (int step = 0; step <= Cycles * anchors.Length; step++)
                {
                    var origin = anchors[step % anchors.Length];
                    origin.H = a.H;
                    if (step > 0)
                    {
                        TilePlacement.RebaseOffset(previous.E, previous.N, origin.E, origin.N, out var x, out var z);
                        var offset = new Vector3(x, 0f, z);
                        poses.Offset(offset);
                        FloatingOrigin.Notify(offset);
                    }

                    var ideal = WorldPosition(origin, point);
                    var idealSafe = WorldPosition(origin, safe);
                    var mesh = PlaceAndMeasure(tile, origin, point, ideal);
                    Assert.That(path.TryGetPathEnd(out var route), Is.True);
                    Assert.That(poses.TryGet(3f, 2f, out var pose), Is.True);
                    Assert.That((pose.time, pose.yawDeg), Is.EqualTo((1f, 32f)));
                    Assert.That(poses.Count, Is.EqualTo(2));
                    Assert.That(path.Length, Is.EqualTo(routeLength));

                    var delta = (X: previous.E - origin.E, Y: 0d, Z: previous.N - origin.N);
                    if (step > 0)
                    {
                        Check(Error(route, Add(previousRoute, delta)), StepTolerance, "route per rebase");
                        Check(Error(pose.position, Add(previousSafe, delta)), StepTolerance, "safe pose per rebase");
                    }
                    previousRoute = route;
                    previousSafe = pose.position;
                    previous = origin;

                    // This tile becomes available at B. Its local route uses a different vertical datum
                    // from the absolute heights stored in its mesh.
                    double lateMeshError = 0d, lateRouteError = 0d;
                    if (step > 0)
                    {
                        var lateMesh = PlaceAndMeasure(lateTile, origin, point, ideal);
                        var lateRoute = lateTile.transform.position + new Vector3(0f, (float)d.H, 0f) +
                                        ToFloat(WorldPosition(d, point));
                        lateMeshError = Error(lateMesh, ideal);
                        lateRouteError = Error(lateRoute, ideal);
                        Check(Error(lateMesh, mesh), RelativeTolerance, "late tile relative to resident tile");
                        Check(Error(lateRoute, lateMesh), RelativeTolerance, "late route relative to mesh");
                    }

                    var errors = new[]
                    {
                        Error(mesh, ideal), Error(route, ideal), Error(pose.position, idealSafe),
                        Error(route, mesh), Error(pose.position, Add(mesh, (0d, 0.25d, 0d))),
                        Error(pose.position, Add(route, (0d, 0.25d, 0d))), lateMeshError, lateRouteError
                    };
                    Check(errors[0], PlacementTolerance, "resident mesh");
                    Check(errors[6], PlacementTolerance, "late mesh");
                    Check(errors[7], PlacementTolerance, "late scene route");
                    Check(Math.Abs(pose.position.y - idealSafe.Y), PlacementTolerance, "pose height");
                    Check(Math.Abs(route.y - ideal.Y), PlacementTolerance, "route height");
                    Check(errors[5], RelativeTolerance, "safe pose relative to cached route");
                    if (!fractional || step <= anchors.Length)
                    {
                        Check(Math.Max(errors[1], errors[2]), PlacementTolerance, "cached positions against double");
                        Check(Math.Max(errors[3], errors[4]), RelativeTolerance, "cached positions relative to tile");
                    }

                    for (int i = 0; i < errors.Length; i++) maxima[i] = Math.Max(maxima[i], errors[i]);
                    if (step == 0 || step == 1 || step == 3 || step % 3000 == 0)
                        Report(fractional, step.ToString(), errors);
                }
            }
            finally { FloatingOrigin.Moved -= path.Offset; }

            Assert.That(FloatingOrigin.ShiftCount - shiftCount, Is.EqualTo(Cycles * anchors.Length));
            Report(fractional, "max", maxima);
        }

        static WorldRegionRoot Tile((double E, double N, double H) a) =>
            new WorldRegionRoot { anchorX = a.E, anchorY = a.N, anchorZ = a.H };

        static Vector3 PlaceAndMeasure(WorldRegionRoot tile, (double E, double N, double H) origin,
            (double E, double N, double H) point, (double X, double Y, double Z) ideal)
        {
            var p = TilePlacement.For(origin.E, origin.N, origin.H, tile.anchorX, tile.anchorY, tile.anchorZ);
            tile.PlaceAt(new Vector3(p.posX, p.posY, p.posZ), new Vector3(p.shiftX, p.shiftY, p.shiftZ));
            var unityPoint = tile.ToUnity(point.E, point.N, point.H);
            Check(Error(unityPoint, ideal), PlacementTolerance, "global to tile world");
            tile.ToGlobal(unityPoint, out var e, out var n, out var h);
            Check(MaxAxis(e - point.E, h - point.H, n - point.N), PlacementTolerance, "tile world to global");
            return tile.transform.position + new Vector3((float)(point.E - tile.anchorX), (float)point.H,
                                                         (float)(point.N - tile.anchorY));
        }

        static (double X, double Y, double Z) WorldPosition((double E, double N, double H) origin,
            (double E, double N, double H) point) => (point.E - origin.E, point.H - origin.H, point.N - origin.N);

        static (double X, double Y, double Z) Add(Vector3 position, (double X, double Y, double Z) delta) =>
            (position.x + delta.X, position.y + delta.Y, position.z + delta.Z);

        static Vector3 ToFloat((double X, double Y, double Z) p) => new Vector3((float)p.X, (float)p.Y, (float)p.Z);

        static double Error(Vector3 a, Vector3 b) => Error(a, (b.x, b.y, b.z));

        static double Error(Vector3 a, (double X, double Y, double Z) b) =>
            MaxAxis(a.x - b.X, a.y - b.Y, a.z - b.Z);

        static double MaxAxis(double x, double y, double z) => Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z)));

        static void Check(double error, double tolerance, string label) =>
            Assert.That(error, Is.LessThanOrEqualTo(tolerance), label);

        static void Report(bool fractional, string step, double[] errors) =>
            TestContext.Out.WriteLine($"B178,{(fractional ? "fractional" : "integral")},{step}," +
                string.Join(",", Array.ConvertAll(errors, e => FormattableString.Invariant($"{1000d * e:F6}"))));
    }
}
