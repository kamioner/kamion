using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BookshopRun;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes, including a midnight crossing.
    public class B6412Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void WaitsAtBothShopsAndFinishesExactlyAtClosing()
        {
            var a = new Shop("A", 1440, 1445, 5, 3, 4, 1);
            var b = new Shop("B", 1450, 1452, 2, 1, 1, 6);
            var result = Choose(Pallets | Feature.Refrigeration, 1435, b, a);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            var p = result.Schedule;
            Assert.AreEqual(1435, p.Departure);
            Assert.AreEqual("A", p.First.Id);
            Assert.AreEqual(1438, p.First.Arrival);
            Assert.AreEqual(2, p.First.Waiting);
            Assert.AreEqual(1440, p.First.Start);
            Assert.AreEqual(1445, p.First.End);
            Assert.AreEqual("B", p.Second.Id);
            Assert.AreEqual(1449, p.Second.Arrival);
            Assert.AreEqual(1, p.Second.Waiting);
            Assert.AreEqual(1450, p.Second.Start);
            Assert.AreEqual(1452, p.Second.End);
            Assert.AreEqual(1458, p.Return);
        }

        [Test]
        public void DirectionAndReturnLegDecideBetweenFeasibleRuns()
        {
            var a = new Shop("A", 0, 100, 2, 1, 8, 3);
            var b = new Shop("B", 0, 100, 3, 4, 1, 10);
            // AB returns at 24, BA at 13.
            var p = Choose(Pallets, 0, a, b).Schedule;
            Assert.AreEqual("B", p.First.Id);
            Assert.AreEqual(4, p.First.Arrival);
            Assert.AreEqual(8, p.Second.Arrival);
            Assert.AreEqual(13, p.Return);
            var shortReturn = new Shop("B", 0, 100, 3, 4, 1, 0);
            var slowReverse = new Shop("A", 0, 100, 2, 1, 8, 10);
            Assert.AreEqual("A", Choose(Pallets, 0, slowReverse, shortReturn).Schedule.First.Id);
        }

        [Test]
        public void BothOrdersMissSecondWindowByOneMinute()
        {
            var a = new Shop("A", 0, 5, 2, 1, 1, 0);
            var b = new Shop("B", 0, 5, 2, 1, 1, 0);
            var result = Choose(Pallets, 0, a, b);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Schedule);
            Assert.AreEqual(Outcome.Infeasible, Choose(Pallets, 4, a, b).Status);
        }

        [Test]
        public void OrdinalTieIsRepeatableRegardlessOfInputOrder()
        {
            var a = new Shop("a", 0, 2, 1, 0, 0, 0);
            var z = new Shop("Z", 0, 2, 1, 0, 0, 0);
            foreach (var p in new[] { Choose(Pallets, 0, a, z).Schedule,
                Choose(Pallets, 0, z, a).Schedule, Choose(Pallets, 0, a, z).Schedule })
            {
                Assert.AreEqual("Z", p.First.Id);
                Assert.AreEqual("a", p.Second.Id);
                Assert.AreEqual(2, p.Return);
            }
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            foreach (var feature in new Feature?[] { null, (Feature)9, Feature.None, Feature.LooseBulk })
            {
                var r = Choose(feature, 0, default, default);
                Assert.AreEqual(feature == null || feature == (Feature)9
                    ? Verdict.Unknown : Verdict.Incompatible, r.Fit);
                Assert.IsNull(r.Status);
                Assert.IsNull(r.Schedule);
            }
        }

        [Test]
        public void RejectsBadIdsWindowsDurationsAndDeparture()
        {
            var a = new Shop("A", 0, 10, 1, 0, 0, 0);
            foreach (var bad in new[] {
                default(Shop), new Shop(null, 0, 10, 1, 0, 0, 0),
                new Shop(" ", 0, 10, 1, 0, 0, 0), new Shop("A", 1, 8, 2, 1, 1, 1),
                new Shop("B", -1, 10, 1, 0, 0, 0), new Shop("B", 1, 1, 1, 0, 0, 0),
                new Shop("B", 2, 1, 1, 0, 0, 0), new Shop("B", 0, 10, 0, 0, 0, 0),
                new Shop("B", 0, 10, 1, -1, 0, 0), new Shop("B", 0, 10, 1, 0, -1, 0),
                new Shop("B", 0, 10, 1, 0, 0, -1) })
            {
                var r = Choose(Pallets, 0, a, bad);
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.IsNull(r.Schedule);
            }
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, -1, a, new Shop("B", 0, 10, 1, 0, 0, 0)).Status);
        }

        [Test]
        public void ChecksEveryAdditionAndAcceptsExactMaximum()
        {
            const long max = long.MaxValue;
            var a = new Shop("A", 0, max, 1, 0, 0, 0);
            var b = new Shop("B", 0, max, 1, 0, 0, 0);
            Assert.AreEqual(max, Choose(Pallets, max - 2, a, b).Schedule.Return);
            foreach (var bad in new[] {
                new Shop("B", 0, max, 1, max, 0, 0),
                new Shop("B", 0, max, max, 0, 0, 0),
                new Shop("B", 0, max, 1, 0, max, 0),
                new Shop("B", 0, max, 1, 0, 0, max) })
            {
                var r = Choose(Pallets, 1, a, bad);
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.IsNull(r.Schedule);
            }
        }
    }
}
