using System;
using NUnit.Framework;
using static Game.Gameplay.DetourLamps;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs and counts.
    public class B7003Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void LocalSurplusStaysWithCrewAndBaseServesQueue()
        {
            var result = Allocate(Pallets | Feature.LooseBulk,
                new[] { new Stock("red", 5), new Stock("Blue", 4) },
                new[] {
                    new Request("L", "red", 2, 8),
                    new Request("Z", "red", 5, 2),
                    new Request("A", "red", 4, 0),
                    new Request("A", "Blue", 3, 1)
                });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var rows = result.Result.Allocations;
            Assert.AreEqual(4, rows.Count);
            Assert.AreEqual((0, 0), (rows[0].Issued, rows[0].Shortage));
            Assert.AreEqual(("Z", 3, 0), (rows[1].Request.CrewId, rows[1].Issued, rows[1].Shortage));
            Assert.AreEqual(("A", 2, 2), (rows[2].Request.CrewId, rows[2].Issued, rows[2].Shortage));
            Assert.AreEqual((2, 0), (rows[3].Issued, rows[3].Shortage));
            Assert.AreEqual(new Stock("Blue", 2), result.Result.Remaining[0]);
            Assert.AreEqual(new Stock("red", 0), result.Result.Remaining[1]);
        }

        [Test]
        public void MissingTypeCannotBorrowOtherStock()
        {
            var plan = Allocate(Pallets, new[] { new Stock("A", 9) },
                new[] { new Request("Z", "a", 6, 1) }).Result;
            Assert.AreEqual((0, 5), (plan.Allocations[0].Issued, plan.Allocations[0].Shortage));
            Assert.AreEqual(1, plan.Remaining.Count);
            Assert.AreEqual(new Stock("A", 9), plan.Remaining[0]);
        }

        [Test]
        public void LimitsDoNotRequireSummingDemand()
        {
            const int max = int.MaxValue;
            var rows = Allocate(Pallets, new[] { new Stock("t", max) },
                new[] { new Request("A", "t", 0, max), new Request("B", "t", max, 0),
                    new Request("C", "t", max, 0) }).Result.Allocations;
            Assert.AreEqual(0, rows[0].Issued);
            Assert.AreEqual(max, rows[1].Issued);
            Assert.AreEqual(max, rows[2].Shortage);
        }

        [Test]
        public void NoPlanWithoutConfirmedPallets()
        {
            var stock = new[] { new Stock("t", 1) };
            var queue = new[] { new Request("A", "t", 1, 0) };
            var unknown = Allocate(null, stock, queue);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var flags = Allocate((Feature)128 | Pallets, stock, queue);
            Assert.AreEqual(Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Result);
            var rejected = Allocate(Feature.Refrigeration, stock, queue);
            Assert.AreEqual(Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void InvalidInputsAreErrors()
        {
            var s = Array.Empty<Stock>();
            var q = Array.Empty<Request>();
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, q));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, s, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new Stock[1], q));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, s, new[] { new Request(" ", "t", 0, 0) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, s, new[] { new Request("A", " t", 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { new Stock("t", -1) }, q));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, s, new[] { new Request("A", "t", -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, s, new[] { new Request("A", "t", 0, -1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Stock("t", 0), new Stock("t", 1) }, q));
            Assert.Throws<ArgumentException>(() => Allocate(null, s,
                new[] { new Request("A", "t", 1, 0), new Request("A", "t", 2, 1) }));
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var stock = new[] { new Stock("a", 3), new Stock("Z", 0) };
            var queue = new[] { new Request("Z", "a", 2, 1), new Request("A", "a", 2, 0) };
            var first = Allocate(Pallets, stock, queue).Result;
            var second = Allocate(Pallets, stock, queue).Result;
            Assert.AreEqual(first.Allocations, second.Allocations);
            Assert.AreEqual(first.Remaining, second.Remaining);
            Assert.AreEqual(new Stock("Z", 0), first.Remaining[0]);
            Assert.AreEqual(new Stock("a", 3), stock[0]);
            Assert.AreEqual(new Request("Z", "a", 2, 1), queue[0]);
        }
    }
}
