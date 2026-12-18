using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackDetour;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4610Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Site A = new Site("A", 1440, 1450, 10, 5, 1);
        static readonly Site B = new Site("B", 1430, 1440, 5, 3, 20);

        [Test]
        public void MidnightAndLatenessBeforeReturn()
        {
            var r = Compare(Pallets | CargoFit.Feature.LooseBulk, 1430, A, B, 4, 25);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Status);
            Assert.AreEqual(1430L, r.AB.Departure);
            CheckVisit(r.AB.First, "A", 1435, 5, 1440, 1450, 0);
            CheckVisit(r.AB.Second, "B", 1454, 0, 1454, 1459, 19);
            CheckVisit(r.BA.First, "B", 1433, 0, 1433, 1438, 0);
            CheckVisit(r.BA.Second, "A", 1463, 0, 1463, 1473, 23);
            Assert.AreEqual(19L, r.AB.LateMinutes);
            Assert.AreEqual(23L, r.BA.LateMinutes);
            Assert.AreEqual(1479L, r.AB.Return);
            Assert.AreEqual(1474L, r.BA.Return);
            Assert.AreSame(r.AB, r.Preferred);
        }

        static void CheckVisit(Visit v, string id, long arrival, long wait, long start, long finish, long late)
        {
            Assert.AreEqual(id, v.Id);
            Assert.AreEqual(arrival, v.Arrival);
            Assert.AreEqual(wait, v.WaitMinutes);
            Assert.AreEqual(start, v.Start);
            Assert.AreEqual(finish, v.Finish);
            Assert.AreEqual(late, v.LateMinutes);
        }

        [Test]
        public void EarlierReturnAfterSecondStopWait()
        {
            var a = new Site("Z", 1435, 1450, 3, 0, 0);
            var b = new Site("A", 1442, 1450, 2, 0, 0);
            var r = Compare(Pallets, 1439, a, b, 0, 0);
            Assert.AreEqual(0L, r.AB.LateMinutes);
            Assert.AreEqual(0L, r.BA.LateMinutes);
            Assert.AreEqual(1444L, r.AB.Return);
            Assert.AreEqual(1447L, r.BA.Return);
            Assert.AreSame(r.AB, r.Preferred);
            var early = Compare(Pallets, 1435, a, b, 0, 0);
            Assert.AreEqual(4L, early.AB.Second.WaitMinutes);
        }

        [Test]
        public void BothLateAndOrdinalTie()
        {
            var a = new Site("a", 0, 1, 2, 0, 0);
            var z = new Site("Z", 0, 1, 2, 0, 0);
            var r = Compare(Pallets, 1, a, z, 0, 0);
            Assert.AreEqual(6L, r.AB.LateMinutes);
            Assert.AreEqual(6L, r.BA.LateMinutes);
            Assert.AreEqual("a", r.AB.First.Id);
            Assert.AreSame(r.BA, r.Preferred);
            var reversed = Compare(Pallets, 1, z, a, 0, 0);
            Assert.AreSame(reversed.AB, reversed.Preferred);
        }

        [Test]
        public void CargoGatePrecedesScheduling()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var r = Compare(declared, long.MaxValue, A, B, 1, 1);
            Assert.AreEqual(expected, r.Status);
            Assert.IsNull(r.AB);
            Assert.IsNull(r.BA);
            Assert.IsNull(r.Preferred);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentException>(() => Compare(Pallets, 0, default, B, 1, 1));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, 0, A, A, 1, 1));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, 0, A, new Site(" ", 0, 1, 1, 1, 1), 0, 0));
        }

        [Test]
        public void InvalidTimes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, -1, A, B, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, 0, A, B, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, 0, A, B, 1, -1));
            foreach (var bad in new[] {
                new Site("X", -1, 1, 1, 1, 1), new Site("X", 1, 1, 1, 1, 1),
                new Site("X", 2, 1, 1, 1, 1), new Site("X", 0, 1, -1, 1, 1),
                new Site("X", 0, 1, 1, -1, 1), new Site("X", 0, 1, 1, 1, -1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, 0, A, bad, 1, 1));
        }

        [Test]
        public void OverflowInTravelServiceOrSum()
        {
            const long max = long.MaxValue;
            Assert.Throws<OverflowException>(() => Compare(Pallets, max, A, B, 0, 0));
            Assert.Throws<OverflowException>(() => Compare(Pallets, 0, A, B, 0, max));
            Assert.Throws<OverflowException>(() => Compare(Pallets, max - 6, A, B, 0, 0));
            Assert.Throws<OverflowException>(() => Compare(Pallets, max / 2 + 2000, A, B, 0, 0));
        }
    }
}
