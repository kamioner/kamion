using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueLedger;
using static Game.Gameplay.PaneRescueLedger.Operation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fixture prices, quantities, fees and times. Threshold 3 per D102.
    public class B7915Tests
    {
        private const CargoFit.Feature Fit = CargoFit.Feature.Pallets;
        private static Delivery D(string id, string client = "Z", long fee = 100) =>
            new Delivery(id, client, true, fee);

        [Test]
        public void MidnightAndRepeatability()
        {
            var definitions = new[] { D("b"), D("a", "Z", 500) };
            var history = new[] { Fuel(0, 2), Payment(1439, "a"), Payment(1440, "b"),
                Fuel(1440, 1), Payment(2880, "a"), Fuel(4320, 3) };
            for (int i = 0; i < 2; i++)
            {
                var result = Settle(Fit, 201, 3, definitions, history);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                var days = result.Result.Days;
                Assert.AreEqual(3, days.Count);
                Assert.AreEqual(0L, days[0].Number);
                Assert.AreEqual(500L, days[0].RevenueGrosze);
                Assert.AreEqual(402L, days[0].FuelGrosze);
                Assert.AreEqual(98L, days[0].NetGrosze);
                Assert.AreEqual(1L, days[1].Number);
                Assert.AreEqual(100L, days[1].RevenueGrosze);
                Assert.AreEqual(-101L, days[1].NetGrosze);
                Assert.AreEqual(3L, days[2].Number);
                Assert.AreEqual(-603L, days[2].NetGrosze);
                Assert.AreEqual(0, result.Result.Eligible.Count);
                Assert.AreEqual("b", definitions[0].Id);
                Assert.AreEqual("b", history[2].DeliveryId);
            }
        }

        [Test]
        public void TwoClientsAcrossDaysInEventOrder()
        {
            var definitions = new[] { D("a"), D("b"), D("c"), D("d"), D("A", "A"),
                D("B", "A"), D("C", "A"), new Delivery("x", "Z", false, 100), D("unpaid") };
            var history = new[] { Payment(0, "x"), Payment(1440, "a"), Payment(1441, "A"),
                Payment(1442, "a"), Payment(1443, "b"), Payment(1444, "B"),
                Payment(2880, "c"), Payment(2880, "C"), Payment(2881, "d") };
            var report = Settle(Fit, 201, 3, definitions, history).Result;
            Assert.AreEqual(2, report.Days.Count);
            Assert.AreEqual(400L, report.Days[0].RevenueGrosze);
            Assert.AreEqual(300L, report.Days[1].RevenueGrosze);
            Assert.AreEqual(2, report.Eligible.Count);
            Assert.AreEqual(("Z", 2880L), report.Eligible[0]);
            Assert.AreEqual(("A", 2880L), report.Eligible[1]);
        }

        [Test]
        public void EmptyHistoryAndConfiguredThreshold()
        {
            var definitions = new[] { D("a") };
            var empty = Settle(Fit, 1, 1, definitions, Array.Empty<Operation>()).Result;
            Assert.AreEqual(0, empty.Days.Count);
            Assert.AreEqual(0, empty.Eligible.Count);
            var paid = Settle(Fit, 1, 1, definitions, new[] { Payment(long.MaxValue, "a") }).Result;
            Assert.AreEqual(("Z", long.MaxValue), paid.Eligible[0]);
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Settle(null, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Settle(CargoFit.Feature.None, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
            var invalid = Settle((CargoFit.Feature)8, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
        }

        [Test]
        public void InvalidDefinitionsAndSettings()
        {
            var ops = Array.Empty<Operation>();
            var defs = new[] { D("a") };
            Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 3, null, ops));
            Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 3, defs, null));
            Assert.Catch<ArgumentException>(() => Settle(Fit, 0, 3, defs, ops));
            Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 0, defs, ops));
            Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 3, new[] { D("a"), D("a") }, ops));
            foreach (var bad in new[] { D(null), D(" a"), D("a", " "), D("a", "Z", 0) })
                Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 3, new[] { bad }, ops));
        }

        [Test]
        public void InvalidHistory()
        {
            var defs = new[] { D("a") };
            foreach (var bad in new[] { Payment(0, "A"), Payment(0, null), Fuel(-1, 2),
                Fuel(0, 0), Fuel(0, -1), default(Operation) })
                Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 3, defs, new[] { bad }));
            Assert.Catch<ArgumentException>(() => Settle(Fit, 1, 3, defs,
                new[] { Payment(1, "a"), Payment(0, "a") }));
        }

        [Test]
        public void CheckedAmounts()
        {
            var defs = new[] { D("a", "Z", long.MaxValue), D("b") };
            Assert.Throws<OverflowException>(() => Settle(Fit, 2, 3, defs,
                new[] { Fuel(0, long.MaxValue) }));
            Assert.Throws<OverflowException>(() => Settle(Fit, 1, 3, defs,
                new[] { Fuel(0, long.MaxValue), Fuel(0, 1) }));
            Assert.Throws<OverflowException>(() => Settle(Fit, 1, 3, defs,
                new[] { Payment(0, "a"), Payment(0, "b") }));
            var report = Settle(Fit, 1, 3, defs,
                new[] { Payment(0, "a"), Payment(1440, "b") }).Result;
            Assert.AreEqual(long.MaxValue, report.Days[0].NetGrosze);
        }
    }
}
