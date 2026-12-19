using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DomeCustody;

namespace Game.Tests.EditMode
{
    public sealed class B6613Tests
    {
        // WORKING_VALUE: synthetic vehicle, school and case IDs.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Schools = { "A", "B" };
        private static readonly Location[] Start = { new Location("p", "V"), new Location("Z", "B") };

        [Test]
        public void ReissueAfterReturnIsRepeatableAndOrdinal()
        {
            var events = new[] { new Transfer("p", "V", "B"), new Transfer("p", "B", "V"),
                new Transfer("p", "V", "A") };
            var original = (Transfer[])events.Clone();
            var first = Replay(Pallets | CargoFit.Feature.Refrigeration, "V", Schools, Start, events);
            var second = Replay(Pallets, "V", Schools, Start, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.IsNull(first.Operation.ErrorIndex);
            Assert.IsNull(first.Operation.ExpectedHolder);
            CollectionAssert.AreEqual(new[] { new Location("Z", "B"), new Location("p", "A") },
                first.Operation.Outside);
            CollectionAssert.AreEqual(first.Operation.Outside, second.Operation.Outside);
            CollectionAssert.AreEqual(original, events);
            CollectionAssert.AreEqual(new[] { new Location("p", "V"), new Location("Z", "B") }, Start);
            CollectionAssert.AreEqual(new[] { "A", "B" }, Schools);
        }

        [Test]
        public void EmptyHistoryPreservesInitialSchoolAndFullReturnClearsIt()
        {
            var unchanged = Replay(Pallets, "V", Schools, Start, Array.Empty<Transfer>());
            CollectionAssert.AreEqual(new[] { new Location("Z", "B") }, unchanged.Operation.Outside);
            var returned = Replay(Pallets, "V", Schools, Start, new[] {
                new Transfer("p", "V", "A"), new Transfer("Z", "B", "V"), new Transfer("p", "A", "V") });
            Assert.IsNull(returned.Operation.ErrorIndex);
            Assert.IsEmpty(returned.Operation.Outside);
        }

        [Test]
        public void DoubleIssueStopsBeforeInvalidSuffix()
        {
            var result = Replay(Pallets, "V", Schools, Start, new[] {
                new Transfer("p", "V", "A"), new Transfer("p", "V", "B"), default(Transfer) });
            Assert.AreEqual(1, result.Operation.ErrorIndex);
            Assert.AreEqual("A", result.Operation.ExpectedHolder);
            Assert.IsNull(result.Operation.Outside);
        }

        [Test]
        public void WrongFirstReturnUsesInitialHolder()
        {
            var result = Replay(Pallets, "V", Schools, Start, new[] { new Transfer("Z", "A", "V") });
            Assert.AreEqual(0, result.Operation.ErrorIndex);
            Assert.AreEqual("B", result.Operation.ExpectedHolder);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesReplay(int? declaration, CargoFit.Verdict expected)
        {
            var result = Replay((CargoFit.Feature?)declaration, null, null, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Operation);
        }

        [TestCase("P", "V", "A")]
        [TestCase(null, "V", "A")]
        [TestCase("p", "V", "C")]
        [TestCase("p", "C", "V")]
        [TestCase("p", "V", "V")]
        [TestCase("Z", "B", "A")]
        public void InvalidTransfer(string id, string from, string to)
        {
            Assert.Throws<ArgumentException>(() =>
                Replay(Pallets, "V", Schools, Start, new[] { new Transfer(id, from, to) }));
        }

        [Test]
        public void InvalidDefinitions()
        {
            var none = Array.Empty<Transfer>();
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, "V", Schools, Start, null));
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, "V", null, Start, none));
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, "V", Schools, null, none));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, " ", Schools, Start, none));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, "V", new[] { "B", "B" }, Start, none));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, "V", new[] { "V", "B" }, Start, none));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, "V", Schools,
                new[] { Start[0], new Location("p", "B") }, none));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, "V", Schools,
                new[] { new Location(" p", "V") }, none));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, "V", Schools,
                new[] { new Location("p", "C") }, none));
        }
    }
}
