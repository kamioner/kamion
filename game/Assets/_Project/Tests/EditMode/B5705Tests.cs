using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneCrateSlots;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample diameters (mm) and masses (g).
    public class B5705Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void FirstFitPreservesBothOrdersAndInputs()
        {
            var slots = new[] { ("Z", 200, 6000L), ("Y", 220, 4000L),
                ("B", 220, 6000L), ("A", 220, 6000L) };
            var balls = new[] { ("z", 220, 6000L), ("a", 220, 5000L),
                ("b", 220, 5000L), ("c", 200, 6000L), ("d", 221, 1000L) };
            var originalSlots = slots.Clone();
            var originalBalls = balls.Clone();
            for (int run = 0; run < 2; run++)
            {
                var (status, result) = Pack(Pallets | Feature.Refrigeration, 500, 30000, slots, balls);
                Assert.AreEqual(Verdict.Compatible, status);
                Assert.AreEqual(17500L, result.GrossG);
                Assert.AreEqual(new[] { ("z", "B"), ("a", "A"), ("c", "Z") }, result.Assignments);
                Assert.AreEqual(new[] { ("b", Refusal.NoSuitableSlot), ("d", Refusal.NoSuitableSlot) },
                    result.Refusals);
                Assert.AreEqual(originalSlots, slots);
                Assert.AreEqual(originalBalls, balls);
            }
        }

        [Test]
        public void TareAloneExcludesHeavyBallAndExactLimitFits()
        {
            var slots = new[] { ("S", 220, 6000L) };
            var balls = new[] { ("H", 220, 6000L), ("L", 220, 5999L) };
            var result = Pack(Pallets, 501, 6500, slots, balls).Packing;
            Assert.AreEqual(new[] { ("H", Refusal.GrossLimit) }, result.Refusals);
            Assert.AreEqual(new[] { ("L", "S") }, result.Assignments);
            Assert.AreEqual(6500L, result.GrossG);
            var lighter = Pack(Pallets, 500, 6500, slots, balls).Packing;
            Assert.AreEqual(new[] { ("H", "S") }, lighter.Assignments);
            Assert.AreEqual(6500L, lighter.GrossG);
        }

        [Test]
        public void RunningGrossCannotWrap()
        {
            var slots = new[] { ("A", 1, long.MaxValue), ("a", 1, 1L) };
            var balls = new[] { ("X", 1, long.MaxValue), ("x", 1, 1L) };
            var result = Pack(Pallets, 0, long.MaxValue, slots, balls).Packing;
            Assert.AreEqual(long.MaxValue, result.GrossG);
            Assert.AreEqual(new[] { ("X", "A") }, result.Assignments);
            Assert.AreEqual(new[] { ("x", Refusal.GrossLimit) }, result.Refusals);
        }

        [Test]
        public void NoSlotsIsFeasibleInput()
        {
            var result = Pack(Pallets, 1, 10, Array.Empty<(string, int, long)>(),
                new[] { ("B", 1, 1L) }).Packing;
            Assert.AreEqual(1L, result.GrossG);
            Assert.AreEqual(0, result.Assignments.Count);
            Assert.AreEqual(new[] { ("B", Refusal.NoSuitableSlot) }, result.Refusals);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            CheckGate(null, Verdict.Unknown);
            CheckGate((Feature)8, Verdict.Unknown);
            CheckGate(Feature.None, Verdict.Incompatible);
            CheckGate(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void CheckGate(Feature? declared, Verdict expected)
        {
            var result = Pack(declared, -1, 0, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Packing);
        }

        [Test]
        public void InvalidCrateOrMissingListThrows()
        {
            var valid = new[] { ("v", 1, 1L) };
            Assert.Throws<ArgumentNullException>(() => Pack(Pallets, 0, 1, null, valid));
            Assert.Throws<ArgumentNullException>(() => Pack(Pallets, 0, 1, valid, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, -1, 1, valid, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, 0, 0, valid, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, 2, 1, valid, valid));
        }

        [Test]
        public void ValidateEntireListsEvenWhenCrateIsFull()
        {
            var valid = new[] { ("v", 1, 1L) };
            foreach (string id in new[] { null, "", " ", "v" })
            {
                var bad = new[] { ("v", 1, 1L), (id, 1, 1L) };
                Assert.Throws<ArgumentException>(() => Pack(Pallets, 1, 1, bad, valid));
                Assert.Throws<ArgumentException>(() => Pack(Pallets, 1, 1, valid, bad));
            }
            foreach (var item in new[] { ("x", 0, 1L), ("x", -1, 1L), ("x", 1, 0L), ("x", 1, -1L) })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, 1, 1, new[] { item }, valid));
                Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, 1, 1, valid, new[] { item }));
            }
        }
    }
}
