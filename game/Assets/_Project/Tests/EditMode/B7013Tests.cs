using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DetourCollect;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet masses and capacities.
    public class B7013Tests
    {
        [Test]
        public void SkipsHeavyPalletAndFitsLaterRequestExactly()
        {
            var input = new[] { new Pallet("Z", 6), new Pallet("B", 5), new Pallet("A", 4) };
            var result = Select(Feature.Pallets | Feature.Refrigeration, 10, 2, input);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var plan = result.Result;
            Assert.AreEqual(3, plan.Decisions.Count);
            Assert.AreEqual((input[0], Shortage.None), plan.Decisions[0]);
            Assert.AreEqual((input[1], Shortage.Mass), plan.Decisions[1]);
            Assert.AreEqual((input[2], Shortage.None), plan.Decisions[2]);
            Assert.AreEqual(0L, plan.RemainingMassG);
            Assert.AreEqual(0, plan.RemainingSlots);
        }

        [Test]
        public void ReportsEveryShortageAfterLastSlot()
        {
            var input = new[] { new Pallet("a", 3), new Pallet("b", 1), new Pallet("c", 8) };
            var plan = Select(Feature.Pallets, 10, 1, input).Result;
            Assert.AreEqual(Shortage.Slots, plan.Decisions[1].Reason);
            Assert.AreEqual(Shortage.Mass | Shortage.Slots, plan.Decisions[2].Reason);
            Assert.AreEqual(7L, plan.RemainingMassG);
            Assert.AreEqual(0, plan.RemainingSlots);
        }

        [Test]
        public void ZeroCapacityIsValid()
        {
            var plan = Select(Feature.Pallets, 0, 0, new[] { new Pallet("a", 1) }).Result;
            Assert.AreEqual(Shortage.Mass | Shortage.Slots, plan.Decisions[0].Reason);
            Assert.AreEqual(0, Select(Feature.Pallets, 0, 0, Array.Empty<Pallet>()).Result.Decisions.Count);
        }

        [Test]
        public void DoesNotSumUnboundedRequestedMass()
        {
            var input = new[] { new Pallet("A", long.MaxValue), new Pallet("a", 1) };
            var plan = Select(Feature.Pallets, long.MaxValue, int.MaxValue, input).Result;
            Assert.AreEqual(Shortage.None, plan.Decisions[0].Reason);
            Assert.AreEqual(Shortage.Mass, plan.Decisions[1].Reason);
            Assert.AreEqual(int.MaxValue - 1, plan.RemainingSlots);
            Assert.AreEqual(0L, plan.RemainingMassG);
        }

        [Test]
        public void NoPlanWithoutConfirmedPalletSupport()
        {
            var input = new[] { new Pallet("A", 1) };
            var unknown = Select(null, 1, 1, input);
            var invalidBits = Select((Feature)128, 1, 1, input);
            var incompatible = Select(Feature.None, 1, 1, input);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(Verdict.Unknown, invalidBits.Status);
            Assert.IsNull(invalidBits.Result);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsInvalidCapacityAndMass()
        {
            var empty = Array.Empty<Pallet>();
            Assert.Throws<ArgumentNullException>(() => Select(Feature.Pallets, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Feature.Pallets, -1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Feature.Pallets, 0, -1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Feature.Pallets, 0, 0, new[] { new Pallet("A", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Feature.Pallets, 0, 0, new[] { new Pallet("A", -1) }));
        }

        [Test]
        public void RejectsBadIdsEvenAfterFillingTruck()
        {
            var a = new Pallet("A", 1);
            Assert.Throws<ArgumentException>(() => Select(Feature.Pallets, 1, 1, new[] { a, default(Pallet) }));
            Assert.Throws<ArgumentException>(() => Select(Feature.Pallets, 1, 1, new[] { a, new Pallet(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Select(Feature.Pallets, 1, 1, new[] { a, new Pallet(" A", 1) }));
            Assert.Throws<ArgumentException>(() => Select(Feature.Pallets, 1, 1, new[] { a, a }));
            Assert.Throws<ArgumentException>(() => Select(Feature.Pallets, 1, 1, new[] { a, new Pallet("A", 2) }));
        }

        [Test]
        public void RepeatsInRequestOrderWithoutChangingInput()
        {
            var input = new[] { new Pallet("z", 2), new Pallet("a", 2) };
            var original = (Pallet[])input.Clone();
            var first = Select(Feature.Pallets, 3, 2, input).Result;
            var second = Select(Feature.Pallets, 3, 2, input).Result;
            Assert.AreEqual(original, input);
            Assert.AreEqual((original[0], Shortage.None), first.Decisions[0]);
            Assert.AreEqual((original[1], Shortage.Mass), first.Decisions[1]);
            Assert.AreEqual(first.Decisions, second.Decisions);
            Assert.AreEqual(first.RemainingMassG, second.RemainingMassG);
            Assert.AreEqual(first.RemainingSlots, second.RemainingSlots);
        }
    }
}
