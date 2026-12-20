using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassRiserLiftBatches;

namespace Game.Tests.EditMode
{
    // Fictional lift and pallet data: WORKING_VALUE.
    public class B10908Tests
    {
        private const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        [Test]
        public void BothLimitsPreserveQueueAndRepeatExactly()
        {
            var queue = new[] { new Pallet("Z", 30000), new Pallet("a", 20000),
                new Pallet("A", 40000), new Pallet("B", 70000), new Pallet("C", 30000) };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Equipment, queue, 100000, 2);
                Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.Status, Is.EqualTo(Outcome.Complete));
                Assert.That(result.FirstImpossibleId, Is.Null);
                Assert.That(result.Batches.Count, Is.EqualTo(3));
                Assert.That(result.Batches[0].PalletIds, Is.EqualTo(new[] { "Z", "a" }));
                Assert.That(result.Batches[0].MassG, Is.EqualTo(50000));
                Assert.That(result.Batches[1].PalletIds, Is.EqualTo(new[] { "A" }));
                Assert.That(result.Batches[1].MassG, Is.EqualTo(40000));
                Assert.That(result.Batches[2].PalletIds, Is.EqualTo(new[] { "B", "C" }));
                Assert.That(result.Batches[2].MassG, Is.EqualTo(100000));
                Assert.That(queue, Is.EqualTo(original));
            }
        }

        [Test]
        public void SinglePalletExceedsEmptyLift()
        {
            var result = Plan(Equipment, new[] { new Pallet("P", 100001) }, 100000, 2);
            Assert.That(result.Status, Is.EqualTo(Outcome.Impossible));
            Assert.That(result.Batches, Is.Empty);
            Assert.That(result.FirstImpossibleId, Is.EqualTo("P"));
        }

        [Test]
        public void StopsAtFirstBlockedIdInQueueOrder()
        {
            var result = Plan(Equipment, new[] { new Pallet("B", 1), new Pallet("Z", 11),
                new Pallet("A", 12), new Pallet("C", 1) }, 10, 4);
            Assert.That(result.Status, Is.EqualTo(Outcome.Impossible));
            Assert.That(result.FirstImpossibleId, Is.EqualTo("Z"));
            Assert.That(result.Batches.Count, Is.EqualTo(1));
            Assert.That(result.Batches[0].PalletIds, Is.EqualTo(new[] { "B" }));
        }

        [Test]
        public void AdditionCannotWrap()
        {
            var result = Plan(Equipment, new[] { new Pallet("A", long.MaxValue),
                new Pallet("B", 1) }, long.MaxValue, int.MaxValue);
            Assert.That(result.Status, Is.EqualTo(Outcome.Complete));
            Assert.That(result.Batches.Count, Is.EqualTo(2));
            Assert.That(result.Batches[0].MassG, Is.EqualTo(long.MaxValue));
            Assert.That(result.Batches[1].MassG, Is.EqualTo(1));
        }

        [Test]
        public void EmptyQueueNeedsNoTrip()
        {
            var result = Plan(Equipment, new Pallet[0], 1, 1);
            Assert.That(result.Status, Is.EqualTo(Outcome.Complete));
            Assert.That(result.Batches, Is.Empty);
        }

        [Test]
        public void InvalidInputProducesNoPartialPlan()
        {
            void Invalid(Pallet[] queue, long capacity = 10, int slots = 2)
            {
                var result = Plan(Equipment, queue, capacity, slots);
                Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(result.Batches, Is.Null);
                Assert.That(result.FirstImpossibleId, Is.Null);
            }

            var valid = new[] { new Pallet("A", 1) };
            Invalid(null);
            Invalid(valid, 0);
            Invalid(valid, slots: -1);
            Invalid(new[] { new Pallet(null, 1) });
            Invalid(new[] { new Pallet(" ", 1) });
            Invalid(new[] { new Pallet("A", 0) });
            Invalid(new[] { new Pallet("A", -1) });
            Invalid(new[] { new Pallet("A", 11), new Pallet("A", 1) });
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Plan(declared, null, 0, 0);
                Assert.That(result.Fit, Is.EqualTo(expected));
                Assert.That(result.Status, Is.Null);
                Assert.That(result.Batches, Is.Null);
                Assert.That(result.FirstImpossibleId, Is.Null);
            }

            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }
    }
}
