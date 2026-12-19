using Game.Gameplay;
using NUnit.Framework;
using K = Game.Gameplay.KilnTileRelease;
using R = Game.Gameplay.KilnTileRelease.Release;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and absolute minutes.
    public class B7107Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void StableMaximumAcrossMidnightAndOrdinalTies()
        {
            var order = new[] { "a", "Z", "B" };
            var input = new[] { new R("a", 1450), new R("X", 2000), new R("B", 8), new R("Z", 1450) };
            var original = (R[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var r = K.Evaluate(P | CargoFit.Feature.Refrigeration, order, input);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
                Assert.AreEqual(K.State.Ready, r.Status);
                Assert.AreEqual(1450L, r.PickupMinute);
                CollectionAssert.AreEqual(new[] { original[2], original[3], original[0] }, r.Events);
            }
            CollectionAssert.AreEqual(new[] { "a", "Z", "B" }, order);
            CollectionAssert.AreEqual(original, input);
        }

        [Test]
        public void FullMinuteRangeAndCaseSensitiveIds()
        {
            var first = new R("A", 0);
            var last = new R("a", long.MaxValue);
            Assert.AreEqual(0L, K.Evaluate(P, new[] { "A" }, new[] { first }).PickupMinute);
            var r = K.Evaluate(P, new[] { "A", "a" }, new[] { last, first });
            Assert.AreEqual(long.MaxValue, r.PickupMinute);
            CollectionAssert.AreEqual(new[] { first, last }, r.Events);
        }

        [Test]
        public void MissingReleaseBlocksEntireOrder()
        {
            Blocked(K.State.MissingRelease, new[] { "A" }, new R[0]);
            Blocked(K.State.MissingRelease, new[] { "A", "B" }, new[] { new R("A", 1), new R("X", 2) });
        }

        [Test]
        public void RejectsMalformedOrdersAndDefinitions()
        {
            var order = new[] { "A" };
            var valid = new[] { new R("A", 1) };
            const K.State bad = K.State.InvalidData;
            Blocked(bad, null, valid);
            Blocked(bad, new string[0], valid);
            Blocked(bad, order, null);
            Blocked(bad, new[] { "A", "A" }, valid);
            Blocked(bad, order, new[] { valid[0], new R("A", 2) });
            Blocked(bad, order, new[] { new R("X", 1), new R("X", 1) });
            Blocked(bad, order, new[] { new R("A", -1) });
            foreach (string id in new[] { null, "", " ", " A", "A " })
            {
                Blocked(bad, new[] { id }, valid);
                Blocked(bad, order, new[] { new R(id, 1) });
            }
        }

        private static void Blocked(K.State expected, string[] order, R[] releases)
        {
            var r = K.Evaluate(P, order, releases);
            Assert.AreEqual(expected, r.Status);
            Assert.IsNull(r.PickupMinute);
            Assert.IsEmpty(r.Events);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Gate(null, CargoFit.Verdict.Unknown);
            Gate((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Gate(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Gate(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void Gate(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var r = K.Evaluate(declared, null, null);
            Assert.AreEqual(expected, r.Fit);
            Assert.AreEqual(K.State.NotEvaluated, r.Status);
            Assert.IsNull(r.PickupMinute);
            Assert.IsEmpty(r.Events);
        }
    }
}
