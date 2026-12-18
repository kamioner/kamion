using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GelatoOrders;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B6201Tests
    {
        // WORKING_VALUE: all sample windows, carton counts and capacities.
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;
        private static Order Row(string id = "a", string point = "P", string flavor = "F",
            long start = 1430, long end = 1450, long count = 2)
            => new Order(id, point, flavor, start, end, count);

        private static void Reject(Status expected, Order[] rows, long capacity = 10, Feature? fit = Both)
        {
            var result = Merge(rows, capacity, fit);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Groups.Count);
        }

        [Test]
        public void ReplayAndOrdinalOrder()
        {
            var rows = new[] { Row(), Row("Z", count: 3), Row(), Row("B", point: "Q") };
            var snapshot = (Order[])rows.Clone();
            var first = Merge(rows, 7, Both);
            Assert.AreEqual(Status.Success, first.Status);
            Assert.AreEqual(2, first.Groups.Count);
            Assert.AreEqual(Row("B", point: "Q"), first.Groups[0]);
            Assert.AreEqual(Row("Z", count: 5), first.Groups[1]);
            for (int i = 0; i < rows.Length; i++) Assert.AreEqual(snapshot[i], rows[i]);
            System.Array.Reverse(snapshot);
            foreach (var input in new[] { rows, snapshot })
            {
                var repeat = Merge(input, 7, Both);
                Assert.AreEqual(first.Status, repeat.Status);
                Assert.AreEqual(first.Groups.Count, repeat.Groups.Count);
                for (int i = 0; i < 2; i++) Assert.AreEqual(first.Groups[i], repeat.Groups[i]);
            }
        }

        [Test]
        public void SeparateKeysAndTouchingWindows()
        {
            var rows = new[] { Row(), Row("b", start: 1450, end: 1460), Row("c", end: 1460),
                Row("d", start: 1440), Row("e", flavor: "f"), Row("f", point: "p") };
            var result = Merge(rows, 12, Both);
            Assert.AreEqual(Status.Success, result.Status);
            Assert.AreEqual(rows.Length, result.Groups.Count);
            for (int i = 0; i < rows.Length; i++) Assert.AreEqual(rows[i], result.Groups[i]);
        }

        [Test]
        public void ConflictsRejectWholeTrip()
        {
            foreach (var conflict in new[] { Row(count: 1), Row(point: "Q"), Row(flavor: "G"),
                Row(start: 0), Row(end: 1451) })
                Reject(Status.InvalidData, new[] { Row(), Row("b"), conflict }, 1);
        }

        [Test]
        public void InvalidInputs()
        {
            Reject(Status.InvalidData, null);
            Reject(Status.InvalidData, new Order[0]);
            Reject(Status.InvalidData, new[] { Row() }, 0);
            foreach (var bad in new[] { Row(null), Row(" "), Row(point: ""), Row(flavor: null),
                Row(start: -1), Row(end: 1430), Row(end: 1429), Row(count: 0), Row(count: -1) })
                Reject(Status.InvalidData, new[] { bad });
        }

        [Test]
        public void CapacityAndOverflow()
        {
            Reject(Status.Infeasible, new[] { Row(), Row("b", point: "Q") }, 3);
            var max = Row(start: 0, end: long.MaxValue, count: long.MaxValue);
            var result = Merge(new[] { max, max }, long.MaxValue, Both);
            Assert.AreEqual(Status.Success, result.Status);
            Assert.AreEqual(max, result.Groups[0]);
            Reject(Status.InvalidData, new[] { max, Row("b", start: 0, end: long.MaxValue) }, long.MaxValue);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            Reject(Status.Unknown, null, fit: null);
            Reject(Status.Unknown, new[] { Row() }, fit: (Feature)8);
            Reject(Status.Incompatible, new[] { Row() }, fit: Feature.Pallets);
            Reject(Status.Incompatible, new[] { Row() }, fit: Feature.Refrigeration);
            Reject(Status.Incompatible, null, fit: Feature.None);
            Assert.AreEqual(Status.Success, Merge(new[] { Row() }, 2, Both).Status);
        }
    }
}
