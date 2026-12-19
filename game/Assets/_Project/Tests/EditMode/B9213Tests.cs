using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragRepairQuote;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional contract, PLN grosze and continuous simulation minutes.
    public class B9213Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Damage A = new Damage("A", 1441);

        [Test]
        public void FreightChangesWinnerAndTotalsFollowDamageOrder()
        {
            var result = Evaluate(Pallets, new[] { new Damage("B", 5), A }, new[]
            {
                new Offer("r", "A", Kind.Repair, 2, 100, 80),
                new Offer("x", "A", Kind.Replacement, 3, 140, 10),
                new Offer("b", "B", Kind.Repair, 4, 30, 20)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(2, result.Selected.Count);
            Assert.AreEqual("b", result.Selected[0].Id);
            Assert.AreEqual("x", result.Selected[1].Id);
            Assert.AreEqual(200L, result.TotalGr);
            Assert.AreEqual(0, result.UnresolvedIds.Count);
        }

        [Test]
        public void CheaperRepairOneMinuteLate()
        {
            var replacement = new Offer("x", "A", Kind.Replacement, 1441, 200, 30);
            var onTime = new Offer("r", "A", Kind.Repair, 1441, 100, 20);
            var late = new Offer("r", "A", Kind.Repair, 1442, 100, 20);
            var before = Evaluate(Pallets, new[] { A }, new[] { replacement, onTime });
            var after = Evaluate(Pallets, new[] { A }, new[] { replacement, late });
            Assert.AreEqual("r", before.Selected[0].Id);
            Assert.AreEqual(120L, before.TotalGr);
            Assert.AreEqual("x", after.Selected[0].Id);
            Assert.AreEqual(230L, after.TotalGr);
        }

        [Test]
        public void RepairThenOrdinalIdRegardlessOfOrder()
        {
            var x = new Offer("0", "A", Kind.Replacement, 0, 5, 0);
            var r = new Offer("a", "A", Kind.Repair, 1, 4, 1);
            var z = new Offer("Z", "A", Kind.Repair, 2, 3, 2);
            var offers = new[] { x, r, z };
            var first = Evaluate(Pallets, new[] { A }, offers);
            var repeat = Evaluate(Pallets, new[] { A }, offers);
            var reversed = Evaluate(Pallets, new[] { A }, new[] { z, r, x });
            Assert.AreEqual("Z", first.Selected[0].Id);
            Assert.AreEqual("Z", repeat.Selected[0].Id);
            Assert.AreEqual("Z", reversed.Selected[0].Id);
            Assert.AreEqual("0", offers[0].Id);
            Assert.AreEqual("a", offers[1].Id);
            Assert.AreEqual("Z", offers[2].Id);
        }

        [Test]
        public void MissingAndLateRemainUnresolved()
        {
            var result = Evaluate(Pallets, new[] { new Damage("Z", 0), A, new Damage("B", 1) },
                new[] { new Offer("a", "A", Kind.Repair, 0, 3, 1),
                        new Offer("b", "B", Kind.Repair, 2, 1, 1) });
            Assert.AreEqual(Outcome.Unresolved, result.Status);
            Assert.AreEqual(4L, result.TotalGr);
            Assert.AreEqual(1, result.Selected.Count);
            Assert.AreEqual(2, result.UnresolvedIds.Count);
            Assert.AreEqual("Z", result.UnresolvedIds[0]);
            Assert.AreEqual("B", result.UnresolvedIds[1]);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            var incompatible = Evaluate(CargoFit.Feature.None, new[] { A },
                new[] { new Offer("r", "A", Kind.Repair, 0, 1, 2) });
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            foreach (var result in new[] { unknown, incompatible })
            {
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.AreEqual(0, result.Selected.Count);
                Assert.AreEqual(0, result.UnresolvedIds.Count);
                Assert.AreEqual(0L, result.TotalGr);
            }
        }

        [Test]
        public void RejectsBadDefinitionsReferencesAndRanges()
        {
            var r = new Offer("r", "A", Kind.Repair, 0, 0, 0);
            var none = new Offer[0];
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A }, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A, A }, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A }, new[] { r, r }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Damage(" ", 0) }, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { new Damage("A", -1) }, none).Status);
            foreach (var bad in new[]
            {
                new Offer(null, "A", Kind.Repair, 0, 0, 0),
                new Offer("b", "a", Kind.Repair, 1500, 0, 0),
                new Offer("b", "A", (Kind)9, 0, 0, 0),
                new Offer("b", "A", Kind.Repair, -1, 0, 0),
                new Offer("b", "A", Kind.Repair, 0, -1, 0),
                new Offer("b", "A", Kind.Repair, 0, 0, -1),
                new Offer("b", "A", Kind.Repair, 0, long.MaxValue, 1)
            })
                Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { A }, new[] { r, bad }).Status);
        }

        [Test]
        public void SumOverflowDiscardsPartialPlan()
        {
            var max = new Offer("m", "A", Kind.Repair, 0, long.MaxValue, 0);
            var extra = new Offer("e", "B", Kind.Replacement, 0, 0, 1);
            var result = Evaluate(Pallets, new[] { A, new Damage("B", 0) }, new[] { max, extra });
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, new[] { A }, new[] { max }).TotalGr);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Selected.Count);
            Assert.AreEqual(0L, result.TotalGr);
        }
    }
}
