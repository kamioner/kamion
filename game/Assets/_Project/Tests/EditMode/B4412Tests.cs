using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CeramicResupply;

namespace Game.Tests
{
    // WORKING_VALUE: all sample stock, routes and simulation times.
    public class B4412Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Stock(string id = "A", string batch = "P", int count = 4,
            long drive = 2, long ready = 0, long service = 3, long onward = 5,
            long firstMm = 1000000, long lastMm = 2000000)
            => new Warehouse(id, batch, count, drive, ready, service, onward, firstMm, lastMm);

        private static void Reject(Outcome expected, (Outcome Status, Delivery? Choice) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(false, result.Choice.HasValue);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Reject(Outcome.Unknown, Select(null, null, 0, -1, -1, null));
            Reject(Outcome.Incompatible, Select(CargoFit.Feature.None, null, 0, -1, -1, null));
            Reject(Outcome.InvalidData, Select(Pallets, null, 0, -1, -1, null));
        }

        [Test]
        public void WaitingAtNearWarehouseChangesWinnerWithoutReordering()
        {
            var near = Stock("Near", ready: 20);
            var far = Stock("Far", count: 6, drive: 8, firstMm: 5000000);
            var input = new[] { near, far };
            var result = Select(Pallets | CargoFit.Feature.LooseBulk, "P", 4, 10, 28, input);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("Far", result.Choice.Value.WarehouseId);
            Assert.AreEqual(26L, result.Choice.Value.ArrivalMinute);
            Assert.AreEqual(7000000L, result.Choice.Value.RouteMm);
            Assert.AreEqual(near, input[0]);
            Assert.AreEqual(far, input[1]);
            Assert.AreEqual(result, Select(Pallets, "P", 4, 10, 28, input));
        }

        [Test]
        public void DeadlineIncludesExactArrivalAfterWaiting()
        {
            var input = new[] { Stock(ready: 20), Stock("B", drive: 11) };
            Assert.AreEqual(28L, Select(Pallets, "P", 4, 10, 28, input).Choice.Value.ArrivalMinute);
            Reject(Outcome.NoSolution, Select(Pallets, "P", 4, 10, 27, input));
        }

        [Test]
        public void CannotPoolPartialStocksOrSubstituteBatch()
        {
            var input = new[] { Stock(count: 3), Stock("B", count: 1), Stock("C", "p") };
            Reject(Outcome.NoSolution, Select(Pallets, "P", 4, 10, 50, input));
            Reject(Outcome.NoSolution, Select(Pallets, "P", 4, 10, 50, new Warehouse[0]));
        }

        [Test]
        public void TiesUseBothLegsThenOrdinalIdInEitherOrder()
        {
            var a = Stock("A", firstMm: 1, lastMm: 4000000);
            var b = Stock("a", firstMm: 2000000, lastMm: 1000000);
            var c = Stock("Z");
            foreach (var input in new[] { new[] { a, b, c }, new[] { c, b, a } })
                Assert.AreEqual("Z", Select(Pallets, "P", 4, 10, 20, input).Choice.Value.WarehouseId);
        }

        [Test]
        public void InvalidRequest()
        {
            var input = new[] { Stock() };
            Reject(Outcome.InvalidData, Select(Pallets, " ", 4, 10, 20, input));
            Reject(Outcome.InvalidData, Select(Pallets, "P", 0, 10, 20, input));
            Reject(Outcome.InvalidData, Select(Pallets, "P", 4, -1, 20, input));
            Reject(Outcome.InvalidData, Select(Pallets, "P", 4, 10, 9, input));
            Reject(Outcome.InvalidData, Select(Pallets, "P", 4, 10, 20, null));
        }

        [Test]
        public void InvalidDefinitionAfterWinnerInvalidatesEntireSet()
        {
            foreach (var bad in new[] { Stock(), Stock(" "), Stock("B", null), Stock("B", count: -1),
                Stock("B", drive: -1), Stock("B", ready: -1), Stock("B", service: -1),
                Stock("B", onward: -1), Stock("B", firstMm: -1), Stock("B", lastMm: -1) })
                Reject(Outcome.InvalidData, Select(Pallets, "P", 4, 10, 20, new[] { Stock(), bad }));
        }

        [Test]
        public void RejectsOverflowButAcceptsExactLimit()
        {
            const long max = long.MaxValue;
            foreach (var bad in new[] { Stock(drive: max), Stock(ready: max),
                Stock(onward: max), Stock(firstMm: max) })
                Reject(Outcome.InvalidData, Select(Pallets, "P", 4, 10, max, new[] { bad }));

            var limit = Stock(ready: max - 8, firstMm: max - 2000000);
            var choice = Select(Pallets, "P", 4, 10, max, new[] { limit }).Choice.Value;
            Assert.AreEqual(max, choice.ArrivalMinute);
            Assert.AreEqual(max, choice.RouteMm);
        }
    }
}
