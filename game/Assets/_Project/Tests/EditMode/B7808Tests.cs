using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfShuttle;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses in grams and slot counts.
    public class B7808Tests
    {
        const CargoFit.Feature Ready = CargoFit.Feature.Pallets;

        [Test]
        public void ExactMassAndOrderAreRepeatable()
        {
            var queue = new[] { new Pallet("Z", 6), new Pallet("a", 4),
                new Pallet("A", 7), new Pallet("B", 5), new Pallet("C", 3) };
            var original = (Pallet[])queue.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Plan(Ready | CargoFit.Feature.Refrigeration, queue, 10, 4);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Outcome.Planned, result.Status);
                Assert.AreEqual(3, result.Trips.Count);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Trips[0]);
                CollectionAssert.AreEqual(new[] { "A" }, result.Trips[1]);
                CollectionAssert.AreEqual(new[] { "B", "C" }, result.Trips[2]);
                CollectionAssert.AreEqual(original, queue);
            }
        }

        [Test]
        public void SlotsAloneSplitTheQueue()
        {
            var queue = new[] { new Pallet("C", 1), new Pallet("B", 1), new Pallet("A", 1) };
            var result = Plan(Ready, queue, 10, 2);
            queue[0] = default;
            Assert.AreEqual(2, result.Trips.Count);
            CollectionAssert.AreEqual(new[] { "C", "B" }, result.Trips[0]);
            CollectionAssert.AreEqual(new[] { "A" }, result.Trips[1]);
        }

        [Test]
        public void MassSumCannotWrap()
        {
            var queue = new[] { new Pallet("A", long.MaxValue), new Pallet("B", 1) };
            var result = Plan(Ready, queue, long.MaxValue, int.MaxValue);
            Assert.AreEqual(2, result.Trips.Count);
            CollectionAssert.AreEqual(new[] { "A" }, result.Trips[0]);
            CollectionAssert.AreEqual(new[] { "B" }, result.Trips[1]);
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(Ready, new Pallet[0], 1, 1);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(0, result.Trips.Count);
        }

        [Test]
        public void LateOverweightPalletCancelsEverything()
        {
            var queue = new[] { new Pallet("A", 5), new Pallet("B", 4), new Pallet("C", 6) };
            var result = Plan(Ready, queue, 5, 1);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Trips);
        }

        [Test]
        public void InvalidDataTakesPriorityOverOverweight()
        {
            void Invalid(Pallet[] queue, long mass = 5, int slots = 2)
            {
                var result = Plan(Ready, queue, mass, slots);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Trips);
            }

            var valid = new[] { new Pallet("A", 1) };
            Invalid(null);
            Invalid(valid, 0);
            Invalid(valid, -1);
            Invalid(valid, 5, 0);
            Invalid(valid, 5, -1);
            Invalid(new[] { new Pallet(null, 1) });
            Invalid(new[] { new Pallet(" ", 1) });
            Invalid(new[] { new Pallet("A", 0) });
            Invalid(new[] { new Pallet("A", -1) });
            Invalid(new[] { new Pallet("A", 6), new Pallet("A", 2) });
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Plan(declared, null, 0, 0);
                Assert.AreEqual(expected, result.Verdict);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Trips);
            }

            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked(Ready | (CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }
    }
}
