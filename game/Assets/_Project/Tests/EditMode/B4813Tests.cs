using System;
using Game.Gameplay;
using NUnit.Framework;
using C = Game.Gameplay.CandleConsign;
using K = Game.Gameplay.CandleConsign.Kind;
using Op = Game.Gameplay.CandleConsign.Operation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample quantities and simulation minutes.
    public class B4813Tests
    {
        private static readonly string[] Stalls = { "b", "A" };
        private static readonly string[] Variants = { "x", "X" };

        private static C.Result Run(params Op[] ops) =>
            C.Check(CargoFit.Feature.Pallets, Stalls, Variants, ops).Calculation;

        [Test]
        public void PalletsGateCalculation()
        {
            var unknown = C.Check(null, null, null, null);
            var missing = C.Check(CargoFit.Feature.None, null, null, null);
            var ok = C.Check(CargoFit.Feature.Pallets, Stalls, Variants, Array.Empty<Op>());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Calculation);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Calculation);
            Assert.AreEqual(CargoFit.Verdict.Compatible, ok.Status);
            Assert.AreEqual(0, ok.Calculation.Balances.Count);
        }

        [Test]
        public void ReturnRemainderAcrossMidnight()
        {
            var ops = new[] {
                new Op("z", 1439, "A", "X", K.Issue, 8),
                new Op("a", 1439, "A", "X", K.Sale, 3),
                new Op("r", 1440, "A", "X", K.Return, 5)
            };
            var copy = (Op[])ops.Clone();
            var result = Run(ops);
            Assert.IsNull(result.Rejected);
            Assert.AreEqual(("A", "X", 0L), result.Balances[0]);
            CollectionAssert.AreEqual(copy, ops);
        }

        [TestCase(K.Sale)]
        [TestCase(K.Return)]
        public void StopBeforeShortage(K action)
        {
            var failed = new Op("4", 2, "A", "X", action, 3);
            var result = Run(new Op("1", 0, "b", "X", K.Issue, 7),
                new Op("2", 0, "A", "x", K.Issue, 8),
                new Op("3", 1, "A", "X", K.Issue, 2), failed,
                new Op("5", 3, "A", "X", K.Issue, 9));
            Assert.AreEqual(failed, result.Rejected.Value);
            Assert.AreEqual(3, result.Balances.Count);
            Assert.AreEqual(("A", "X", 2L), result.Balances[0]);
            Assert.AreEqual(("A", "x", 8L), result.Balances[1]);
            Assert.AreEqual(("b", "X", 7L), result.Balances[2]);
        }

        [Test]
        public void ValidateDefinitionsAndEntireStream()
        {
            var first = new Op("1", 2, "A", "X", K.Sale, 1);
            Assert.AreEqual(first, Run(first).Rejected.Value);
            Assert.Throws<ArgumentException>(() => C.Check(CargoFit.Feature.Pallets,
                new[] { "A", "A" }, Variants, Array.Empty<Op>()));
            Assert.Throws<ArgumentException>(() => C.Check(CargoFit.Feature.Pallets,
                Stalls, new[] { " " }, Array.Empty<Op>()));
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentException>(() => Run(first, first));
            Assert.Throws<ArgumentException>(() => Run(first, new Op("2", 1, "A", "X", K.Issue, 1)));
            Assert.Throws<ArgumentException>(() => Run(new Op("", 0, "A", "X", K.Issue, 1)));
            Assert.Throws<ArgumentException>(() => Run(new Op("1", 0, "a", "X", K.Issue, 1)));
            Assert.Throws<ArgumentException>(() => Run(new Op("1", 0, "A", "y", K.Issue, 1)));
            Assert.Throws<ArgumentException>(() => Run(new Op("1", -1, "A", "X", K.Issue, 1)));
            Assert.Throws<ArgumentException>(() => Run(new Op("1", 0, "A", "X", K.Return, 0)));
            Assert.Throws<ArgumentException>(() => Run(new Op("1", 0, "A", "X", K.Sale, -1)));
            Assert.Throws<ArgumentException>(() => Run(new Op("1", 0, "A", "X", (K)99, 1)));
        }

        [Test]
        public void CheckOverflowPerPair()
        {
            var full = new Op("1", 0, "A", "X", K.Issue, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Run(full).Balances[0].Units);
            Assert.Throws<OverflowException>(() => Run(full, new Op("2", 1, "A", "X", K.Issue, 1)));
        }
    }
}
