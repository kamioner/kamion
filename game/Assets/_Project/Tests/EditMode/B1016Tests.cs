using Game.Core.Navigation;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1016Tests
    {
        // WORKING_VALUE: S8 fixture in traversal order 2, 3, 1 (reverse), 0.
        [TestCase(9, 4, true, 0, 1, 11)]
        [TestCase(12, 4, true, 3, 3, 12)]
        [TestCase(11, 4, true, 0, 1, 11)]
        [TestCase(12, 4, false, -1, -1, 0)]
        [TestCase(12, 3, true, 0, 1, 11)]
        [TestCase(12, 0, true, -1, -1, 0)]
        public void LongestFullEdgeRun(int tail, int count, bool marked, int first, int last, int meters)
        {
            var graph = new RouteGraph
            {
                EdgeLength = new float[] { tail, 40, 5, 6 },
                EdgeNoReturnMask = new[] { marked, false, marked, marked }
            };
            var path = new RoutePath(0, 5) { DirectedCount = count };
            new[] { 4, 6, 3, 0, 0 }.CopyTo(path.Directed, 0);

            bool found = NoReturnSpan.TryFindLongest(graph, path, out var span);
            Assert.That(found, Is.EqualTo(first >= 0));
            if (!found) return;
            Assert.That(span.StartIndex, Is.EqualTo(first));
            Assert.That(span.EndIndex, Is.EqualTo(last));
            Assert.That(span.LengthMeters, Is.EqualTo((double)meters));
        }
    }
}
