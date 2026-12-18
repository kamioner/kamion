using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ExhibitCircuit;

namespace Game.Tests
{
    // WORKING_VALUE
    public class B2915Tests
    {
        private static readonly (string, string)[] Plan =
            { ("b","1"), ("A","2"), ("A","1"), ("B","1"), ("A","3"), ("A","2") };

        [Test]
        public void DuplicateDoesNotCoverAnotherPoint()
        {
            var r = Check(CargoFit.Feature.Pallets, Plan,
                new[] { ("A","1"), ("A","1"), ("b","9") });
            Assert.IsTrue(r.Fit == CargoFit.Verdict.Compatible);
            Assert.IsTrue(r.Status == Outcome.Incomplete && !r.CanClose);
            Assert.IsTrue(r.Unvisited.SequenceEqual(new[] { "B", "b" }));
            Assert.IsTrue(r.Partial.SequenceEqual(new[] { "A" }));
            Assert.IsTrue(r.Missing.SequenceEqual(new[] {
                ("A","2"), ("A","3"), ("B","1"), ("b","1") }));
        }

        [Test]
        public void OnlyCompleteCoverageCloses()
        {
            var r = Check(CargoFit.Feature.Pallets, Plan, Plan.Distinct().Reverse().ToArray());
            Assert.IsTrue(r.Fit == CargoFit.Verdict.Compatible);
            Assert.IsTrue(r.Status == Outcome.Complete && r.CanClose);
            Assert.IsTrue(r.Unvisited.Count == 0 && r.Partial.Count == 0 && r.Missing.Count == 0);
        }

        [Test]
        public void InvalidDataCannotClose()
        {
            const CargoFit.Feature pallets = CargoFit.Feature.Pallets;
            var empty = System.Array.Empty<(string, string)>();
            foreach (var r in new[] { Check(pallets, null, Plan), Check(pallets, empty, Plan),
                Check(pallets, Plan, null), Check(pallets, new[] { (" ","1") }, Plan),
                Check(pallets, Plan, new[] { ("A","") }) })
                Assert.IsTrue(r.Status == Outcome.InvalidInput && !r.CanClose);

            var open = Check(pallets, Plan, empty);
            Assert.IsTrue(open.Status == Outcome.Incomplete && open.Missing.Count == 5);
            Assert.IsTrue(open.Unvisited.SequenceEqual(new[] { "A", "B", "b" }));
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Check(null, null, null);
            var blocked = Check(CargoFit.Feature.None, null, null);
            Assert.IsTrue(unknown.Fit == CargoFit.Verdict.Unknown);
            Assert.IsTrue(blocked.Fit == CargoFit.Verdict.Incompatible);
            foreach (var r in new[] { unknown, blocked })
                Assert.IsTrue(r.Status == Outcome.NotEvaluated && !r.CanClose && r.Missing.Count == 0);
        }
    }
}
