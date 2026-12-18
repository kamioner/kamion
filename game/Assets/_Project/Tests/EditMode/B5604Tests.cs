using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StandRailCrate;

namespace Game.Tests.EditMode
{
    public class B5604Tests
    {
        // WORKING_VALUE: all fixture dimensions (mm), clearances (mm) and masses (g).
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Dimensions Bundle = new Dimensions(1000, 400, 200);

        private static Crate Box(string id, int l = 1020, int w = 420, int h = 220, long limit = 5000)
            => new Crate(id, new Dimensions(l, w, h), limit);

        private static void Expect(Outcome status, Crate[] boxes, string id = null,
            Orientation? placement = null, int gap = 10, long mass = 5000)
        {
            var answer = Select(Pallets, Bundle, mass, gap, boxes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Verdict);
            Assert.AreEqual(status, answer.Operation.Value.Status);
            Assert.AreEqual(id, answer.Operation.Value.CrateId);
            Assert.AreEqual(placement, answer.Operation.Value.Placement);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Select(null, default, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Operation);
            var flags = Select((CargoFit.Feature)9, Bundle, 5000, 10, new[] { Box("A") });
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Verdict);
            Assert.IsNull(flags.Operation);
            var blocked = Select(CargoFit.Feature.None, default, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Operation);
        }

        [Test]
        public void ExactClearanceAndMass()
        {
            Expect(Outcome.Selected, new[] { Box("A") }, "A", Orientation.Unrotated);
            Expect(Outcome.Selected, new[] { Box("B", 1000, 400, 200) }, "B", Orientation.Unrotated, 0);
        }

        [Test]
        public void OneUnitShortOnEachAxisOrOverweight()
        {
            Expect(Outcome.NoFit, new[] { Box("L", 1019), Box("W", w: 419),
                Box("H", h: 219), Box("G", limit: 4999) });
            Expect(Outcome.NoFit, new Crate[0]);
        }

        [Test]
        public void CannotTipOrSplitBundle()
        {
            Expect(Outcome.NoFit, new[] { Box("tip", 1020, 220, 420),
                Box("half1", 520), Box("half2", 520) });
        }

        [Test]
        public void MinimumVolumeWinsEvenWhenRotationRequired()
        {
            Expect(Outcome.Selected, new[] { Box("A", h: 221), Box("Z", 420, 1020),
                Box("B", 1019) }, "Z", Orientation.Rotated90);
        }

        [Test]
        public void BothOrientationsPreferStraight()
        {
            Expect(Outcome.Selected, new[] { Box("S", w: 1020) }, "S", Orientation.Unrotated);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesOrderIntact()
        {
            var boxes = new[] { Box("a"), Box("Z", 420, 1020) };
            Expect(Outcome.Selected, boxes, "Z", Orientation.Rotated90);
            Expect(Outcome.Selected, boxes, "Z", Orientation.Rotated90);
            Assert.AreEqual("a", boxes[0].Id);
            Assert.AreEqual("Z", boxes[1].Id);
            Expect(Outcome.Selected, new[] { boxes[1], boxes[0] }, "Z", Orientation.Rotated90);
        }

        [Test]
        public void InvalidCatalogEvenAfterMatch()
        {
            Expect(Outcome.InvalidData, null);
            Expect(Outcome.InvalidData, new[] { Box(null) });
            Expect(Outcome.InvalidData, new[] { Box(" ") });
            Expect(Outcome.InvalidData, new[] { Box("A"), Box("A", 1) });
            Expect(Outcome.InvalidData, new[] { Box("A"), Box("B", h: 0) });
            Expect(Outcome.InvalidData, new[] { Box("A", limit: -1) });
        }

        [Test]
        public void InvalidBundleOrClearance()
        {
            var boxes = new[] { Box("A") };
            Expect(Outcome.InvalidData, boxes, gap: -1);
            Expect(Outcome.InvalidData, boxes, mass: 0);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, default, 1, 0, boxes).Operation.Value.Status);
        }

        [Test]
        public void CheckedSpansAndVolume()
        {
            Expect(Outcome.InvalidData, new[] { Box("A") }, gap: int.MaxValue);
            Expect(Outcome.InvalidData, new[] { Box("A") }, gap: int.MaxValue / 2);
            Expect(Outcome.InvalidData, new[] { Box("A"), Box("B", int.MaxValue, int.MaxValue, 3) });
            Expect(Outcome.Selected, new[] { Box("A", 100000, 100000), Box("B") },
                "B", Orientation.Unrotated);
        }
    }
}
