using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenSealHold;

namespace Game.Tests
{
    // WORKING_VALUE: sample manifests for the laundry route.
    public sealed class B3711Tests
    {
        private const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        [Test]
        public void MixedLoadCountsWholePalletsInOrdinalOrder()
        {
            var lines = new[] { new Line("a", 3), new Line("Z", 2), new Line("a", 4) };
            var load = new[]
            {
                new Pallet("p", "S", "S", lines),
                new Pallet("P", "T", "t", new[] { new Line("a", 1), new Line("Z", 5) })
            };
            var result = Evaluate(Fit | CargoFit.Feature.Refrigeration, load);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual("Z,a", string.Join(",", result.ByKind.Keys));
            Assert.AreEqual(7L, result.ByKind["a"].Accepted);
            Assert.AreEqual(1L, result.ByKind["a"].Held);
            Assert.AreEqual(2L, result.ByKind["Z"].Accepted);
            Assert.AreEqual(5L, result.ByKind["Z"].Held);
            Assert.AreEqual("p", load[0].Id);
            Assert.AreEqual("a", lines[0].KindId);
            Assert.AreEqual(3, lines[0].Pieces);
        }

        [Test]
        public void RepeatedReadingHoldsEvenTheMatchInEitherOrder()
        {
            var first = new Pallet("1", "A", "A", new[] { new Line("x", 2) });
            var other = new Pallet("2", "B", "A", new[] { new Line("x", 3) });
            var valid = new Pallet("3", "a", "a", new[] { new Line("x", 7) });
            foreach (var load in new[] { new[] { first, other, valid }, new[] { valid, other, first } })
            {
                var sum = Evaluate(Fit, load).ByKind["x"];
                Assert.AreEqual(5L, sum.Held);
                Assert.AreEqual(7L, sum.Accepted);
            }
        }

        [Test]
        public void MissingReadingsCanHoldTheEntireLoad()
        {
            var lines = new[] { new Line("x", 1) };
            var result = Evaluate(Fit, new[]
            {
                new Pallet("1", "A", null, lines),
                new Pallet("2", "B", "", lines),
                new Pallet("3", "C", " ", lines)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3L, result.ByKind["x"].Held);
            Assert.AreEqual(0L, result.ByKind["x"].Accepted);
        }

        [Test]
        public void TotalsExceedIntRangeOnBothSides()
        {
            var lines = new[] { new Line("x", int.MaxValue), new Line("x", 1) };
            var sum = Evaluate(Fit, new[]
            {
                new Pallet("1", "A", "A", lines),
                new Pallet("2", "B", null, lines)
            }).ByKind["x"];
            Assert.AreEqual(2147483648L, sum.Accepted);
            Assert.AreEqual(2147483648L, sum.Held);
        }

        [Test]
        public void CargoGatePrecedesManifestAccess()
        {
            var unknown = Evaluate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.ByKind.Count);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Evaluate((CargoFit.Feature)8, null).Status);
            var blocked = Evaluate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.AreEqual(0, blocked.ByKind.Count);
            Assert.AreEqual(0, Evaluate(Fit, Array.Empty<Pallet>()).ByKind.Count);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Fit, null));
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenWhenHeld()
        {
            var lines = new[] { new Line("x", 1) };
            var p = new Pallet("1", "A", null, lines);
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, new[] { p, new Pallet("1", "B", null, lines) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, new[] { p, new Pallet("2", "A", null, lines) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, new[] { new Pallet(" ", "A", null, lines) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, new[] { new Pallet("1", "", null, lines) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, new[] { new Pallet("1", "A", null, null) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, new[] { new Pallet("1", "A", null, Array.Empty<Line>()) }));
        }

        [Test]
        public void RejectsInvalidLines()
        {
            Pallet[] Load(Line line) => new[] { new Pallet("1", "A", null, new[] { line }) };
            Assert.Throws<ArgumentException>(() => Evaluate(Fit, Load(new Line(null, 1))));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Fit, Load(new Line("x", 0))));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Fit, Load(new Line("x", -1))));
        }
    }
}
