using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackRetry;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: all scenario data below.
    public sealed class B4615Tests
    {
        static readonly Trip A = new Trip("a", 1501, 200, 1440);

        [Test]
        public void AppendingSavesDespitePenalty()
        {
            var result = Compare(F.Pallets | F.Refrigeration, A,
                new Trip("b", 501, 100, 1441), 1440, 500, 300);
            Assert.AreEqual(V.Compatible, result.Verdict);
            var p = result.Plan;
            Assert.AreEqual(751, p.Separate.FuelGr);
            Assert.AreEqual(951, p.Separate.TotalGr);
            Assert.AreEqual(251, p.Appended.FuelGr);
            Assert.AreEqual(100, p.Appended.Trip.OtherGr);
            Assert.AreEqual(300, p.Appended.PenaltyGr);
            Assert.AreEqual(651, p.Appended.TotalGr);
            Assert.AreEqual(300, p.SavingsGr);
            Assert.AreEqual("b", p.First.Trip.Id);
        }

        [TestCase(1439, 0)]
        [TestCase(1440, 0)]
        [TestCase(1441, 1)]
        [TestCase(1500, 1)]
        [TestCase(1501, 2)]
        public void StartedHours(long finish, long hours)
        {
            var p = Compare(F.Pallets, A, new Trip("b", 0, 201, finish), 1440, 0, 10).Plan;
            Assert.AreEqual(hours, p.Appended.LateHours);
            Assert.AreEqual(1 + hours * 10, p.SavingsGr);
            Assert.AreEqual("a", p.First.Trip.Id);
        }

        [Test]
        public void TieKeepsRolesAndUsesOrdinalId()
        {
            var p = Compare(F.Pallets, A, new Trip("Z", 499, 202, 0), 1440, 1, 0).Plan;
            Assert.IsTrue(p.IsTie);
            Assert.AreEqual(0, p.SavingsGr);
            Assert.AreEqual("a", p.Separate.Trip.Id);
            Assert.AreEqual("Z", p.Appended.Trip.Id);
            Assert.AreEqual("Z", p.First.Trip.Id);
        }

        [TestCase(null, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        [TestCase((F)8, V.Unknown)]
        public void NoPlanOrArithmetic(F? declared, V expected)
        {
            var r = Compare(declared, A, new Trip("b", long.MaxValue, 0, 0), 0, 2000, 0);
            Assert.AreEqual(expected, r.Verdict);
            Assert.IsNull(r.Plan);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("a")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() => Compare(F.Pallets, A, new Trip(id, 0, 0, 0), 0, 0, 0));
        }

        [TestCase(-1, 0, 0, 0, 0, 0)]
        [TestCase(0, -1, 0, 0, 0, 0)]
        [TestCase(0, 0, -1, 0, 0, 0)]
        [TestCase(0, 0, 0, -1, 0, 0)]
        [TestCase(0, 0, 0, 0, -1, 0)]
        [TestCase(0, 0, 0, 0, 0, -1)]
        public void NegativeInput(int ml, int other, int end, int due, int price, int rate)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Compare(F.None, A, new Trip("b", ml, other, end), due, price, rate));
        }

        [Test]
        public void LargeValues()
        {
            var b = new Trip("b", long.MaxValue, 0, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Compare(F.Pallets, A, b, 0, 1000, 0).Plan.Appended.TotalGr);
            Assert.Throws<OverflowException>(() => Compare(F.Pallets, A, b, 0, 1001, 0));
            Assert.Throws<OverflowException>(() => Compare(F.Pallets, A, b, 0, 0, 61));
            Assert.Throws<OverflowException>(() => Compare(F.Pallets, A, b, 0, 1000, 1));
        }
    }
}
