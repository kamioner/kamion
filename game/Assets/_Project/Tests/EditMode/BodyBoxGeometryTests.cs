using System.IO;
using Game.Editor.Build;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using Json = Game.Editor.Setup.TruckAssetBuilder.Json;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0228: one geometry source. The body boxes of the physics definitions (JSON, shipped in VehicleDataAsset) feed the
    /// runner's chassis-ground contact and the tractor-trailer contact of the coupling solver; the graybox builders still make
    /// their own PhysX BoxColliders from TractorDimensions / TrailerDimensions. This test keeps both in step: every
    /// ground-flagged box has a collider of the same name, centre and size, and the coupling-only mudguard boxes match the
    /// graybox mudguards. It also checks that the parsed definition reaches the coupling contact (JsonUtility path).
    /// </summary>
    public class BodyBoxGeometryTests
    {
        const float Tol = 1e-4f;

        static Vector3 V(Vec3 v) => new Vector3((float)v.x, (float)v.y, (float)v.z);

        static void AssertColliders(Transform root, BodyBoxDefinition[] boxes)
        {
            var cols = root.Find("Colliders");
            Assert.IsNotNull(cols, "Colliders child missing");
            int ground = 0;
            foreach (var b in boxes)
            {
                if (!b.ground) continue;
                ground++;
                var t = cols.Find(b.name);
                Assert.IsNotNull(t, $"collider '{b.name}' missing");
                var bc = t.GetComponent<BoxCollider>();
                Assert.IsNotNull(bc, $"'{b.name}' has no BoxCollider");
                Assert.Less((t.localPosition + bc.center - V(b.center)).magnitude, Tol, $"{b.name} centre");
                Assert.Less((bc.size - V(b.size)).magnitude, Tol, $"{b.name} size");
            }
            Assert.AreEqual(ground, cols.GetComponentsInChildren<BoxCollider>(true).Length, "collider count");
        }

        [Test]
        public void TractorColliders_MatchDefinitionBodyBoxes()
        {
            var data = VehicleDataAsset.LoadDefault();
            var body = GrayboxTractorBuilder.Build(data, null, null);
            try
            {
                var boxes = data.Vehicle.bodyBoxes;
                Assert.Greater(boxes.Length, 0, "tractor definition has no bodyBoxes");
                AssertColliders(body.transform, boxes);
                foreach (var b in boxes)
                {
                    if (b.ground || !b.name.StartsWith("Mudguard")) continue;
                    var m = body.transform.Find("Chassis/" + b.name);
                    Assert.IsNotNull(m, $"graybox {b.name} missing");
                    Assert.Less((m.localPosition - V(b.center)).magnitude, Tol, $"{b.name} centre");
                    Assert.Less((m.localScale - V(b.size)).magnitude, Tol, $"{b.name} size");
                }
            }
            finally { Object.DestroyImmediate(body.gameObject); }
        }

        [Test]
        public void TrailerColliders_MatchDefinitionBodyBoxes()
        {
            var data = VehicleDataAsset.LoadDefault();
            Assume.That(data.HasTrailer, "default data asset has no trailer");
            var trailer = GrayboxTrailerBuilder.Build(data, null, null);
            try
            {
                Assert.Greater(data.Trailer.bodyBoxes.Length, 0, "trailer definition has no bodyBoxes");
                AssertColliders(trailer.transform, data.Trailer.bodyBoxes);
            }
            finally { Object.DestroyImmediate(trailer.gameObject); }
        }

        sealed class FlatGround : IGroundQuery
        {
            public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
            {
                hit = new GroundHit { Point = new Vec3(origin.x, 0, origin.z), Normal = Vec3.Up, Distance = origin.y };
                return origin.y >= 0 && origin.y <= maxDistance;
            }
        }

        [Test]
        public void RoadContact_UsesGroundBoxes_ProducesMoment_AndResetsBetweenSteps()
        {
            var solver = new CompliantBodyContact(new[]
            {
                new BodyBoxDefinition { center = new Vec3(0, 0.48, 2), size = new Vec3(1, 1, 1) },
                new BodyBoxDefinition { center = new Vec3(0, 0.48, -2), size = new Vec3(1, 1, 1), ground = false },
            });
            var ground = new FlatGround();
            var state = new ChassisState { Rotation = Quat.Identity };
            Mat3 inverse = Mat3.Diagonal(0.001, 0.001, 0.001);
            Assert.AreEqual(8, solver.CornerCount);
            Assert.IsTrue(solver.FindContacts(state, 1000, inverse, 0.01, ground));
            solver.Solve(0.01, -Vec3.Up, Vec3.Zero);
            Assert.Greater(solver.Force.y, 0);
            Assert.AreEqual(-solver.Force.y * 2, solver.Torque.x, solver.Force.y * 0.5);
            Assert.AreEqual(0.02, solver.MaxPenetration, 1e-9);

            state.Position = state.CenterOfMassWorld = Vec3.Up;
            Assert.IsFalse(solver.FindContacts(state, 1000, inverse, 0.01, ground));
            Assert.AreEqual(Vec3.Zero, solver.Force);
            Assert.AreEqual(Vec3.Zero, solver.Torque);
            Assert.AreEqual(0, solver.MaxPenetration);
        }

        /// <summary>The parsed definitions give the coupling contact its geometry and the jackknife limit of ADR 0228 (117.1 deg).</summary>
        [Test]
        public void CouplingContact_FromParsedDefinitions()
        {
            var data = VehicleDataAsset.LoadDefault();
            Assume.That(data.HasTrailer, "default data asset has no trailer");
            var combo = new CombinationModel(data.CreateModel(), data.CreateTrailer(), true);
            Assert.IsTrue(combo.FifthWheel.Contact.HasGeometry);
            double deg = CouplingContact.FirstContactArticulationDeg(data.Vehicle, data.Trailer);
            Assert.That(deg, Is.InRange(117.0, 117.25));
        }

        /// <summary>
        /// Review P1 (s22 #113), JsonUtility path: the trailer's coupling outline is the art model's rounded front (coupling-only
        /// boxes BodyCoupling + Nose), the graybox Body box is ground-only, and the
        /// steering-feedback contact smoothing (ADR 0228 x ADR 0263) is parsed.
        /// </summary>
        [Test]
        public void TrailerCouplingOutline_AndFeedbackSmoothing_FromParsedDefinitions()
        {
            var data = VehicleDataAsset.LoadDefault();
            Assume.That(data.HasTrailer, "default data asset has no trailer");
            double swing = 0;
            int coupling = 0;
            foreach (var b in data.Trailer.bodyBoxes)
            {
                if (b.name == "Body") { Assert.IsTrue(b.ground); Assert.IsFalse(b.coupling); }
                if (!b.coupling) continue;
                coupling++;
                double zf = b.center.z + b.size.z / 2, hx = b.size.x / 2;
                if (zf > 0) swing = System.Math.Max(swing, System.Math.Sqrt(zf * zf + hx * hx));
            }
            Assert.AreEqual(4, coupling, "BodyCoupling, Nose, Beams, RearUnderrun");
            string manifestPath = Path.Combine(EditorTools.RepoRoot, "art-source/truck/trailer/export/trailer_manifest.json");
            var manifest = Json.Obj(Json.Parse(File.ReadAllText(manifestPath)));
            double artSwing = Json.Num(Json.Obj(manifest["measured"])["front_swing"]);
            // The coupling boxes round one coordinate of each front corner down to the millimetre.
            Assert.That(swing, Is.InRange(artSwing - 0.001, artSwing), "coupling outline matches the current trailer export");
            Assert.That(data.Vehicle.steering.contactFeedbackLagS, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(data.Vehicle.steering.contactFeedbackHoldS, Is.EqualTo(0.5).Within(1e-9));
        }
    }
}
