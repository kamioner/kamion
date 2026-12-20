using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsRecall;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests and identifiers.
    public class B7212Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Lot A = new Lot("A", "7");
        private static readonly Lot B = new Lot("B", "7");
        private static readonly Lot C = new Lot("A", "8");

        private static Crate Box(string id, params Line[] lines) => new Crate(id, lines);

        [Test]
        public void SealsKeepGoodUnitsWithEveryMatchingLot()
        {
            var crates = new[]
            {
                Box("b", new Line(B, 5), new Line(C, 2), new Line(A, 1)),
                Box("p", new Line(B, 9)),
                Box("Z", new Line(A, 3), new Line(B, 4)),
                Box("P", new Line(new Lot("a", "7"), 6))
            };
            var recalls = new[] { C, A };
            for (int run = 0; run < 2; run++)
            {
                var (status, result) = Evaluate(Pallets | CargoFit.Feature.Refrigeration, crates, recalls);
                Assert.That(status, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.CanDispatch, Is.True);
                Assert.That(result.ReleasedIds, Is.EqualTo(new[] { "P", "p" }));
                Assert.That(result.Held.Count, Is.EqualTo(2));
                Assert.That(result.Held[0].CrateId, Is.EqualTo("Z"));
                Assert.That(result.Held[0].Reasons, Is.EqualTo(new[] { A }));
                Assert.That(result.Held[0].GoodUnits, Is.EqualTo(4));
                Assert.That(result.Held[1].CrateId, Is.EqualTo("b"));
                Assert.That(result.Held[1].Reasons, Is.EqualTo(new[] { A, C }));
                Assert.That(result.Held[1].GoodUnits, Is.EqualTo(5));
                Assert.That(result.GoodUnitsHeld, Is.EqualTo(9));
                Assert.That(crates[0].Id, Is.EqualTo("b"));
                Assert.That(crates[0].Contents[0].Lot, Is.EqualTo(B));
                Assert.That(recalls[0], Is.EqualTo(C));
            }
        }

        [Test]
        public void SameCodeDifferentBatchAndEmptyRecallReleaseTheCrate()
        {
            var crates = new[] { Box("x", new Line(C, 1)) };
            foreach (var list in new[] { new[] { A }, Array.Empty<Lot>() })
            {
                var result = Evaluate(Pallets, crates, list).Result;
                Assert.That(result.Held, Is.Empty);
                Assert.That(result.GoodUnitsHeld, Is.Zero);
                Assert.That(result.ReleasedIds, Is.EqualTo(new[] { "x" }));
            }
        }

        [Test]
        public void NoDispatchStillExplainsAllHolds()
        {
            var crate = Box("x", new Line(B, 3), new Line(A, 1));
            var result = Evaluate(Pallets, new[] { crate }, new[] { B, A }).Result;
            Assert.That(result.CanDispatch, Is.False);
            Assert.That(result.Held[0].Reasons, Is.EqualTo(new[] { A, B }));
            Assert.That(result.GoodUnitsHeld, Is.Zero);
        }

        [Test]
        public void VehicleGatePrecedesManifestValidation()
        {
            foreach (var declaration in new CargoFit.Feature?[] { null, (CargoFit.Feature)8 })
            {
                var unknown = Evaluate(declaration, null, null);
                Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
                Assert.That(unknown.Result, Is.Null);
            }
            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.That(incompatible.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(incompatible.Result, Is.Null);
        }

        [Test]
        public void InvalidDefinitionsFailInsteadOfReturningPartialResults()
        {
            var line = new Line(A, 1);
            var box = Box("x", line);
            var crates = new[] { box };
            var list = new[] { A };
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, list));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, crates, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, crates, new[] { A, A }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, crates, new[] { new Lot(" ", "7") }));
            foreach (var invalid in new[]
            {
                null, Box("y"), Box("y", null), Box("x", line), Box(" ", line),
                Box("y", line, line), Box("y", new Line(new Lot("A", null), 1))
            })
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { box, invalid }, list));
            foreach (long count in new long[] { 0, -1 })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Evaluate(Pallets, new[] { Box("x", new Line(A, count)) }, list));
        }

        [Test]
        public void GoodUnitLimitCheckedWithinAndAcrossCrates()
        {
            var hit = new Line(A, 1);
            var max = new Line(B, long.MaxValue);
            var extra = new Line(C, 1);
            var full = Box("x", hit, max);
            var list = new[] { A };
            Assert.That(Evaluate(Pallets, new[] { full }, list).Result.GoodUnitsHeld, Is.EqualTo(long.MaxValue));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, new[] { Box("x", hit, max, extra) }, list));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, new[] { full, Box("y", hit, extra) }, list));
        }
    }
}
