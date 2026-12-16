using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1210Tests
    {
        // WORKING_VALUE: each visit has a different label, even within a region.
        [TestCase("AABCBA", 5, 2)]
        [TestCase("AA", -1, 0)]
        [TestCase("XABACDA", 3, 1)]
        [TestCase("ABA", 2, 1)]
        [TestCase("ABBC", -1, 0)]
        [TestCase("BCB", -1, 0)]
        [TestCase("AaA", 2, 1)]
        [TestCase("", -1, 0)]
        public void FindsFirstReturnToA(string trace, int index, int count)
        {
            var visits = trace.Select((c, i) =>
                new DeliveryReceipt.Visit(c.ToString(), i.ToString())).ToArray();
            var span = RegionReturnSpan.Find(visits, "A");
            Assert.AreEqual(index >= 0, span.HasValue);
            if (!span.HasValue) return;
            Assert.AreEqual(index, span.Value.ReturnIndex);
            Assert.AreEqual(count, span.Value.DistinctRegionCount);
        }
    }
}
