using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyTare;

namespace Game.Tests
{
    // WORKING_VALUE: all sample weights are in grams.
    public class B4103Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1299, -101, false)]
        [TestCase(1300, -100, true)]
        [TestCase(1400, 0, true)]
        [TestCase(1500, 100, true)]
        [TestCase(1501, 101, false)]
        public void Weigh(long gross, long delta, bool accepted)
        {
            var buckets = new[] { new Bucket("b", 120), new Bucket("B", 80) };
            var r = Check(Pallets | CargoFit.Feature.Refrigeration, gross, 200, buckets, 1000, 100);
            Assert.AreEqual(accepted ? Status.Accepted : Status.Rejected, r.State);
            Assert.AreEqual(accepted, r.Accepted);
            Assert.AreEqual(1000 + delta, r.NetGrams);
            Assert.AreEqual(delta, r.DifferenceGrams);
            Assert.AreEqual("b", buckets[0].Id);
            Assert.AreEqual(80L, buckets[1].TareGrams);
        }

        static void NoWeight(Status expected, Result r)
        {
            Assert.AreEqual(expected, r.State);
            Assert.IsNull(r.NetGrams);
            Assert.IsNull(r.DifferenceGrams);
            Assert.IsFalse(r.Accepted);
        }

        [Test]
        public void CheckVehicleFirst()
        {
            NoWeight(Status.Unknown, Check(null, -1, 0, null, 0, 0));
            NoWeight(Status.Unknown, Check((CargoFit.Feature)9, -1, 0, null, 0, 0));
            NoWeight(Status.Incompatible, Check(CargoFit.Feature.None, -1, 0, null, 0, 0));
        }

        [TestCase(-1, 0, 0, 0, 0)]
        [TestCase(1, -1, 0, 0, 0)]
        [TestCase(1, 0, -1, 0, 0)]
        [TestCase(1, 0, 0, -1, 0)]
        [TestCase(1, 0, 0, 0, -1)]
        [TestCase(1, 2, 0, 0, 0)]
        [TestCase(2, 1, 2, 0, 0)]
        public void InvalidMass(long gross, long carrier, long tare, long net, long tolerance)
        {
            NoWeight(Status.InvalidData, Check(Pallets, gross, carrier,
                new[] { new Bucket("a", tare) }, net, tolerance));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("a")]
        public void InvalidId(string id)
        {
            NoWeight(Status.InvalidData, Check(Pallets, 5, 1,
                new[] { new Bucket("a", 1), new Bucket(id, 1) }, 2, 0));
        }

        [Test]
        public void MissingListAndOverflow()
        {
            NoWeight(Status.InvalidData, Check(Pallets, 1, 0, null, 1, 0));
            NoWeight(Status.InvalidData, Check(Pallets, long.MaxValue, 0,
                new[] { new Bucket("a", long.MaxValue), new Bucket("b", 1) }, 0, 0));
        }

        [TestCase(0L, 0L, 0L)]
        [TestCase(long.MaxValue, 0L, long.MaxValue)]
        [TestCase(0L, long.MaxValue, -long.MaxValue)]
        public void Limits(long net, long expected, long delta)
        {
            var r = Check(Pallets, net, 0, new Bucket[0], expected, System.Math.Abs(delta));
            Assert.AreEqual(delta, r.DifferenceGrams);
            Assert.IsTrue(r.Accepted);
        }
    }
}
