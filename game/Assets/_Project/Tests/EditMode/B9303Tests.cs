using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaLaneLabel;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lane and label numbers.
    public class B9303Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly int[] Empty = Array.Empty<int>();

        [Test]
        public void SortsAndSeparatesPiecesAtEachEnd()
        {
            var check = Compare(Pallets, new[] { 10, 4, 2, 1 },
                new[] { 10, 7, 2, 10, 7, 2, 10 }, new[] { 4, 9, 4, 2, 8 });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            var report = check.Result;
            Assert.IsFalse(report.CanMarkAll);
            Assert.AreEqual(new[] { 1, 4, 10 }, report.IncompleteLanes);
            Assert.AreEqual(new[] { 1, 4 }, report.Start.Missing);
            Assert.AreEqual(new[] { 2, 10, 10 }, report.Start.Surplus);
            Assert.AreEqual(new[] { 7, 7 }, report.Start.Inactive);
            Assert.AreEqual(new[] { 1, 10 }, report.Finish.Missing);
            Assert.AreEqual(new[] { 4 }, report.Finish.Surplus);
            Assert.AreEqual(new[] { 8, 9 }, report.Finish.Inactive);
        }

        [Test]
        public void TwoStartsCannotReplaceFinish()
        {
            var report = Compare(Pallets, new[] { 3 }, new[] { 3, 3 }, Empty).Result;
            Assert.IsFalse(report.CanMarkAll);
            Assert.AreEqual(new[] { 3 }, report.IncompleteLanes);
            Assert.AreEqual(new[] { 3 }, report.Start.Surplus);
            Assert.AreEqual(new[] { 3 }, report.Finish.Missing);
            Assert.IsEmpty(report.Start.Missing);
        }

        [Test]
        public void ChecksCargoBeforeInput()
        {
            var unknown = Compare(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = Compare(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidListsAndNumbers()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, Empty, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, Empty, Empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { 2, 2 }, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { 0 }, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, Empty, new[] { -1 }, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, Empty, Empty, new[] { 0 }));
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var lanes = new[] { int.MaxValue, 1 };
            var start = new[] { 5, 1, int.MaxValue };
            var finish = new[] { int.MaxValue, 1, 1 };
            for (int i = 0; i < 2; i++)
            {
                var report = Compare(Pallets, lanes, start, finish).Result;
                Assert.IsTrue(report.CanMarkAll);
                Assert.IsEmpty(report.IncompleteLanes);
                Assert.AreEqual(new[] { 5 }, report.Start.Inactive);
                Assert.AreEqual(new[] { 1 }, report.Finish.Surplus);
            }
            Assert.AreEqual(new[] { int.MaxValue, 1 }, lanes);
            Assert.AreEqual(new[] { 5, 1, int.MaxValue }, start);
            Assert.AreEqual(new[] { int.MaxValue, 1, 1 }, finish);
        }
    }
}
