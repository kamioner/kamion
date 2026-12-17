using System;
using Game.Gameplay;
using NUnit.Framework;
using Order = Game.Gameplay.CrateDeadlineLoad.Obligation;

namespace Game.Tests.EditMode
{
    public class B1909Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(3, 1, 0, 2, 0)]
        [TestCase(11, 3, 4, 0, 2)]
        public void DeadlineThenOrdinalId(int stock, int second, int third, int overdue, int free)
        {
            var input = new[]
            {
                new Order("C", "F", "K", 10, 4),
                new Order("a", "F", "K", 9, 3),
                new Order("Z", "F", "K", 9, 2),
                new Order("Z", "f", "K", 0, 7),
                new Order("Z", "F", "k", 0, 7)
            };
            var original = (Order[])input.Clone();
            var result = CrateDeadlineLoad.Calculate(Pallets, "F", "K", stock, 10, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Rows.Count);
            Assert.AreEqual("Z", result.Rows[0].Order.Id);
            Assert.AreEqual(2, result.Rows[0].Assigned);
            Assert.AreEqual("a", result.Rows[1].Order.Id);
            Assert.AreEqual(second, result.Rows[1].Assigned);
            Assert.AreEqual(overdue, result.Rows[1].Remaining);
            Assert.AreEqual("C", result.Rows[2].Order.Id);
            Assert.AreEqual(third, result.Rows[2].Assigned);
            Assert.AreEqual(0, result.Rows[2].Overdue);
            Assert.AreEqual(overdue, result.Overdue);
            Assert.AreEqual(free, result.Free);
            CollectionAssert.AreEqual(original, input);
        }

        [Test]
        public void BlockedBeforeReadingBalances()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, CargoFit.Feature.None, (CargoFit.Feature)8 })
            {
                var result = CrateDeadlineLoad.Calculate(feature, null, null, -1, -1, null);
                Assert.AreEqual(feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Status);
                Assert.IsEmpty(result.Rows);
                Assert.IsNull(result.Free);
                Assert.IsNull(result.Overdue);
            }
        }

        [Test]
        public void RejectsInvalidBalancesAndOverflow()
        {
            void Check(params Order[] orders) =>
                CrateDeadlineLoad.Calculate(Pallets, "F", "K", 0, 1, orders);

            var max = new Order("A", "F", "K", 0, long.MaxValue);
            Assert.Throws<ArgumentNullException>(() => Check(null));
            Assert.Throws<ArgumentException>(() => Check(max, max));
            Assert.Throws<ArgumentException>(() => Check(new Order(" ", "F", "K", 0, 1)));
            Assert.Throws<ArgumentException>(() => Check(new Order("A", "F", "K", -1, 1)));
            Assert.Throws<ArgumentException>(() => Check(new Order("A", "F", "K", 0, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CrateDeadlineLoad.Calculate(Pallets, "F", "K", -1, 1, new[] { max }));
            Assert.Throws<OverflowException>(() => Check(max, new Order("a", "F", "K", 0, 1)));
        }
    }
}
