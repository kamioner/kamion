using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ReliefMapDoor;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional dimensions in mm.
    public class B8806Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RoutesAreIndependentAndRepeatable()
        {
            var route = new Entrance("a", (900, 1300), (600, 1200), (950, 1500));
            var inputs = new[] { route, new Entrance("B", (900, 1200)), new Entrance("C", (900, 1199)) };
            var result = Check(Pallets, 900, 600, 1200, inputs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.AreEqual(2, result.Matches.Count);
            Assert.AreEqual(("B", Orientation.Original | Orientation.Rotated90), result.Matches[0]);
            Assert.AreEqual(("a", Orientation.Rotated90), result.Matches[1]);
            Assert.AreSame(route, inputs[0]);
            Assert.AreEqual((600, 1200), route.Openings[1]);
            CollectionAssert.AreEqual(result.Matches, Check(Pallets, 900, 600, 1200, inputs).Matches);
        }

        [Test]
        public void OneMillimetreShortBlocksTheWholeRoute()
        {
            var routes = new[] { new Entrance("A", (599, 1200), (900, 1200)) };
            var result = Check(Pallets, 900, 600, 1200, routes);
            Assert.AreEqual(Outcome.Impossible, result.Status);
            Assert.AreEqual(0, result.Matches.Count);
        }

        [Test]
        public void MaximumDimensionsDoNotOverflow()
        {
            const int max = int.MaxValue;
            var routes = new[] { new Entrance("A", (1, max)) };
            Assert.AreEqual(Orientation.Original, Check(Pallets, 1, max, max, routes).Matches[0].Allowed);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Check(null, 0, 0, 0, null);
            var rejected = Check(CargoFit.Feature.None, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            Assert.AreEqual(0, unknown.Matches.Count);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.AreEqual(Outcome.Skipped, rejected.Status);
            Assert.AreEqual(0, rejected.Matches.Count);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialMatches()
        {
            var good = new Entrance("A", (900, 1200));
            var routes = new[] { good };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 0, 600, 1200, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 900, -1, 1200, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 900, 600, 0, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 900, 600, 1200, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 900, 600, 1200, new Entrance[0]).Status);
            foreach (var bad in new Entrance[] { null, good, new Entrance(" ", (900, 1200)),
                new Entrance("B"), new Entrance("B", null), new Entrance("B", (0, 1200)),
                new Entrance("B", (1, 1), (900, -1)) })
            {
                var result = Check(Pallets, 900, 600, 1200, new[] { good, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.Matches.Count);
            }
        }
    }
}
