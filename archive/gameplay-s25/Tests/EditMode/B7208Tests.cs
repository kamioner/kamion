using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsBins;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic quantities and capacities.
    public class B7208Tests
    {
        private readonly (string, long)[] codes = { ("A", 5), ("B", 3) };
        private readonly (string, string, long)[] one = { ("a", "A", 1) };

        [Test]
        public void PartialCodesNeedSeparateBins()
        {
            var r = Pack(F.Pallets | F.Refrigeration, 3, codes,
                new[] { ("a", "A", 1L), ("a", "B", 1L) });
            Assert.AreEqual(V.Compatible, r.Verdict);
            Assert.AreEqual(Status.Packed, r.State);
            Assert.AreEqual(2L, r.Result.Branches[0].Bins);
            Assert.AreEqual(1L, r.Result.Crates);
            Assert.AreEqual(1L, r.Result.FreeBins);
        }

        [Test]
        public void LastCrateExactlyFull()
        {
            var r = Pack(F.Pallets, 2, codes, new[] { ("a", "A", 6L), ("a", "B", 6L) }, 2);
            Assert.AreEqual(4L, r.Result.Branches[0].Bins);
            Assert.AreEqual(2L, r.Result.Crates);
            Assert.AreEqual(0L, r.Result.FreeBins);
        }

        [Test]
        public void BranchesStaySeparateAndRepeatInOrdinalOrder()
        {
            var lines = new[] { ("a", "B", 2L), ("Z", "B", 1L), ("a", "B", 1L) };
            for (int i = 0; i < 2; i++)
            {
                var plan = Pack(F.Pallets, 2, codes, lines).Result;
                Assert.AreEqual(2, plan.Branches.Count);
                Assert.AreEqual("Z", plan.Branches[0].Id);
                Assert.AreEqual("a", plan.Branches[1].Id);
                Assert.AreEqual(1L, plan.Branches[1].Crates);
                Assert.AreEqual(1L, plan.Branches[1].FreeBins);
                Assert.AreEqual(2L, plan.Crates);
                Assert.AreEqual(2L, plan.FreeBins);
                Assert.AreEqual(("a", "B", 2L), lines[0]);
                Assert.AreEqual(("Z", "B", 1L), lines[1]);
                Assert.AreEqual(("a", "B", 1L), lines[2]);
                Assert.AreEqual(("A", 5L), codes[0]);
                Assert.AreEqual(("B", 3L), codes[1]);
            }
        }

        [Test]
        public void CargoCheckedBeforeInputs()
        {
            foreach (var feature in new F?[] { null, (F)8, F.None, F.LooseBulk })
            {
                var r = Pack(feature, 0, null, null);
                Assert.AreEqual(feature == null || feature == (F)8 ? V.Unknown : V.Incompatible, r.Verdict);
                Assert.AreEqual(Status.CargoRejected, r.State);
                Assert.AreEqual(null, r.Result);
            }
        }

        [Test]
        public void StockShortageAndEmptyOrder()
        {
            var r = Pack(F.Pallets, 1, codes, one, 0);
            Assert.AreEqual(Status.Infeasible, r.State);
            Assert.AreEqual(null, r.Result);
            var empty = Pack(F.Pallets, 1, codes, new (string, string, long)[0], 0);
            Assert.AreEqual(0L, empty.Result.Crates);
            Assert.AreEqual(0L, empty.Result.FreeBins);
        }

        private static void Invalid((V Verdict, Status State, Plan Result) r)
        {
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.AreEqual(null, r.Result);
        }

        [Test]
        public void BadDefinitionsIdsAndRanges()
        {
            Invalid(Pack(F.Pallets, 1, null, one));
            Invalid(Pack(F.Pallets, 1, codes, null));
            Invalid(Pack(F.Pallets, 1, codes, one, -1));
            Invalid(Pack(F.Pallets, 1, new[] { ("A", 1L), ("A", 1L) }, one));
            Invalid(Pack(F.Pallets, 1, codes, new[] { ("a", "X", 1L) }));
            foreach (string id in new[] { null, "", " ", " A" })
            {
                Invalid(Pack(F.Pallets, 1, new[] { (id, 1L) }, one));
                Invalid(Pack(F.Pallets, 1, codes, new[] { (id, "A", 1L) }));
                Invalid(Pack(F.Pallets, 1, codes, new[] { ("a", id, 1L) }));
            }
            foreach (long n in new[] { 0L, -1L })
            {
                Invalid(Pack(F.Pallets, n, codes, one));
                Invalid(Pack(F.Pallets, 1, new[] { ("A", n) }, one));
                Invalid(Pack(F.Pallets, 1, codes, new[] { ("a", "A", n) }));
            }
        }

        [Test]
        public void LargeValuesAndOverflow()
        {
            const long max = long.MaxValue;
            var unit = new[] { ("A", 1L), ("B", 1L) };
            var big = ("a", "A", max);
            var plan = Pack(F.Pallets, 2, unit, new[] { big }).Result;
            Assert.AreEqual(max / 2 + 1, plan.Crates);
            Assert.AreEqual(1L, plan.FreeBins);
            Invalid(Pack(F.Pallets, 1, unit, new[] { big, ("a", "A", 1L) }));
            Invalid(Pack(F.Pallets, 1, unit, new[] { big, ("a", "B", 1L) }));
            Invalid(Pack(F.Pallets, 1, unit, new[] { big, ("b", "A", 1L) }));
            Invalid(Pack(F.Pallets, max, unit, new[] { ("a", "A", 1L), ("b", "A", 1L) }));
        }
    }
}
