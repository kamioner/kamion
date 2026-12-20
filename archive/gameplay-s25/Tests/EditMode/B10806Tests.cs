using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishHeaterPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional bookings and inventory.
    public class B10806Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PeaksAreIndependentAndRepeatable()
        {
            var stock = new[] { ("a", 9L), ("Z", 3L), ("B", 0L) };
            var rows = new[] {
                new Reservation("r2", "s2", "Z", 1440, 1500, 4),
                new Reservation("r1", "s1", "Z", 1430, 1450, 2),
                new Reservation("r3", "s3", "a", 1435, 1470, 7)
            };
            var original = (Reservation[])rows.Clone();
            var inventory = ((string, long)[])stock.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Pallets, stock, rows);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Status.DeliveryRequired, result.State);
                Assert.AreEqual(3, result.Plan.Count);
                var plan = result.Plan;
                Assert.AreEqual(("B", 0L, 0L), (plan[0].FuelId, plan[0].Peak, plan[0].ToDeliver));
                Assert.AreEqual(("Z", 6L, 3L), (plan[1].FuelId, plan[1].Peak, plan[1].ToDeliver));
                Assert.AreEqual(("a", 7L, 0L), (plan[2].FuelId, plan[2].Peak, plan[2].ToDeliver));
                CollectionAssert.AreEqual(original, rows);
                CollectionAssert.AreEqual(inventory, stock);
            }
        }

        [Test]
        public void ReturnPrecedesIssueEvenAtCountLimit()
        {
            var result = Calculate(Pallets, new[] { ("g", long.MaxValue) }, new[] {
                new Reservation("a", "s", "g", 1440, long.MaxValue, long.MaxValue),
                new Reservation("z", "s", "g", 0, 1440, long.MaxValue)
            });
            Assert.AreEqual(Status.Sufficient, result.State);
            Assert.AreEqual(long.MaxValue, result.Plan[0].Peak);
            Assert.AreEqual(0L, result.Plan[0].ToDeliver);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            var incompatible = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Status.Blocked, unknown.State);
            Assert.AreEqual(Status.Blocked, incompatible.State);
            Assert.IsNull(unknown.Plan);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void InvalidInputsNeverReturnPartialPlans()
        {
            void Invalid((string, long)[] stock, params Reservation[] rows)
            {
                var result = Calculate(Pallets, stock, rows);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.Plan);
            }

            var valid = new[] { ("g", 0L) };
            var first = new Reservation("x", "s", "g", 0, 2, long.MaxValue);
            Invalid(null);
            Invalid(valid, null);
            Invalid(new[] { (" ", 0L) });
            Invalid(new[] { ("g", -1L) });
            Invalid(new[] { ("g", 0L), ("g", 1L) });
            Invalid(valid, first, first);
            Invalid(valid, new Reservation("", "s", "g", 0, 1, 1));
            Invalid(valid, new Reservation("x", null, "g", 0, 1, 1));
            Invalid(valid, new Reservation("x", "s", "G", 0, 1, 1));
            Invalid(valid, new Reservation("x", "s", "g", -1, 1, 1));
            Invalid(valid, new Reservation("x", "s", "g", 1, 1, 1));
            Invalid(valid, new Reservation("x", "s", "g", 0, 1, 0));
            Invalid(valid, first, new Reservation("y", "t", "g", 1, 3, 1));
        }
    }
}
