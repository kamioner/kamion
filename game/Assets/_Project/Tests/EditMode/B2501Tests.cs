using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarrySource;
using Feature = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE: all fixture parameters.
namespace Game.Tests.EditMode
{
    public class B2501Tests
    {
        [Test]
        public void SelectsShortestEligibleRouteAndReportsFailures()
        {
            var near = new Source("N", "8/16", 999, 1, 2);
            var other = new Source("O", "0/4", 2000, 2, 3);
            var best = new Source("Z", "8/16", 1000, 400, 200);
            var routes = new[] { near, other, new Source("A", "8/16", 1500, 100, 550), best };
            Check(null, routes, Status.Unknown);
            Check(Feature.None, routes, Status.Incompatible);
            Check(Feature.LooseBulk, routes, Status.Selected, "Z", 600);
            Check(Feature.LooseBulk, new[] { near, other }, Status.NoSolution);
            Check(Feature.LooseBulk, new Source[0], Status.NoSolution);
            Check(Feature.LooseBulk, null, Status.InvalidInput);
            Check(Feature.LooseBulk, routes, Status.InvalidInput, load: 0);
            Check(Feature.LooseBulk, routes, Status.InvalidInput, fraction: " ");
            Check(Feature.LooseBulk, new[] { best, best }, Status.InvalidInput);
            Check(Feature.LooseBulk, new[] { best, new Source("B", "0/4", 0, -1, 1) }, Status.InvalidInput);
            var tie = new Source("a", "8/16", 1200, 200, 400);
            Check(Feature.LooseBulk, new[] { tie, best }, Status.Selected, "Z", 600);
            Check(Feature.LooseBulk, new[] { best, tie }, Status.Selected, "Z", 600);
            var far = new Source("F", "8/16", 1000, int.MaxValue, int.MaxValue);
            Check(Feature.LooseBulk, new[] { far }, Status.Selected, "F", 4294967294L);
        }

        private static void Check(Feature? declared, Source[] sources, Status expected,
            string id = null, long? meters = null, int load = 1000, string fraction = "8/16")
        {
            var result = QuarrySource.Select(declared, fraction, load, sources);
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.SourceId, Is.EqualTo(id));
            Assert.That(result.TotalMeters, Is.EqualTo(meters));
        }
    }
}
