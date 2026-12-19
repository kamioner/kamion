using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerMaps;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example schedules, quantities and identifiers.
    public class B8003Tests
    {
        const CargoFit.Feature Truck = CargoFit.Feature.Pallets;

        [Test]
        public void LastGroupGetsWholePack()
        {
            var result = Allocate(Truck, 5, new[] { ("v", "K", 3) },
                new[] { ("A", 10L, "v", "K", 10), ("B", 11L, "v", "K", 2) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(2, result.Issues.Count);
            Check(result.Issues[0], "A", 2, 0);
            Check(result.Issues[1], "B", 1, 0);
        }

        [Test]
        public void PartialSupplyRespectsStartTimeOrdinalAndExactVariant()
        {
            var stock = new[] { ("old", "K", 8), ("v", "k", 7), ("v", "K", 3) };
            var groups = new[] { ("0", 1450L, "v", "K", 1), ("a", 1439L, "v", "K", 8),
                ("Z", 1439L, "v", "K", 6), ("B", 1451L, "v", "k", 5) };
            for (int run = 0; run < 2; run++)
            {
                var result = Allocate(Truck, 5, stock, groups);
                Assert.AreEqual(Outcome.Shortage, result.Status);
                Assert.AreEqual(4, result.Issues.Count);
                Check(result.Issues[0], "Z", 2, 0);
                Check(result.Issues[1], "a", 1, 3);
                Check(result.Issues[2], "0", 0, 1);
                Check(result.Issues[3], "B", 1, 0);
                Assert.AreEqual(3, stock[2].Item3);
                Assert.AreEqual("0", groups[0].Item1);
            }
        }

        [Test]
        public void OnlyOldVersionMeansShortage()
        {
            var result = Allocate(Truck, 5, new[] { ("old", "K", 4) },
                new[] { ("G", 0L, "new", "K", 3) });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Check(result.Issues[0], "G", 0, 3);
        }

        [Test]
        public void LargeRoundedQuantityDoesNotOverflow()
        {
            var result = Allocate(Truck, int.MaxValue - 1, new[] { ("v", "K", int.MaxValue) },
                new[] { ("G", long.MaxValue, "v", "K", int.MaxValue) });
            Check(result.Issues[0], "G", 2, 0);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidInputProducesNoAllocation()
        {
            var s = ("v", "K", 2);
            var g = ("G", 0L, "v", "K", 1);
            Invalid(0, new[] { s }, new[] { g });
            Invalid(1, null, new[] { g });
            Invalid(1, new[] { s }, null);
            Invalid(1, new[] { s, s }, new[] { g });
            Invalid(1, new[] { s }, new[] { g, g });
            Invalid(1, new[] { ("v", "K", -1) }, new[] { g });
            Invalid(1, new[] { (" ", "K", 1) }, new[] { g });
            Invalid(1, new[] { s }, new[] { ("", 0L, "v", "K", 1) });
            Invalid(1, new[] { s }, new[] { ("G", -1L, "v", "K", 1) });
            Invalid(1, new[] { s }, new[] { ("G", 0L, "v", " ", 1) });
            Invalid(1, new[] { s }, new[] { ("G", 0L, "v", "K", 0) });
        }

        static void Invalid(int size, (string, string, int)[] stock,
            (string, long, string, string, int)[] groups)
        {
            var result = Allocate(Truck, size, stock, groups);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Issues);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Allocate(declared, 0, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Issues);
        }

        static void Check(Issue issue, string id, int packs, int missing)
        {
            Assert.AreEqual(id, issue.GroupId);
            Assert.AreEqual(packs, issue.Packs);
            Assert.AreEqual(missing, issue.MissingMaps);
        }
    }
}
