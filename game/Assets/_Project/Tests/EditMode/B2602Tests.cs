using Game.Gameplay;
using Band = Game.Gameplay.DairySetpoint.TemperatureRange;
using Status = Game.Gameplay.DairySetpoint.Status;
using Feature = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2602Tests
    {
        // WORKING_VALUE: synthetic inputs in tenths of a degree Celsius.
        const Feature Full = Feature.Pallets | Feature.Refrigeration;
        static readonly Band Unit = new Band("unit", 0, 50);

        [Test]
        public void EquipmentTakesPriority()
        {
            Verify(Status.Unknown, null, 0, default,
                null);
            Verify(Status.Incompatible, Feature.Pallets, 0, default,
                null);
        }

        [Test]
        public void SingleSharedPoint()
        {
            Verify(Status.Success, Full, 55, Unit,
                new[] { new Band("mleko", 20, 40), new Band("ser", 40, 60) }, 40, "ser", 40, "mleko", 40);
        }

        [Test]
        public void NearestSetting()
        {
            Verify(Status.Success, Full, 12, Unit,
                new[] { new Band("ser", 20, 80) }, 20, "ser", 20, "unit", 50);
            Verify(Status.Success, Full, 31, Unit,
                new[] { new Band("ser", 20, 80) }, 31, "ser", 20, "unit", 50);
            Verify(Status.Success, Full, 79, Unit,
                new[] { new Band("ser", 20, 80) }, 50, "ser", 20, "unit", 50);
        }

        [Test]
        public void ConflictUsesOrdinalId()
        {
            Verify(Status.Conflict, Full, 30, Unit,
                new[] { new Band("Z", 51, 60), new Band("a", 51, 60) }, null, "Z", 51, "unit", 50);
            Verify(Status.Conflict, Full, 30, Unit,
                new[] { new Band("a", 51, 60), new Band("Z", 51, 60) }, null, "Z", 51, "unit", 50);
        }

        [Test]
        public void ExtremeValues()
        {
            Verify(Status.Success, Full, int.MinValue, new Band("unit", int.MinValue, int.MaxValue),
                new[] { new Band("ser", int.MaxValue, int.MaxValue) }, int.MaxValue, "ser", int.MaxValue, "ser", int.MaxValue);
        }

        [Test]
        public void InvalidInputs()
        {
            Verify(Status.InvalidInput, Full, 30, Unit,
                null);
            Verify(Status.InvalidInput, Full, 30, Unit,
                new Band[0]);
            Verify(Status.InvalidInput, Full, 30, Unit,
                new[] { new Band("ser", 51, 60), new Band("x", 3, 2) });
            Verify(Status.InvalidInput, Full, 30, Unit,
                new[] { default(Band) });
            Verify(Status.InvalidInput, Full, 30, Unit,
                new[] { new Band("unit", 1, 2) });
            Verify(Status.InvalidInput, Full, 30, new Band("unit", 5, 4),
                new[] { new Band("ser", 1, 2) });
        }

        static void Verify(Status expected, Feature? declared, int current, Band unit,
            Band[] products, int? target = null, string lower = null, int? min = null,
            string upper = null, int? max = null)
        {
            var result = DairySetpoint.Check(declared, current, unit, products);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(target, result.Setpoint);
            Assert.AreEqual(lower, result.Lower?.Id);
            Assert.AreEqual(min, result.Lower?.Min);
            Assert.AreEqual(upper, result.Upper?.Id);
            Assert.AreEqual(max, result.Upper?.Max);
        }
    }
}
