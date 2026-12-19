using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrienteerFlags;

namespace Game.Tests.EditMode
{
    // All fixture values are WORKING_VALUE.
    public class B8001Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        private static (string Id, IReadOnlyList<string> Visits) Route(string id, params string[] visits)
            => (id, visits);

        [Test]
        public void ReturnAndSharedPointCountOnceAcrossRoutes()
        {
            var sectors = new[] { ("a", 2), ("Z", 1), ("unused", int.MaxValue) };
            var points = new[] { ("p", "a"), ("q", "Z"), ("P", "a"), ("x", "unused") };
            var visits = new[] { "p", "q", "p" };
            var routes = new[] { Route("two", visits), Route("one", "q", "P") };
            var first = Count(Load | CargoFit.Feature.Refrigeration, sectors, points, routes, 6);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Verdict);
            Assert.AreEqual(Outcome.Ready, first.Status);
            Assert.AreEqual(3, first.Result.Points);
            Assert.AreEqual(3, first.Result.Reserve);
            Assert.AreEqual(6, first.Result.Total);
            Assert.AreEqual(2, first.Result.BySector.Count);
            Assert.AreEqual(("Z", 1, 1), first.Result.BySector[0]);
            Assert.AreEqual(("a", 2, 2), first.Result.BySector[1]);

            var again = Count(Load | CargoFit.Feature.Refrigeration, sectors, points, routes, 6);
            Assert.AreEqual(first.Result.Total, again.Result.Total);
            CollectionAssert.AreEqual(first.Result.BySector, again.Result.BySector);
            CollectionAssert.AreEqual(new[] { "p", "q", "p" }, visits);
            Assert.AreEqual("two", routes[0].Id);
            Assert.AreEqual(("a", 2), sectors[0]);
            Assert.AreEqual(("p", "a"), points[0]);
        }

        [Test]
        public void CargoGatePrecedesDataValidation()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var response = Count(declared, null, null, null);
                Assert.AreEqual(expected, response.Verdict);
                Assert.IsNull(response.Status);
                Assert.IsNull(response.Result);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Check(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void ShortageStillReportsDemand()
        {
            var result = Count(Load, new[] { ("s", 0) }, new[] { ("p", "s") },
                new[] { Route("r", "p", "p") }, 0);
            Assert.AreEqual(Outcome.InsufficientStock, result.Status);
            Assert.AreEqual(1, result.Result.Total);
            Assert.AreEqual(0, result.Result.Reserve);
        }

        [Test]
        public void ChecksTotalBeforeNarrowing()
        {
            var points = new[] { ("p", "s") };
            var routes = new[] { Route("r", "p") };
            var max = Count(Load, new[] { ("s", int.MaxValue - 1) }, points, routes);
            Assert.AreEqual(Outcome.Ready, max.Status);
            Assert.AreEqual(int.MaxValue, max.Result.Total);
            Invalid(Count(Load, new[] { ("s", int.MaxValue) }, points, routes));
            Invalid(Count(Load, new[] { ("s", int.MaxValue), ("t", int.MaxValue) },
                new[] { ("p", "s"), ("q", "t") }, new[] { Route("r", "p", "q") }));
        }

        private static void Invalid((CargoFit.Verdict Verdict, Outcome? Status, Plan Result) value)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, value.Verdict);
            Assert.AreEqual(Outcome.InvalidData, value.Status);
            Assert.IsNull(value.Result);
        }

        [Test]
        public void RejectsDuplicateDefinitionsAndBadReferences()
        {
            var sectors = new[] { ("s", 1) };
            var points = new[] { ("p", "s") };
            var routes = new[] { Route("r", "p") };
            Invalid(Count(Load, new[] { ("s", 1), ("s", 1) }, points, routes));
            Invalid(Count(Load, sectors, new[] { ("p", "s"), ("p", "s") }, routes));
            Invalid(Count(Load, sectors, points, new[] { routes[0], routes[0] }));
            Invalid(Count(Load, sectors, new[] { ("p", "missing") }, routes));
            Invalid(Count(Load, sectors, points, new[] { Route("r", "p", "missing") }));
        }

        [Test]
        public void RejectsInvalidIdsRangesAndEmptyRoutes()
        {
            var sectors = new[] { ("s", 1) };
            var points = new[] { ("p", "s") };
            var routes = new[] { Route("r", "p") };
            Invalid(Count(Load, null, points, routes));
            Invalid(Count(Load, sectors, null, routes));
            Invalid(Count(Load, sectors, points, null));
            Invalid(Count(Load, sectors, points, routes, -1));
            Invalid(Count(Load, new[] { ("s", -1) }, points, routes));
            Invalid(Count(Load, new[] { (" ", 0) }, points, routes));
            Invalid(Count(Load, sectors, new[] { ("p ", "s") }, routes));
            Invalid(Count(Load, sectors, points, new[] { Route(null, "p") }));
            Invalid(Count(Load, sectors, points, new[] { Route("r", "p", null) }));
            Invalid(Count(Load, sectors, points, new[] { Route("r", null) }));
            Invalid(Count(Load, sectors, points, new[] { Route("r") }));
            Invalid(Count(Load, sectors, points, System.Array.Empty<(string, IReadOnlyList<string>)>()));
        }
    }
}
