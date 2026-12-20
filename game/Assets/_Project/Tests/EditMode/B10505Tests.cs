using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoScaleSpan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament masses in grams.
    public class B10505Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersBothTiesOrdinallyAndKeepsShortages()
        {
            var result = Assign(Pallets | CargoFit.Feature.Refrigeration,
                new[] { ("heavy", 90000L), ("a", 60000L), ("Z", 60000L), ("light", 40000L) },
                new[] { ("a", 50000L, 65000L), ("old", 0L, 39000L), ("Z", 50000L, 65000L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, result.Plan.Pairs);
            CollectionAssert.AreEqual(new[] { "light", "heavy" }, result.Plan.Missing);
        }

        [Test]
        public void LeavesUniversalScaleForHeaviest()
        {
            var plan = Assign(Pallets, new[] { ("H", 100000L), ("L", 50000L) },
                new[] { ("A", 0L, 100000L), ("B", 50000L, 50000L) }).Plan;
            CollectionAssert.AreEqual(new[] { ("L", "B"), ("H", "A") }, plan.Pairs);
            Assert.IsEmpty(plan.Missing);
        }

        [Test]
        public void UsesEachScaleOnceEvenAtLongMax()
        {
            var plan = Assign(Pallets, new[] { ("B", long.MaxValue), ("A", long.MaxValue) },
                new[] { ("S", long.MaxValue, long.MaxValue) }).Plan;
            CollectionAssert.AreEqual(new[] { ("A", "S") }, plan.Pairs);
            CollectionAssert.AreEqual(new[] { "B" }, plan.Missing);
        }

        [Test]
        public void ChecksPalletsBeforeReadingInput()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var rejected = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var c = new[] { ("C", 1L) };
            var s = new[] { ("S", 0L, 1L) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, s));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, c, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 1L) }, s));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("C", 0L) }, s));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { c[0], c[0] }, s));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, c, new[] { s[0], s[0] }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, c, new[] { ("", 0L, 1L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, c, new[] { ("S", -1L, 1L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, c, new[] { ("S", 2L, 1L) }));
        }

        [Test]
        public void RepeatsWithoutMutatingInputs()
        {
            var c = new[] { ("B", 70000L), ("A", 60000L) };
            var s = new[] { ("Y", 70000L, 80000L), ("X", 0L, 60000L) };
            var first = Assign(Pallets, c, s).Plan;
            var second = Assign(Pallets, c, s).Plan;
            CollectionAssert.AreEqual(first.Pairs, second.Pairs);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
            CollectionAssert.AreEqual(new[] { ("B", 70000L), ("A", 60000L) }, c);
            CollectionAssert.AreEqual(new[] { ("Y", 70000L, 80000L), ("X", 0L, 60000L) }, s);
        }
    }
}
