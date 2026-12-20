using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Model = Game.Gameplay.PuppetPropCrateSlots;
using Rule = Game.Gameplay.PuppetPropCrateSlots.Rule;

namespace Game.Tests.EditMode
{
    public class B11007Tests
    {
        // WORKING_VALUE: fictional travelling theatre, mm and g.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, int, int)[] Slots = { ("S", 500, 20), ("T", 400, 30) };
        static readonly (string, string, int, int, long)[] Props =
            { ("b", "T", 400, 30, 600), ("A", "S", 500, 20, 300) };

        [Test]
        public void ExactLimits()
        {
            var check = Model.Check(Pallets, "C", 100, 1000, Slots, Props);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual(1000L, check.Result.GrossG);
            Assert.IsTrue(check.Result.Fits);
        }

        [Test]
        public void TareAloneTipsBalance()
        {
            var result = Model.Check(Pallets, "C", 101, 1000, Slots, Props).Result;
            Assert.AreEqual(1001L, result.GrossG);
            Assert.IsTrue(!result.Fits);
            Assert.AreEqual((Rule.GrossMass, "C", (string)null), result.Violations.Single());
        }

        [Test]
        public void AllViolationsRepeatWithoutReorderingInput()
        {
            var rows = new[] { ("a", "S", 500, 21, 600L), ("Z", "S", 501, 22, 300L) };
            var original = rows.ToArray();
            var first = Model.Check(Pallets, "C", 101, 1000, Slots, rows).Result;
            var expected = new[] {
                (Rule.Length, "Z", "S"), (Rule.Thickness, "Z", "S"),
                (Rule.Thickness, "a", "S"), (Rule.Occupied, "a", "S"),
                (Rule.GrossMass, "C", (string)null)
            };
            Assert.IsTrue(expected.SequenceEqual(first.Violations));
            Assert.IsTrue(original.SequenceEqual(rows));
            var again = Model.Check(Pallets, "C", 101, 1000, Slots, rows.Reverse().ToArray()).Result;
            Assert.IsTrue(first.Violations.SequenceEqual(again.Violations));
            Assert.AreEqual(first.GrossG, again.GrossG);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Model.Check(null, null, -1, 0, null, null);
            var missing = Model.Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void RejectMalformedManifest()
        {
            Assert.Throws<ArgumentException>(() => Model.Check(Pallets, " ", 0, 1, Slots, Props));
            Assert.Throws<ArgumentException>(() => Model.Check(Pallets, "C", 0, 1, Slots.Concat(Slots).ToArray(), Props));
            Assert.Throws<ArgumentException>(() => Model.Check(Pallets, "C", 0, 1, Slots, Props.Concat(Props).ToArray()));
            Assert.Throws<ArgumentException>(() => Model.Check(Pallets, "C", 0, 1, Slots, new[] { ("A", "s", 1, 1, 1L) }));
            Assert.Throws<ArgumentException>(() => Model.Check(Pallets, "C", 0, 1, Slots, new[] { ("A", "S", 0, 1, 1L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Model.Check(Pallets, "C", -1, 1, Slots, Props));
            Assert.Throws<OverflowException>(() => Model.Check(Pallets, "C", long.MaxValue, 1, Slots, Props));
        }
    }
}
