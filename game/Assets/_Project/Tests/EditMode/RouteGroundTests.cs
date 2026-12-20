using Game.Core;
using Game.Gameplay;
using Game.Rendering;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using Game.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0350 (build #9, -scene dk65-07: "no free place for the combination ... (collider 'col_asphalt')"): the route
    /// heights followed the terrain mesh 0.4-0.8 m UNDER the carriageway, because the first route points lay outside the
    /// tile (no hit, y = 0) and the "closest to the previous height" rule then took the lowest layer. The start box (0.5 m
    /// above the route) overlapped the road surface at every place. Measured on the build #9 scene (colprobe on
    /// World_dk65-07_High.unity): s = 90 m, asphalt 14.946 m, terrain 14.191 m = stored route height.
    /// </summary>
    public class RouteGroundTests
    {
        // dk65-07 start point (XZ 973.29, 381.56): the two ground layers under the route.
        const float Asphalt = 14.946f, Terrain = 14.191f;

        [Test]
        public void Pick_WithoutReference_TakesTheTopSurface()
        {
            Assert.That(RouteGround.Pick(new[] { Terrain, Asphalt }, 2, float.NaN), Is.EqualTo(Asphalt));
        }

        [Test]
        public void Pick_ReferenceOnTheTerrain_StillTakesTheRoadOverIt()
        {
            // The old rule (closest to the previous height) returned the terrain here and kept it for the whole route.
            Assert.That(RouteGround.Pick(new[] { Asphalt, Terrain }, 2, Terrain), Is.EqualTo(Asphalt));
        }

        [Test]
        public void Pick_KeepsViaductLevelsApart()
        {
            // Road under a bridge (deck 6 m above) and the deck over a road (6 m below): the level of the previous point.
            Assert.That(RouteGround.Pick(new[] { 16.0f, 10.1f, 9.6f }, 3, 10.0f), Is.EqualTo(10.1f));
            Assert.That(RouteGround.Pick(new[] { 16.05f, 10.0f }, 2, 16.0f), Is.EqualTo(16.05f));
            // No surface in the window: the closest one.
            Assert.That(RouteGround.Pick(new[] { 30.0f, 3.0f }, 2, 10.0f), Is.EqualTo(3.0f));
        }

        [Test]
        public void Pick_NoHit_IsUnknownNotZero()
        {
            Assert.That(float.IsNaN(RouteGround.Pick(new float[4], 0, float.NaN)));
            Assert.That(float.IsNaN(RouteGround.Pick(new float[4], 0, 12f)));
        }

        [Test]
        public void ImportSequence_RouteStartingOutsideTheTile_FollowsTheRoad()
        {
            // As WorldSceneBuilder: 2 points outside the tile (no hit), then asphalt over terrain on every point.
            var pts = new Vector3[8];
            float prev = float.NaN;
            for (int i = 0; i < pts.Length; i++)
            {
                float y = i < 2 ? RouteGround.Pick(new float[2], 0, prev) : RouteGround.Pick(new[] { Terrain - 0.01f * i, Asphalt - 0.01f * i }, 2, prev);
                pts[i] = new Vector3(0f, y, 2f * i);
                if (!float.IsNaN(y)) prev = y;
            }
            Assert.That(RouteGround.FillMissing(pts), Is.EqualTo(2));
            for (int i = 0; i < pts.Length; i++)
                Assert.That(pts[i].y, Is.EqualTo(Asphalt - 0.01f * Mathf.Max(i, 2)).Within(1e-4f), "point " + i);
        }

        [Test]
        public void FillMissing_InterpolatesAndExtends()
        {
            var pts = new[] { new Vector3(0, float.NaN, 0), new Vector3(0, 10f, 1), new Vector3(0, float.NaN, 2), new Vector3(0, float.NaN, 3), new Vector3(0, 13f, 4), new Vector3(0, float.NaN, 5) };
            Assert.That(RouteGround.FillMissing(pts), Is.EqualTo(4));
            Assert.That(pts[0].y, Is.EqualTo(10f));
            Assert.That(pts[2].y, Is.EqualTo(11f).Within(1e-5f));
            Assert.That(pts[3].y, Is.EqualTo(12f).Within(1e-5f));
            Assert.That(pts[5].y, Is.EqualTo(13f));
            var none = new[] { new Vector3(0, float.NaN, 0), new Vector3(0, float.NaN, 1) };
            Assert.That(RouteGround.FillMissing(none), Is.EqualTo(2));
            Assert.That(none[0].y, Is.EqualTo(0f));
        }

        // ---------------- physics: the start check on an old scene (route stored on the terrain) ----------------

        [SetUp]
        public void EmptyScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // The WorldRoute left in the scene would be picked up by later tests that search the scene (WorldStreamerHook0273Tests:
        // the route continuation appended this 101-point route).
        [TearDown]
        public void LeaveEmptyScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [TestCase(SurfaceKind.DryAsphalt, new double[] { 1, 0.625, 0.8125, 1 })]
        [TestCase(SurfaceKind.WetAsphalt, new double[] { 0.625, 0.625, 0.625, 0.625 })]
        [TestCase(SurfaceKind.Gravel, new double[] { 0.70, 0.70, 0.70, 0.70 })]
        [TestCase(null, new double[] { 1, 0.625, 0.8125, 1 })]
        public void GroundQuery_UsesCurrentWetnessOnDryAsphalt(SurfaceKind? kind, double[] expected)
        {
            var road = new GameObject("B-183 pavement");
            road.AddComponent<BoxCollider>();
            if (kind.HasValue) road.AddComponent<GroundSurface>().kind = kind.Value;
            Physics.SyncTransforms();

            var environment = new GameObject("B-183 weather").AddComponent<EnvironmentLighting>();
            var preset = LightingPreset.CreateOvercast();
            environment.presets = new[] { preset };
            var previousOverride = WorldAtmosphere.WetOverride;
            var previousShader = Shader.GetGlobalVector("_KamionWet");
            var query = new UnityGroundQuery(UnityGroundQuery.ResolveVehicleLayer());
            var baseline = SurfaceTable.Get(kind ?? SurfaceKind.DryAsphalt);
            var inputs = new[] { 0f, 1f, 0.5f, 0f };
            var scales = new double[inputs.Length];
            try
            {
                for (int i = 0; i < inputs.Length; i++)
                {
                    WorldAtmosphere.WetOverride = inputs[i];
                    environment.Apply();
                    Assert.That(Shader.GetGlobalVector("_KamionWet").x, Is.EqualTo(inputs[i]));
                    Assert.That(query.Raycast(new Vec3(0, 2, 0), new Vec3(0, -1, 0), 4, out var hit), Is.True);
                    scales[i] = hit.FrictionScale;
                    Assert.That(hit.SurfaceId, Is.EqualTo(baseline.Id));
                    Assert.That(hit.RollingResistanceScale, Is.EqualTo(baseline.RollingResistance));
                }
                TestContext.WriteLine($"surface={kind?.ToString() ?? "untagged"} wetness=[{string.Join(", ", inputs)}] friction=[{string.Join(", ", scales)}]");
                Assert.That(scales, Is.EqualTo(expected));
            }
            finally
            {
                WorldAtmosphere.WetOverride = previousOverride;
                Shader.SetGlobalVector("_KamionWet", previousShader);
                Object.DestroyImmediate(preset);
            }
        }

        [Test]
        public void RoadWetness_ResetsWhenTheWeatherSceneCloses()
        {
            Assert.That(RoadWetness.Value, Is.Zero);
            var previousOverride = WorldAtmosphere.WetOverride;
            var previousShader = Shader.GetGlobalVector("_KamionWet");
            var preset = LightingPreset.CreateOvercast();
            try
            {
                WorldAtmosphere.WetOverride = null;
                preset.wetness = 1f;
                var environment = new GameObject("B-183 wet scene").AddComponent<EnvironmentLighting>();
                environment.presets = new[] { preset };
                environment.Apply();
                Assert.That(RoadWetness.Value, Is.EqualTo(1f));

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Assert.That(RoadWetness.Value, Is.Zero);
            }
            finally
            {
                WorldAtmosphere.WetOverride = previousOverride;
                Shader.SetGlobalVector("_KamionWet", previousShader);
                Object.DestroyImmediate(preset);
            }
        }

        [TestCase(0f, 1.0)]
        [TestCase(1f, 0.625)]
        public void BrakeOnTaggedAsphalt_RecordsCombinationContacts(float wetness, double expectedScale)
        {
            const float dt = 0.01f;
            var road = new GameObject("B-183 straight test slab");
            road.transform.position = new Vector3(0, -0.5f, 100);
            road.AddComponent<BoxCollider>().size = new Vector3(30, 1, 400);
            road.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;

            var previousMode = Physics.simulationMode;
            var previousOverride = WorldAtmosphere.WetOverride;
            var previousShader = Shader.GetGlobalVector("_KamionWet");
            var environment = new GameObject("B-183 braking weather").AddComponent<EnvironmentLighting>();
            var preset = LightingPreset.CreateOvercast();
            environment.presets = new[] { preset };
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                WorldAtmosphere.WetOverride = wetness;
                environment.Apply();
                var data = VehicleDataAsset.LoadDefault();
                var materials = GrayboxMaterials.CreateRuntime();
                var tractor = GrayboxTractorBuilder.Build(data, null, materials);
                var trailer = GrayboxTrailerBuilder.Build(data, null, materials);
                tractor.Initialize(data);
                trailer.Initialize(data, CargoPreset.Gross40t, tractor.Model.MassProps.Mass);
                tractor.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(tractor.Model, Vector3.zero, Quaternion.identity, out var tractorPosition, out var tractorRotation);
                tractor.SetPose(tractorPosition, tractorRotation);
                CombinationPlacement.Coupled(tractor.Model, tractorPosition, tractorRotation, trailer.Model, 0, out var trailerPosition, out var trailerRotation);
                trailer.SetPose(trailerPosition, trailerRotation);
                tractor.Model.Air.AbsEnabled = true;
                trailer.Model.Brakes.AbsEnabled = true;
                tractor.SetMoving(80f / 3.6f, 11);
                tractor.Input = new DriverInput { Selector = GearSelector.Drive };
                Physics.SyncTransforms();

                void Step()
                {
                    tractor.Tick(dt);
                    Physics.Simulate(dt);
                }

                void RecordContacts(string phase, string body, WheelState[] wheels)
                {
                    foreach (var wheel in wheels)
                        TestContext.WriteLine(System.FormattableString.Invariant(
                            $"{phase} {body} {wheel.Name}: contact={wheel.Contact} id={wheel.SurfaceId} scale={wheel.FrictionScale:R} load_N={wheel.Fz:R}"));
                }

                for (int i = 0; i < 50; i++) Step();
                var start = tractor.Body.position;
                var entryKmh = tractor.Model.SpeedForward * 3.6;
                RecordContacts("entry", "tractor", tractor.Model.Wheels);
                RecordContacts("entry", "trailer", trailer.Model.Wheels);
                tractor.Input = new DriverInput { Selector = GearSelector.Drive, Brake = 1 };
                int steps = 0;
                do { Step(); steps++; }
                while (steps < 2000 && System.Math.Abs(tractor.Model.SpeedForward) >= 0.05);

                TestContext.WriteLine(System.FormattableString.Invariant(
                    $"rq_wet={wetness:R} entry_kmh={entryKmh:R} distance_m={Vector3.Distance(start, tractor.Body.position):R} brake_s={steps * dt:R}"));
                RecordContacts("stop", "tractor", tractor.Model.Wheels);
                RecordContacts("stop", "trailer", trailer.Model.Wheels);
                Assert.That(System.Math.Abs(tractor.Model.SpeedForward), Is.LessThan(0.05), "combination reached the stop threshold");
                foreach (var wheels in new[] { tractor.Model.Wheels, trailer.Model.Wheels })
                foreach (var wheel in wheels)
                {
                    Assert.That(wheel.Contact, Is.True, wheel.Name);
                    Assert.That(wheel.SurfaceId, Is.EqualTo((int)SurfaceKind.DryAsphalt), wheel.Name);
                    Assert.That(wheel.FrictionScale, Is.EqualTo(expectedScale), wheel.Name);
                }
            }
            finally
            {
                Physics.simulationMode = previousMode;
                WorldAtmosphere.WetOverride = previousOverride;
                Shader.SetGlobalVector("_KamionWet", previousShader);
                Object.DestroyImmediate(preset);
            }
        }

        static void Quad(string name, float y, float halfWidth, float length)
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-halfWidth, y, -10f), new Vector3(halfWidth, y, -10f), new Vector3(-halfWidth, y, length), new Vector3(halfWidth, y, length) },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static WorldRoute RouteOnTheTerrain(float length)
        {
            var route = new GameObject("Route_start").AddComponent<WorldRoute>();
            int n = Mathf.RoundToInt(length / 2f) + 1;
            route.points = new Vector3[n];
            route.distances = new float[n];
            for (int i = 0; i < n; i++) { route.points[i] = new Vector3(0f, Terrain, 2f * i); route.distances[i] = 2f * i; }
            return route;
        }

        [Test]
        public void StartCheck_RouteStoredOnTheTerrainUnderTheRoad_IsFree()
        {
            Quad("col_terrain", Terrain, 40f, 220f);
            Quad("col_asphalt", Asphalt, 3.5f, 220f);
            var route = RouteOnTheTerrain(200f);
            Physics.SyncTransforms();

            Assert.That(SpawnSafety.RoadY(route.PointAt(90f), null), Is.EqualTo(Asphalt).Within(1e-3f));
            var b = SpawnSafety.Check(route, 90f, null, out Collider hit);
            Assert.That(b, Is.EqualTo(StartBlock.Free), "blocked by " + (hit != null ? hit.name : "-") + " (build #9 dk65-07: col_asphalt)");
        }

        /// <summary>
        /// Real data (skipped when the scene is not imported): the importer's route height rule (WorldSceneBuilder.RouteHeight
        /// + FillMissing, called by reflection) on the dk65-07 ground collision gives the carriageway, not the terrain the old
        /// import stored (14.19 m at the start vs asphalt 14.95 m).
        /// </summary>
        [Test]
        public void Dk65_07_ImporterRouteHeights_LieOnTheCarriageway()
        {
            const string scene = "Assets/_Generated/World/dk65-07/World_dk65-07.unity";
            if (!System.IO.File.Exists(System.IO.Path.Combine(Game.Editor.Build.EditorTools.RepoRoot, "game", scene))) Assert.Ignore("dk65-07 not imported");
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            foreach (var cooker in Object.FindObjectsByType<WorldCollisionCooker>(FindObjectsSortMode.None))
                foreach (var c in cooker.colliders) if (c != null && c.sharedMesh != null) c.enabled = true;
            Physics.SyncTransforms();
            var route = Object.FindAnyObjectByType<WorldRoute>();
            var height = System.Type.GetType("Game.World.Import.WorldSceneBuilder, Game.World.Import.Editor", true)
                .GetMethod("RouteHeight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var pts = new Vector3[route.points.Length];
            float prev = float.NaN, oldBelow = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 w = route.transform.TransformPoint(route.points[i]);
                float y = (float)height.Invoke(null, new object[] { w.x, w.z, prev });
                pts[i] = new Vector3(w.x, y, w.z);
                if (!float.IsNaN(y)) prev = y;
            }
            RouteGround.FillMissing(pts);
            int checkedPts = 0;
            for (int i = 0; i < pts.Length; i++)
            {
                if (route.distances[i] < 20f || route.distances[i] > 200f) continue;   // the catalog start (90 m) and the search ahead
                Assert.IsTrue(AsphaltY(pts[i].x, pts[i].z, out float asphalt), "no col_asphalt under route point " + i);
                Assert.That(pts[i].y, Is.EqualTo(asphalt).Within(0.02f), "route point " + i + " at s " + route.distances[i]);
                oldBelow = Mathf.Max(oldBelow, asphalt - route.transform.TransformPoint(route.points[i]).y);
                checkedPts++;
            }
            Assert.That(checkedPts, Is.GreaterThan(50));
            TestContext.WriteLine($"dk65-07: {checkedPts} route points on col_asphalt; the stored (old import) route lay up to {oldBelow:F2} m under it");
        }

        static bool AsphaltY(float x, float z, out float y)
        {
            y = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f))
                if (h.collider.name == "col_asphalt" && h.point.y > y) y = h.point.y;
            return !float.IsNegativeInfinity(y);
        }

        [Test]
        public void StartCheck_ObstacleOnTheRoad_IsStillFound()
        {
            Quad("col_terrain", Terrain, 40f, 220f);
            Quad("col_asphalt", Asphalt, 3.5f, 220f);
            var route = RouteOnTheTerrain(200f);
            // A 1 m high box (bale / barrier) on the carriageway at the start: an obstacle, never ground.
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "bale";
            block.transform.position = new Vector3(0f, Asphalt + 0.5f, 90f);
            Physics.SyncTransforms();

            var b = SpawnSafety.Check(route, 90f, null, out Collider hit);
            Assert.That(b, Is.EqualTo(StartBlock.Collider));
            Assert.That(hit.name, Is.EqualTo("bale"));
        }
    }
}
