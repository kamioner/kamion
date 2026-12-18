using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GelatoLots;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stock and simulation minutes.
    public class B6202Tests
    {
        private const F Both = F.Pallets | F.Refrigeration;

        [Test]
        public void EarliestFirstThenOrdinalAndPartialLastLot()
        {
            var lots = new[] {
                new Lot("later", "x", 10, 1460), new Lot("a", "x", 5, 1451),
                new Lot("Z", "x", 2, 1451), new Lot("first", "x", 1, 1450),
                new Lot("other", "y", 10, 1450), new Lot("short", "x", 10, 1449)
            };
            var original = (Lot[])lots.Clone();
            for (int i = 0; i < 2; i++)
            {
                var r = GelatoLots.Select(lots, "x", 4, 1439, 11, Both);
                Assert.AreEqual(V.Compatible, r.Fit);
                Assert.AreEqual(Outcome.Ready, r.Status);
                Assert.AreEqual(0, r.MissingCartons);
                Assert.AreEqual(3, r.Picks.Count);
                Assert.AreEqual("first", r.Picks[0].LotId);
                Assert.AreEqual(1, r.Picks[0].Cartons);
                Assert.AreEqual("Z", r.Picks[1].LotId);
                Assert.AreEqual(2, r.Picks[1].Cartons);
                Assert.AreEqual("a", r.Picks[2].LotId);
                Assert.AreEqual(1, r.Picks[2].Cartons);
                for (int j = 0; j < lots.Length; j++)
                    Assert.AreEqual(original[j], lots[j]);
            }
        }

        [Test]
        public void ShortageDiscardsAllPicks()
        {
            var lots = new[] { new Lot("A", "x", 2, 12), new Lot("B", "x", 7, 11),
                new Lot("C", "X", 9, 12), new Lot("D", "x", 0, 12) };
            var r = GelatoLots.Select(lots, "x", 5, 10, 2, Both);
            Assert.AreEqual(Outcome.Shortage, r.Status);
            Assert.AreEqual(3, r.MissingCartons);
            Assert.AreEqual(0, r.Picks.Count);
            Assert.AreEqual(2, lots[0].Cartons);
            Assert.AreEqual(5, GelatoLots.Select(new Lot[0], "x", 5, 10, 2, Both).MissingCartons);
        }

        [Test]
        public void ZeroReserveStillRequiresValidStock()
        {
            var lots = new[] { new Lot("expired", "x", 1, 10), new Lot("ok", "x", 1, 11) };
            var r = GelatoLots.Select(lots, "x", 1, 10, 0, Both);
            Assert.AreEqual(Outcome.Ready, r.Status);
            Assert.AreEqual("ok", r.Picks[0].LotId);
        }

        [Test]
        public void MaximumThresholdAndLargeStock()
        {
            var lots = new[] { new Lot("a", "x", int.MaxValue, long.MaxValue),
                new Lot("A", "x", int.MaxValue, long.MaxValue) };
            var r = GelatoLots.Select(lots, "x", int.MaxValue, long.MaxValue - 1, 1, Both);
            Assert.AreEqual(Outcome.Ready, r.Status);
            Assert.AreEqual(1, r.Picks.Count);
            Assert.AreEqual(int.MaxValue, r.Picks[0].Cartons);
        }

        [Test]
        public void InvalidInputIncludingOverflowAndDuplicateOutsideFlavor()
        {
            var good = new Lot("A", "x", 1, 20);
            var lots = new[] { good };
            void Invalid(Lot[] stock, string flavor = "x", int count = 1, long at = 0, long reserve = 1)
            {
                var r = GelatoLots.Select(stock, flavor, count, at, reserve, Both);
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.AreEqual(0, r.Picks.Count);
                Assert.AreEqual(0, r.MissingCartons);
            }
            Invalid(null);
            Invalid(lots, " ");
            Invalid(lots, count: 0);
            Invalid(lots, at: -1);
            Invalid(lots, reserve: -1);
            Invalid(lots, at: long.MaxValue);
            Invalid(new[] { good, new Lot("A", "y", 1, 20) });
            Invalid(new[] { new Lot(null, "x", 1, 20) });
            Invalid(new[] { new Lot("B", " x", 1, 20) });
            Invalid(new[] { new Lot("B", "x", -1, 20) });
            Invalid(new[] { new Lot("B", "x", 1, -1) });
        }

        [Test]
        public void FitPrecedesValidation()
        {
            void Blocked(F? declared, V expected)
            {
                var r = GelatoLots.Select(null, null, 0, -1, -1, declared);
                Assert.AreEqual(expected, r.Fit);
                Assert.AreEqual(Outcome.Blocked, r.Status);
                Assert.AreEqual(0, r.Picks.Count);
                Assert.AreEqual(0, r.MissingCartons);
            }
            Blocked(null, V.Unknown);
            Blocked((F)128, V.Unknown);
            Blocked(F.Pallets, V.Incompatible);
            Blocked(F.Refrigeration, V.Incompatible);
            Blocked(F.None, V.Incompatible);
        }
    }
}
