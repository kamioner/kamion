using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassStandSpanFit;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional stand and station heights in mm.
    public class B10905Tests
    {
        [Test]
        public void PartialPlanSkipsExpiredAndFutureStands()
        {
            var result = Assign(Pallets,
                new[] { ("high", 950, 1050), ("low", 700, 800), ("expired", 600, 650) },
                new[] { ("D", 1100), ("C", 950), ("B", 900), ("A", 800) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsFalse(result.Plan.Complete);
            CollectionAssert.AreEqual(new[] { ("A", "low"), ("C", "high") }, result.Plan.Pairs);
            CollectionAssert.AreEqual(new[] { "B", "D" }, result.Plan.MissingStationIds);
        }

        [Test]
        public void OnlyUniversalStandCanServeHigherStation()
        {
            var plan = Assign(Pallets, new[] { ("A", 700, 1100), ("Z", 800, 800) },
                new[] { ("upper", 1100), ("lower", 800) }).Plan;
            Assert.IsTrue(plan.Complete);
            CollectionAssert.AreEqual(new[] { ("lower", "Z"), ("upper", "A") }, plan.Pairs);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutMutatingInputs()
        {
            var stands = new[] { ("a", 750, 900), ("Z", 700, 900) };
            var stations = new[] { ("z", 800), ("a", 800), ("Z", 800) };
            var first = Assign(Pallets, stands, stations).Plan;
            var second = Assign(Pallets, stands, stations).Plan;
            CollectionAssert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, first.Pairs);
            CollectionAssert.AreEqual(new[] { "z" }, first.MissingStationIds);
            CollectionAssert.AreEqual(first.Pairs, second.Pairs);
            CollectionAssert.AreEqual(first.MissingStationIds, second.MissingStationIds);
            CollectionAssert.AreEqual(new[] { ("a", 750, 900), ("Z", 700, 900) }, stands);
            CollectionAssert.AreEqual(new[] { ("z", 800), ("a", 800), ("Z", 800) }, stations);
        }

        [Test]
        public void DeclarationPrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            var blocked = Assign(None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void InvalidDataThrowsBeforeAnyAssignment()
        {
            var s = new[] { ("S", 700, 900) };
            var p = new[] { ("P", 800) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, p));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, s, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { s[0], s[0] }, p));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, s, new[] { p[0], p[0] }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 700, 900) }, p));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, s, new[] { ((string)null, 800) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { ("S", 900, 700) }, p));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { ("S", 0, 900) }, p));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, s, new[] { ("P", -1) }));
        }

        [Test]
        public void ClosedMaximumDoesNotRequireAddingOne()
        {
            var plan = Assign(Pallets, new[] { ("S", 1, int.MaxValue) },
                new[] { ("P", int.MaxValue) }).Plan;
            CollectionAssert.AreEqual(new[] { ("P", "S") }, plan.Pairs);
        }
    }
}
