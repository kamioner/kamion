#if UNITY_EDITOR
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Physics = UnityEngine.Physics;

namespace Game.Tests
{
    public class G9GateApproachTests
    {
        const string Asset = "Assets/_Generated/World/bialystok-dojlidy/Collision/chunk_6_2_collision.asset";
        // P11-094, normal from the gate centres in overrides.yaml. Test parameters WORKING_VALUE.
        static readonly Vector3 Outward = new Vector3(15.4f, 0, 35.9f).normalized;
        static readonly Vector3 Offset = Vector3.down * 600;
        const float Dt = .01f, Speed = 1.5f, Jump = .12f;
        GameObject world;
        VehicleBody truck;
        SimulationMode previous;

        [SetUp]
        public void Setup()
        {
            previous = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            world = new GameObject("B057");
            world.transform.position = Offset;
        }

        [TearDown]
        public void Cleanup()
        {
            Physics.simulationMode = previous;
            if (truck != null) Object.DestroyImmediate(truck.gameObject);
            Object.DestroyImmediate(world);
        }

        void LoadCollision()
        {
            if (AssetDatabase.LoadMainAssetAtPath(Asset) == null)
                Assert.Ignore("UNVERIFIED missing " + Asset);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Asset))
            {
                if (!(asset is Mesh mesh) || mesh.vertexCount == 0) continue;
                string surface = mesh.name.Substring("6_2_".Length);
                var go = new GameObject(surface);
                go.transform.SetParent(world.transform, false);
                if (surface.Contains("kerb")) go.layer = LayerMask.NameToLayer("WorldKerb");
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                go.AddComponent<GroundSurface>().kind = surface switch
                {
                    "terrain" or "grass" => SurfaceKind.Grass,
                    "steel" or "concrete" or "concrete_kerb" => SurfaceKind.Concrete,
                    "paving_stones" or "sett" => SurfaceKind.Cobbles,
                    "gravel" => SurfaceKind.Gravel,
                    _ => SurfaceKind.DryAsphalt
                };
            }
            Physics.SyncTransforms();
            TestContext.WriteLine(AssetDatabase.GetAssetDependencyHash(Asset).ToString());
        }

        RaycastHit Ground(Vector3 p)
        {
            p.y = Offset.y + 180;
            Assert.IsTrue(Physics.Raycast(p, Vector3.down, out var hit, 60,
                ~LayerMask.GetMask("Vehicle"), QueryTriggerInteraction.Ignore), $"UNVERIFIED gap {p}");
            Assert.IsTrue(hit.transform.IsChildOf(world.transform), $"Foreign collider {hit.collider}");
            return hit;
        }

        bool Step(Vector3 from, Vector3 direction, float length)
        {
            float last = Ground(from).point.y;
            for (float d = .05f; d <= length; d += .05f)
            {
                var hit = Ground(from + direction * d);
                if (Mathf.Abs(hit.point.y - last) >= Jump)
                {
                    TestContext.WriteLine($"step {hit.point - Offset} dy={hit.point.y - last:F3}");
                    return true;
                }
                last = hit.point.y;
            }
            return false;
        }

        [Test]
        public void DetectInsertedStep()
        {
            void Block(Vector3 centre, Vector3 size)
            {
                var box = new GameObject().AddComponent<BoxCollider>();
                box.transform.SetParent(world.transform, false);
                box.center = centre;
                box.size = size;
                Physics.SyncTransforms();
            }
            var p = Vector3.up * 150;
            Block(p - Vector3.up * .5f, new Vector3(4, 1, 6));
            Assert.IsFalse(Step(p, Vector3.forward, 2));
            Block(p + Vector3.forward + Vector3.up * .1f, new Vector3(4, .2f, .5f));
            Assert.IsTrue(Step(p, Vector3.forward, 2));
        }

        sealed class Contacts : MonoBehaviour
        {
            public int Count;
            void OnCollisionEnter(Collision c) => OnCollisionStay(c);
            void OnCollisionStay(Collision c)
            {
                if (c.contactCount == 0) return;
                Count++;
                var h = c.GetContact(0);
                TestContext.WriteLine($"chassis {h.thisCollider.name}/{h.otherCollider.name} {h.point - Offset}");
            }
        }

        [TestCase(733.7f, 362.4f, 0)]
        [TestCase(733.7f, 362.4f, 12)]
        [TestCase(697.8f, 377.8f, 0)]
        [TestCase(697.8f, 377.8f, 12)]
        public void Approach(float east, float north, int yaw)
        {
            LoadCollision();
            var gate = new Vector3(east, 0, north);
            var inner = Ground(gate + Outward * .05f);
            var outer = Ground(gate + Outward * 2.35f);
            Assert.AreEqual("concrete", inner.collider.name);
            Assert.AreEqual("concrete", outer.collider.name);
            TestContext.WriteLine($"outward 0.05..2.35 m grade={(outer.point.y-inner.point.y)*100/2.3f:F2}%");
            var approach = Quaternion.AngleAxis(yaw, Vector3.up) * Outward;
            var right = Vector3.Cross(Vector3.up, approach);
            int blocked = 0;
            foreach (float x in new[] { -1f, 0f, 1f })
            {
                var origin = gate + right * x + Vector3.up * (outer.point.y - .4f);
                // A vertical fence mesh may face either way.
                foreach (int sign in new[] { 1, -1 })
                {
                    var start = sign > 0 ? origin : origin + approach * 12;
                    bool found = false;
                    foreach (var hit in Physics.RaycastAll(start, sign * approach, 12))
                    {
                        if (hit.collider.name != "steel" || !hit.transform.IsChildOf(world.transform)) continue;
                        TestContext.WriteLine($"steel x={x} at {hit.point - Offset}");
                        found = true;
                        break;
                    }
                    if (found) { blocked++; break; }
                }
            }
            if (blocked == 3) Assert.Ignore("Excluded: steel crosses both wheel tracks and centre");
            Assert.Zero(blocked, "Partial obstruction, inspect access");
            foreach (float x in new[] { -1f, 1f })
                Assert.IsFalse(Step(gate + right*x + approach*7, -approach, 6.8f), "Wheel path step");

            truck = GrayboxTractorBuilder.Build(VehicleDataAsset.LoadDefault(), null, GrayboxMaterials.CreateRuntime());
            var startHit = Ground(gate + approach * 11);
            var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-approach, startHit.normal), startHit.normal);
            truck.ResetPose(startHit.point, rotation);
            CombinationPlacement.Tractor(truck.Model, startHit.point, rotation, out var pos, out var rot);
            truck.SetPose(pos, rot);
            truck.SetMoving(Speed, 0);
            var contacts = truck.gameObject.AddComponent<Contacts>();
            Physics.SyncTransforms();
            bool lost = false, arrived = false;
            for (int i = 0; i < 1200 && !arrived; i++)
            {
                float error = Speed - (float)truck.Model.SpeedForward;
                truck.Input = new DriverInput { Selector = GearSelector.Drive,
                    Throttle = Mathf.Clamp01(error), Brake = Mathf.Clamp01(-error) };
                truck.Tick(Dt);
                float front = float.MaxValue;
                foreach (var w in truck.Model.Wheels)
                {
                    var p = truck.transform.TransformPoint(w.HardpointLocal.ToUnity());
                    var hit = Ground(p);
                    float d = Vector3.Dot(p - gate, Outward);
                    front = Mathf.Min(front, d);
                    bool unloaded = !w.Contact || w.Fz <= 0;
                    if (i > 50 && unloaded) lost = true;
                    if (i % 5 == 0 || unloaded)
                        TestContext.WriteLine($"{i} {w.Name} {hit.point - Offset} {hit.collider.name} Fz={w.Fz:F0} contact={w.Contact}");
                }
                Physics.Simulate(Dt);
                if (truck.RoadContactPenetration > 0)
                {
                    TestContext.WriteLine($"underbody {truck.Body.position - Offset} penetration={truck.RoadContactPenetration}");
                    contacts.Count++;
                }
                arrived = front <= .5f;
            }
            Assert.IsTrue(arrived && !lost && contacts.Count == 0,
                $"front reached apron end={arrived}, unloaded={lost}, chassis={contacts.Count}");
        }
    }
}
#endif
