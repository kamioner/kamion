using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1014Tests
    {
        // WORKING_VALUE
        [TestCase(10, 15, 15, 22.5, 7.5)]
        [TestCase(15, 10, 22.5, 15, -7.5)]
        [TestCase(0, 0, 0, 0, 0)]
        public void DifferenceIsMeasuredMinusPlanned(double plan, double measured,
            double expectedPlan, double expectedMeasured, double expectedDifference)
        {
            var result = ApproachVariance.Calculate(plan, measured, 25, 6m);
            Assert.AreEqual((decimal)expectedPlan, result.PlannedCostPln);
            Assert.AreEqual((decimal)expectedMeasured, result.MeasuredCostPln);
            Assert.AreEqual((decimal)expectedDifference, result.DifferencePln);
        }

        [Test]
        public void MissingOrInvalidMeasurementPreservesPlan()
        {
            foreach (var km in new double?[] { null, -1 })
            {
                var result = ApproachVariance.Calculate(10, km, 25, 6m);
                Assert.AreEqual(15m, result.PlannedCostPln);
                Assert.IsNull(result.MeasuredCostPln);
                Assert.IsNull(result.DifferencePln);
            }
        }

        [Test]
        public void MissingPlanPreservesMeasurement()
        {
            var result = ApproachVariance.Calculate(null, 10, 25, 6m);
            Assert.IsNull(result.PlannedCostPln);
            Assert.AreEqual(15m, result.MeasuredCostPln);
            Assert.IsNull(result.DifferencePln);
        }

        [Test]
        public void MissingConsumptionOrPricePreventsBothEstimates()
        {
            foreach (var result in new[]
            {
                ApproachVariance.Calculate(10, 15, null, 6m),
                ApproachVariance.Calculate(10, 15, 25, null)
            })
            {
                Assert.IsNull(result.PlannedCostPln);
                Assert.IsNull(result.MeasuredCostPln);
                Assert.IsNull(result.DifferencePln);
            }
        }
    }
}
