using System;
using Game.Gameplay;
using NUnit.Framework;
using Cradle = Game.Gameplay.ShuttleRollCradle;
using Reason = Game.Gameplay.ShuttleRollCradle.Reason;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pallet, dimensions in mm and masses in g.
    public class B9608Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, int, int)[] Slots = { ("S", 200, 900), ("T", 180, 850) };
        static readonly (string, string, int, int, long)[] Rolls =
            { ("b", "S", 200, 900, 4000), ("A", "T", 170, 840, 5000) };

        [Test]
        public void ExactLimits()
        {
            var check = Cradle.Check(Pallets, "P", 1000, 10000, Slots, Rolls);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual(10000L, check.Result.GrossG);
            Assert.IsTrue(check.Result.Feasible);
            Assert.AreEqual(0, check.Result.Violations.Count);
        }

        [Test]
        public void TareAloneCrossesLimit()
        {
            var before = Cradle.Check(Pallets, "P", 0, 9999, Slots, Rolls).Result;
            Assert.AreEqual(9000L, before.GrossG);
            Assert.IsTrue(before.Feasible);
            var after = Cradle.Check(Pallets, "P", 1000, 9999, Slots, Rolls).Result;
            Assert.AreEqual(10000L, after.GrossG);
            Assert.IsFalse(after.Feasible);
            Assert.AreEqual(1, after.Violations.Count);
            Assert.AreEqual((Reason.GrossMass, "P", (string)null, (string)null), after.Violations[0]);
        }

        [Test]
        public void AllViolationsRepeatInOrdinalOrder()
        {
            var rolls = new[] { ("a", "S", 200, 901, 4000L), ("Z", "S", 201, 902, 5000L) };
            var first = Cradle.Check(Pallets, "P", 1, 9000, Slots, rolls).Result;
            var v = first.Violations;
            Assert.AreEqual(6, v.Count);
            Assert.AreEqual((Reason.SharedSlot, "P", "S", "Z"), v[0]);
            Assert.AreEqual((Reason.Diameter, "P", "S", "Z"), v[1]);
            Assert.AreEqual((Reason.Length, "P", "S", "Z"), v[2]);
            Assert.AreEqual((Reason.SharedSlot, "P", "S", "a"), v[3]);
            Assert.AreEqual((Reason.Length, "P", "S", "a"), v[4]);
            Assert.AreEqual((Reason.GrossMass, "P", (string)null, (string)null), v[5]);
            Assert.AreEqual(("a", "S", 200, 901, 4000L), rolls[0]);
            var again = Cradle.Check(Pallets, "P", 1, 9000, Slots, rolls).Result;
            CollectionAssert.AreEqual(v, again.Violations);
            Array.Reverse(rolls);
            CollectionAssert.AreEqual(v, Cradle.Check(Pallets, "P", 1, 9000, Slots, rolls).Result.Violations);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Cradle.Check(null, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = Cradle.Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void InvalidDataAndOverflow()
        {
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, " ", 0, 1, Slots, Rolls));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", -1, 1, Slots, Rolls));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", 0, 0, Slots, Rolls));
            Assert.Throws<ArgumentNullException>(() => Cradle.Check(Pallets, "P", 0, 1, null, Rolls));
            Assert.Throws<ArgumentNullException>(() => Cradle.Check(Pallets, "P", 0, 1, Slots, null));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", 0, 1, new[] { Slots[0], Slots[0] }, Rolls));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", 0, 1, new[] { ("S", 0, 900) }, Rolls));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", 0, 1, new[] { Slots[0] }, Rolls));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", 0, 1, Slots, new[] { Rolls[0], Rolls[0] }));
            Assert.Throws<ArgumentException>(() => Cradle.Check(Pallets, "P", 0, 1, Slots, new[] { ("R", "S", 1, 1, 0L) }));
            Assert.Throws<OverflowException>(() => Cradle.Check(Pallets, "P", long.MaxValue, long.MaxValue, Slots, Rolls));
        }
    }
}
