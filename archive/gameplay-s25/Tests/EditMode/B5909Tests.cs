using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeSiteSplit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders for a single batch.
    public class B5909Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Check(int stock, Order[] orders, int free, params int[] expected)
        {
            var original = (Order[])orders.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Allocate(Pallets | CargoFit.Feature.Refrigeration, stock, orders);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual(free, result.Split.Free);
                Assert.AreEqual(expected.Length, result.Split.Floors.Count);
                long accounted = free;
                for (int i = 0; i < original.Length; i++)
                {
                    var floor = result.Split.Floors[i];
                    Assert.AreEqual(original[i], orders[i]);
                    Assert.AreEqual(original[i].FloorId, floor.FloorId);
                    Assert.AreEqual(expected[i], floor.Assigned);
                    Assert.AreEqual(original[i].Cartons - expected[i], floor.Missing);
                    accounted += floor.Assigned;
                }
                Assert.AreEqual((long)stock, accounted);
            }
        }

        [Test]
        public void LargestRemainderBeatsFirstId()
        {
            Check(6, new[] { new Order("A", 5), new Order("B", 3), new Order("C", 2) },
                0, 3, 2, 1);
        }

        [Test]
        public void LastCartonUsesOrdinalId()
        {
            var lower = new Order("a", 3);
            var upper = new Order("Z", 3);
            Check(3, new[] { lower, upper }, 0, 1, 2);
            Check(3, new[] { upper, lower }, 0, 2, 1);
        }

        [Test]
        public void ZeroDemandLeavesStockFree()
        {
            Check(5, Array.Empty<Order>(), 5);
            Check(5, new[] { new Order("A", 0) }, 5, 0);
        }

        [Test]
        public void StockBoundaries()
        {
            var orders = new[] { new Order("A", 0), new Order("B", 2) };
            Check(0, orders, 0, 0, 0);
            Check(2, orders, 0, 0, 2);
            Check(7, orders, 5, 0, 2);
        }

        [Test]
        public void WideSumAndProduct()
        {
            const int max = int.MaxValue;
            Check(max, new[] { new Order("B", max), new Order("A", max) },
                0, max / 2, max / 2 + 1);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Allocate(declared, -1, null);
                Assert.AreEqual(declared == CargoFit.Feature.None ?
                    CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Split);
            }
        }

        [Test]
        public void RejectsInvalidData()
        {
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, -1, Array.Empty<Order>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 0, new[] { new Order("A", -1) }));
            foreach (string id in new[] { null, "", " " })
                Assert.Throws<ArgumentException>(() => Allocate(Pallets, 0, new[] { new Order(id, 0) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 0,
                new[] { new Order("A", 0), new Order("A", 1) }));
        }
    }
}
