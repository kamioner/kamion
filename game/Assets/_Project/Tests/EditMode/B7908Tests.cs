using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PaneRescueRoad;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B7908Tests
    {
        private static Route Road(string id, long minutes, params Segment[] segments)
            => new Route(id, minutes, segments);

        private static readonly Segment Smooth = new Segment(100, 2);
        private static readonly Segment Rough = new Segment(60, 6);

        [Test]
        public void SumsOnlyAboveThresholdAndAcceptsDeadlineAcrossMidnight()
        {
            var segments = new[] { Rough, new Segment(900, 5), Rough };
            var routes = new[] {
                Road("fast", 7, new Segment(121, 6)),
                Road("gentle", 15, segments),
                Road("late", 16, Smooth)
            };
            var result = Select(Feature.Pallets | Feature.Refrigeration, 1435, 1450, 5, routes);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(("gentle", 120L, 1450L, 8L), result.Choice.Value);
            Assert.AreEqual("fast", routes[0].Id);
            Assert.AreEqual(900L, segments[1].LengthMm);
            Assert.AreEqual(result, Select(Feature.Pallets, 1435, 1450, 5, routes));
        }

        [Test]
        public void BreaksTiesByTimeThenOrdinalIdInEitherOrder()
        {
            var slow = Road("A", 9, Smooth);
            var first = Road("Z", 8, Smooth);
            var second = Road("a", 8, Smooth);
            var result = Select(Feature.Pallets, 0, 10, 5, new[] { slow, second, first });
            Assert.AreEqual(("Z", 0L, 8L, 0L), result.Choice.Value);
            Assert.AreEqual(result, Select(Feature.Pallets, 0, 10, 5, new[] { first, second, slow }));
        }

        [Test]
        public void EmptyAndLateRoutesGiveNoChoice()
        {
            foreach (var routes in new[] { new Route[0], new[] { Road("late", 11, Smooth) } })
            {
                var result = Select(Feature.Pallets, 0, 10, 5, routes);
                Assert.AreEqual(Outcome.NoRoute, result.Status);
                Assert.IsNull(result.Choice);
            }
        }

        [Test]
        public void CargoCheckPrecedesRouteValidation()
        {
            foreach (var feature in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = Select(feature, -1, 0, -1, null);
                Assert.AreEqual(feature == null || feature == (Feature)8 ?
                    Verdict.Unknown : Verdict.Incompatible, result.Fit);
                Assert.AreEqual(Outcome.CargoBlocked, result.Status);
                Assert.IsNull(result.Choice);
            }
        }

        private static void Invalid(Route[] routes, long start = 1, long end = 10, int threshold = 5)
        {
            var result = Select(Feature.Pallets, start, end, threshold, routes);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Choice);
        }

        [Test]
        public void RejectsInvalidScenarioAndDuplicateDefinitions()
        {
            var valid = Road("r", 1, Smooth);
            Invalid(null);
            Invalid(new[] { valid }, -1);
            Invalid(new[] { valid }, 11);
            Invalid(new[] { valid }, threshold: -1);
            Invalid(new[] { valid, Road("r", 15, Rough) });
            foreach (var id in new[] { null, "", " ", " r" })
                Invalid(new[] { Road(id, 1, Smooth) });
        }

        [Test]
        public void RejectsBadSegmentsAndTimesEvenAfterFindingCandidate()
        {
            foreach (var bad in new[] {
                Road("b", 0, Rough), Road("b", -1, Smooth), Road("b", 1, null),
                Road("b", 1), Road("b", 1, new Segment(0, 1)),
                Road("b", 1, new Segment(-1, 1)), Road("b", 20, new Segment(1, -1))
            })
                Invalid(new[] { Road("ok", 1, Smooth), bad });
        }

        [Test]
        public void ChecksOverflowAndAllowsRepresentableMaxima()
        {
            var max = new Segment(long.MaxValue, 6);
            Invalid(new[] { Road("r", long.MaxValue, Smooth) });
            Invalid(new[] { Road("r", 1, max, Rough) });
            Invalid(new[] { Road("r", 1, Smooth, max) });
            var result = Select(Feature.Pallets, 0, long.MaxValue, 5,
                new[] { Road("r", long.MaxValue, max) });
            Assert.AreEqual(("r", long.MaxValue, long.MaxValue, 0L), result.Choice.Value);
        }
    }
}
