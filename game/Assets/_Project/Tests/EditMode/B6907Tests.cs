using System;
using System.Linq;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.FlaxOilYield;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses and rates for arithmetic tests.
    public class B6907Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly Rate[] Rates = { new Rate("a", 250), new Rate("B", 300) };
        private static readonly Portion[] Batch =
        {
            new Portion("a", 2), new Portion("B", 1003), new Portion("a", 2)
        };

        [Test]
        public void GroupsBeforeRoundingAndOrdersOrdinally()
        {
            var trip = Calculate(Pallets | Feature.Refrigeration, Batch, Rates);
            Assert.AreEqual(Verdict.Compatible, trip.Status);
            Assert.AreEqual("B,a", string.Join(",", trip.Output.MlByVariety.Keys));
            Assert.AreEqual(1L, trip.Output.MlByVariety["a"]);
            Assert.AreEqual(300L, trip.Output.MlByVariety["B"]);
            Assert.AreEqual(301L, trip.Output.TotalMl);
        }

        [Test]
        public void FractionsNeverCrossVarieties()
        {
            var portions = new[] { new Portion("a", 3), new Portion("B", 3) };
            var output = Calculate(Pallets, portions, Rates).Output;
            Assert.AreEqual(2, output.MlByVariety.Count);
            Assert.AreEqual(0L, output.TotalMl);
        }

        [Test]
        public void EmptyBatchHasNoRows()
        {
            var output = Calculate(Pallets, Array.Empty<Portion>(), Rates).Output;
            Assert.AreEqual(0, output.MlByVariety.Count);
            Assert.AreEqual(0L, output.TotalMl);
        }

        [Test]
        public void MissingRateRejectsWholeBatch()
        {
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Batch, new[] { Rates[1] }));
        }

        [Test]
        public void InvalidDefinitionsAndPortions()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, Rates));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Batch, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Batch, Rates.Concat(Rates)));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Batch, new[] { new Rate(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Portion(null, 1) }, Rates));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Portion(" a", 1) }, Rates));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Batch, new[] { new Rate("a", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Portion("a", -1) }, Rates));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Portion("a", 0) }, Rates));
        }

        [Test]
        public void UnknownDeclaration()
        {
            var trip = Calculate(null, Batch, Rates);
            Assert.AreEqual(Verdict.Unknown, trip.Status);
            Assert.IsNull(trip.Output);
        }

        [Test]
        public void IncompatibleDeclaration()
        {
            var trip = Calculate(Feature.LooseBulk, Batch, Rates);
            Assert.AreEqual(Verdict.Incompatible, trip.Status);
            Assert.IsNull(trip.Output);
        }

        [Test]
        public void CheckedMassVolumeAndTotal()
        {
            var max = new Portion("a", long.MaxValue);
            var rates = new[] { new Rate("a", 1000), new Rate("B", 1000) };
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, new[] { max }, rates).Output.TotalMl);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { max, Batch[0] }, rates));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { max }, new[] { new Rate("a", 1001) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { max, Batch[1] }, rates));
        }

        [Test]
        public void RepeatableWithoutChangingInputs()
        {
            var portions = Batch.ToArray();
            var rates = Rates.ToArray();
            var first = Calculate(Pallets, portions, rates).Output;
            var second = Calculate(Pallets, portions, rates).Output;
            Assert.IsTrue(first.MlByVariety.SequenceEqual(second.MlByVariety));
            Assert.AreEqual(first.TotalMl, second.TotalMl);
            Assert.IsTrue(Batch.SequenceEqual(portions));
            Assert.IsTrue(Rates.SequenceEqual(rates));
        }
    }
}
