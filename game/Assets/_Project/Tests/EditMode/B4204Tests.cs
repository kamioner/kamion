using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryStack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet dimensions, masses and capacities.
    public class B4204Tests
    {
        const CargoFit.Feature Freight = CargoFit.Feature.Pallets;

        [Test]
        public void ExactLimitsAndZeroCapacityAtTop()
        {
            var stack = new[] { new Pallet("B", 400, 90, 50), new Pallet("M", 300, 30, 20),
                new Pallet("T", 200, 20, 0) };
            var result = Check(Freight, 900, new[] { stack });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Fits, result.Status);
            Assert.AreEqual(900L, result.HeightsMm[0]);
            Assert.AreEqual(0, result.Overloads.Count);
            Assert.AreEqual("B", stack[0].Id);
            Assert.AreEqual("T", stack[2].Id);
        }

        [Test]
        public void AddsBothMassesAndOrdersEqualExcessByOrdinalId()
        {
            var result = Check(Freight, 900, new[] { new[] {
                new Pallet("Z", 400, 90, 45), new Pallet("a", 300, 30, 15),
                new Pallet("T", 200, 20, 0) } });
            Assert.AreEqual(Outcome.ExceedsLimits, result.Status);
            Assert.AreEqual(2, result.Overloads.Count);
            Assert.AreEqual(("Z", 5L), result.Overloads[0]);
            Assert.AreEqual(("a", 5L), result.Overloads[1]);
        }

        [Test]
        public void HeightAloneCanFailAndColumnsDoNotShareLoad()
        {
            var result = Check(Freight, 500, new[] {
                new[] { new Pallet("A", 500, 60, 0) },
                new[] { new Pallet("B", 300, 70, 10), new Pallet("C", 201, 10, 0) } });
            Assert.AreEqual(Outcome.ExceedsLimits, result.Status);
            Assert.AreEqual(500L, result.HeightsMm[0]);
            Assert.AreEqual(501L, result.HeightsMm[1]);
            Assert.AreEqual(0, result.Overloads.Count);
        }

        [Test]
        public void WideSumsPreserveBothViolations()
        {
            const int max = int.MaxValue;
            var result = Check(Freight, max, new[] { new[] { new Pallet("B", max, 1, 0),
                new Pallet("M", max, max, max), new Pallet("T", max, max, 0) } });
            Assert.AreEqual(Outcome.ExceedsLimits, result.Status);
            Assert.AreEqual(3L * max, result.HeightsMm[0]);
            Assert.AreEqual(("B", 2L * max), result.Overloads[0]);
        }

        [Test]
        public void MissingDeclarationSkipsValidation()
        {
            var result = Check(null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.AreEqual(0, result.HeightsMm.Count);
        }

        [Test]
        public void MissingPalletFeatureSkipsValidation()
        {
            var result = Check(CargoFit.Feature.None, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.AreEqual(0, result.Overloads.Count);
        }

        [Test]
        public void InvalidDefinitionsDiscardEarlierViolations()
        {
            var first = new[] { new Pallet("A", 2, 1, 0), new Pallet("B", 1, 1, 0) };
            var result = Check(Freight, 1, new[] { first, first });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.HeightsMm.Count);
            Assert.AreEqual(0, result.Overloads.Count);
            Assert.AreEqual(Outcome.InvalidData, Check(Freight, 0, new[] { first }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Freight, 1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Freight, 1, new Pallet[0][]).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Freight, 1, new Pallet[][] { null }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Freight, 1, new[] { new Pallet[0] }).Status);
        }

        [Test]
        public void InvalidPalletFields()
        {
            foreach (var pallet in new[] { default(Pallet), new Pallet("", 1, 1, 0),
                new Pallet(" ", 1, 1, 0), new Pallet("P", 0, 1, 0),
                new Pallet("P", 1, 0, 0), new Pallet("P", 1, 1, -1) })
                Assert.AreEqual(Outcome.InvalidData, Check(Freight, 1, new[] { new[] { pallet } }).Status);
        }
    }
}
