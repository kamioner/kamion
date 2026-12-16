using System;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

namespace Game.Tests.EditMode
{
    public class B1020Tests
    {
        // WORKING_VALUE: synthetic catalog entries.
        static Gate Entry(string id, string company = "a", string region = "r") =>
            new Gate(region, company, id, company, 0, 0, 0);

        [Test]
        public void ReversalMovesFirstSelectionToLastAndRemovalClearsIt()
        {
            var gates = new[] { Entry("A"), Entry("B"), Entry("C") };
            var selected = gates[0];
            Array.Reverse(gates);
            Assert.That(LoopEntrance.FindIndex(selected, gates), Is.EqualTo(2));
            Assert.That(LoopEntrance.FindIndex(selected, new[] { gates[0], gates[1] }), Is.Null);
        }

        [TestCase("A", "b", "r")]
        [TestCase("A", "a", "s")]
        [TestCase("a", "a", "r")]
        public void ReplacementRequiresExactKey(string id, string company, string region)
        {
            var gates = new[] { Entry("C"), Entry("B"), Entry(id, company, region) };
            Assert.That(LoopEntrance.FindIndex(Entry("A"), gates), Is.Null);
        }

        [Test]
        public void RebuiltListSkipsForeignGateWithSameId()
        {
            var gates = new[] { Entry("A", "b"), Entry("A") };
            Assert.That(LoopEntrance.FindIndex(Entry("A"), gates), Is.EqualTo(1));
            Assert.That(LoopEntrance.FindIndex(null, gates), Is.Null);
        }
    }
}
