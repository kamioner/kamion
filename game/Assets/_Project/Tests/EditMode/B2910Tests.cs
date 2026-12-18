using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ExhibitHandover;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B2910Tests
    {
        static readonly (string, string)[] Initial = { ("A", "P"), ("a", "D"), ("Z", "F") };

        [Test]
        public void Gate()
        {
            var missing = Resolve(null, null, null, -1);
            Assert.IsTrue(missing.Status == Outcome.Unknown);
            Assert.IsTrue(Resolve(Feature.None, null, null, -1).Status == Outcome.Incompatible);
            Assert.IsTrue(Resolve(Feature.Pallets, null, null, -1).Status == Outcome.InvalidInput);
        }

        [Test]
        public void Inclusive()
        {
            var events = new[] {
                new Transfer("A", "B", "C", 5),
                new Transfer("A", "X", "Y", 6),
                new Transfer("a", "D", "E", 5),
                new Transfer("A", "P", "B", 0)
            };
            var result = Resolve(Feature.Pallets, Initial, events, 5);
            Assert.IsTrue(result.Status == Outcome.Success);
            Assert.IsTrue(result.Keepers.Count == 3);
            Assert.IsTrue(result.Keepers["A"] == "C");
            Assert.IsTrue(result.Keepers["a"] == "E");
            Assert.IsTrue(result.Keepers["Z"] == "F");
            Assert.IsTrue(result.FirstBreak == null);
            Assert.IsTrue(events[0].Minute == 5);
        }

        [Test]
        public void FirstBreakOrdinal()
        {
            var events = new[] {
                new Transfer("A", "X", "Y", 8),
                new Transfer("a", "X", "Y", 5),
                new Transfer("A", "P", "B", 1),
                new Transfer("A", "Q", "C", 5)
            };
            var result = Resolve(Feature.Pallets, Initial, events, 8);
            Assert.IsTrue(result.Status == Outcome.NoSolution);
            Assert.IsTrue(result.Keepers == null);
            Assert.IsTrue(result.FirstBreak.Value.Crate == "A");
            Assert.IsTrue(result.FirstBreak.Value.Minute == 5);
            Assert.IsTrue(result.FirstBreak.Value.Sender == "Q");
            Assert.IsTrue(result.ExpectedSender == "B");
        }

        [Test]
        public void Duplicate()
        {
            var events = new[] { new Transfer("A", "P", "B", 2), new Transfer("A", "B", "C", 2) };
            Assert.IsTrue(Resolve(Feature.Pallets, Initial, events, 2).Status == Outcome.InvalidInput);
        }

        [Test]
        public void Malformed()
        {
            var empty = new Transfer[0];
            Assert.IsTrue(Resolve(Feature.Pallets, Initial, empty, -1).Status == Outcome.InvalidInput);
            Assert.IsTrue(Resolve(Feature.Pallets, new[] { ("A", "P"), ("A", "P") }, empty, 0).Status == Outcome.InvalidInput);
            foreach (var entry in new[] {
                new Transfer("A", "P", " ", 0), new Transfer("A", null, "C", 0),
                new Transfer("?", "P", "C", 0), new Transfer("A", "P", "C", -1)
            })
                Assert.IsTrue(Resolve(Feature.Pallets, Initial, new[] { entry }, 0).Status == Outcome.InvalidInput);
        }

        [Test]
        public void MaxMinute()
        {
            var events = new[] { new Transfer("A", "B", "C", long.MaxValue), new Transfer("A", "P", "B", 0) };
            Assert.IsTrue(Resolve(Feature.Pallets, Initial, events, long.MaxValue).Keepers["A"] == "C");
        }
    }
}
