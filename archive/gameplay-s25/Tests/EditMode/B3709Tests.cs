using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LinenLastDeparture;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic laundry routes, all times in minutes.
    public class B3709Tests
    {
        private static void Check(Result actual, Outcome status, int? departure = null,
            int? slack = null, string id = null, V fit = V.Compatible)
        {
            Assert.AreEqual(fit, actual.Fit);
            Assert.AreEqual(status, actual.Status);
            Assert.AreEqual(departure, actual.LatestDeparture);
            Assert.AreEqual(slack, actual.Slack);
            Assert.AreEqual(id, actual.LimitingId);
        }

        [Test]
        public void EarlierStopLimitsDepartureAndSecondCanWait()
        {
            var stops = new[] { new Stop("B", 80, 90, 10), new Stop("A", 0, 40, 10) };
            var route = new[] { new Visit("A", 5), new Visit("B", 15) };
            Check(Calculate(F.Pallets | F.Refrigeration, 20, stops, route), Outcome.Feasible, 25, 5, "A");
            Assert.AreEqual("B", stops[0].Id);
            Assert.AreEqual("A", route[0].StopId);
        }

        [Test]
        public void DownstreamDeadlineAndLateBatch()
        {
            var stops = new[] { new Stop("A", 0, 100, 10), new Stop("B", 45, 50, 5) };
            var route = new[] { new Visit("A", 5), new Visit("B", 10) };
            Check(Calculate(F.Pallets, 20, stops, route), Outcome.Feasible, 20, 0, "B");
            Check(Calculate(F.Pallets, 21, stops, route), Outcome.Impossible, 20, -1, "B");
        }

        [Test]
        public void EqualDeadlinesUseOrdinalId()
        {
            var stops = new[] { new Stop("a", 0, 10, 0), new Stop("Z", 0, 10, 0) };
            Check(Calculate(F.Pallets, 0, stops, new[] { new Visit("a", 0), new Visit("Z", 0) }),
                Outcome.Feasible, 10, 10, "Z");
            Check(Calculate(F.Pallets, 0, stops, new[] { new Visit("Z", 0), new Visit("a", 0) }),
                Outcome.Feasible, 10, 10, "Z");
        }

        [Test]
        public void RepeatedVisitConsumesTimeTwice()
        {
            var visit = new Visit("A", 2);
            Check(Calculate(F.Pallets, 0, new[] { new Stop("A", 0, 10, 3) },
                new[] { visit, visit }), Outcome.Feasible, 0, 0, "A");
        }

        [Test]
        public void OpeningCanBreakOtherwiseValidRoute()
        {
            var stops = new[] { new Stop("A", 21, 100, 10), new Stop("B", 0, 40, 5) };
            Check(Calculate(F.Pallets, 0, stops, new[] { new Visit("A", 0), new Visit("B", 5) }),
                Outcome.Impossible);
        }

        [Test]
        public void ExtremeMinutesDoNotWrap()
        {
            const int max = int.MaxValue;
            var route = new[] { new Visit("A", max) };
            Check(Calculate(F.Pallets, max, new[] { new Stop("A", 0, max, 0) }, route),
                Outcome.Impossible, 0, -max, "A");
            Check(Calculate(F.Pallets, 0, new[] { new Stop("A", 0, max, max) }, route), Outcome.Impossible);
            Check(Calculate(F.Pallets, 0, new[] { new Stop("A", max, max, 1) }, route), Outcome.Impossible);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            Check(Calculate(null, -1, null, null), Outcome.CargoBlocked, fit: V.Unknown);
            Check(Calculate((F)8, -1, null, null), Outcome.CargoBlocked, fit: V.Unknown);
            Check(Calculate(F.None, -1, null, null), Outcome.CargoBlocked, fit: V.Incompatible);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndRoute()
        {
            var a = new Stop("A", 0, 1, 0);
            var stops = new[] { a };
            var route = new[] { new Visit("A", 0) };
            Check(Calculate(F.Pallets, -1, stops, route), Outcome.InvalidData);
            Check(Calculate(F.Pallets, 0, null, route), Outcome.InvalidData);
            Check(Calculate(F.Pallets, 0, stops, null), Outcome.InvalidData);
            Check(Calculate(F.Pallets, 0, stops, new Visit[0]), Outcome.InvalidData);
            foreach (var bad in new[] { a, new Stop(" ", 0, 1, 0), new Stop("B", -1, 1, 0),
                new Stop("B", 2, 1, 0), new Stop("B", 0, 1, -1) })
                Check(Calculate(F.Pallets, 0, new[] { a, bad }, route), Outcome.InvalidData);
            foreach (var bad in new[] { new Visit(null, 0), new Visit("a", 0), new Visit("A", -1) })
                Check(Calculate(F.Pallets, 0, stops, new[] { bad, new Visit("A", 2) }), Outcome.InvalidData);
        }
    }
}
