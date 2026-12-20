using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CeramicRacks;
using static Game.Gameplay.CeramicRacks.Action;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: wszystkie identyfikatory i minuty prób.
    public class B4415Tests
    {
        private static readonly string[] Racks = { "a", "Z", "C" };
        private static readonly string[] Clients = { "K", "L" };

        [Test]
        public void GatePrecedesDataValidation()
        {
            var unknown = Reconcile(null, -1, null, null, null);
            Assert.That(unknown.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Status, Is.EqualTo(Outcome.Skipped));
            var missing = Reconcile(Refrigeration, -1, null, null, null);
            Assert.That(missing.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(missing.Status, Is.EqualTo(Outcome.Skipped));
        }

        [Test]
        public void InvalidDefinitionsDifferFromEmptyHistory()
        {
            var empty = new Entry[0];
            Assert.That(Reconcile(Pallets, 0, Racks, Clients, empty).Status, Is.EqualTo(Outcome.Settled));
            Assert.That(Reconcile(Pallets, -1, Racks, Clients, empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Reconcile(Pallets, 0, Racks, Clients, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Reconcile(Pallets, 0, new[] { "a", "a" }, Clients, empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Reconcile(Pallets, 0, Racks, new[] { "K", "K" }, empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Reconcile(Pallets, 0, Racks, new[] { " " }, empty).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void ForeignReturnAndDuplicateIssuePreserveOriginal()
        {
            var events = new[] { new Entry("a", "K", 2, Issue), new Entry("a", "L", 3, Return),
                new Entry("a", "L", 4, Issue), new Entry("a", "K", 5, Issue) };
            var before = (Entry[])events.Clone();
            var r = Reconcile(Pallets, 12, Racks, Clients, events);
            Assert.That(r.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(r.Status, Is.EqualTo(Outcome.Open));
            Assert.That(r.Open, Is.EqualTo(new[] { (before[0], 10L) }));
            Assert.That(r.Rejected, Is.EqualTo(new[] { (1, before[1], Error.WrongClient),
                (2, before[2], Error.AlreadyIssued), (3, before[3], Error.AlreadyIssued) }));
            Assert.That(events, Is.EqualTo(before));
        }

        [Test]
        public void ReissueAtReturnMinuteStartsNewAge()
        {
            var events = new[] { new Entry("a", "K", 1, Issue), new Entry("a", "K", 7, Return),
                new Entry("a", "K", 7, Return), new Entry("a", "L", 7, Issue) };
            var r = Reconcile(Pallets, 9, Racks, Clients, events);
            Assert.That(r.Open, Is.EqualTo(new[] { (events[3], 2L) }));
            Assert.That(r.Rejected, Is.EqualTo(new[] { (2, events[2], Error.NotIssued) }));
        }

        [Test]
        public void InvalidEntriesDoNotAdvanceTimeOrCloseRack()
        {
            var events = new[] { new Entry("a", "K", -1, Issue), new Entry("a", "K", 4, Issue),
                new Entry("a", "K", 3, Return), new Entry("a", "K", 11, Return),
                new Entry("", "K", 9, Return), new Entry("a", null, 9, Return),
                new Entry("a", "K", 9, (Action)99), new Entry("a", "K", 6, Return) };
            var r = Reconcile(Pallets, 10, Racks, Clients, events);
            Assert.That(r.Status, Is.EqualTo(Outcome.Settled));
            Assert.That(r.Open, Is.Empty);
            Assert.That(r.Rejected, Is.EqualTo(new[] { (0, events[0], Error.InvalidTime),
                (2, events[2], Error.InvalidTime), (3, events[3], Error.InvalidTime),
                (4, events[4], Error.UnknownRack), (5, events[5], Error.UnknownClient),
                (6, events[6], Error.InvalidAction) }));
        }

        [Test]
        public void OldestFirstThenOrdinalAtLongBoundary()
        {
            var events = new[] { new Entry("a", "K", 0, Issue), new Entry("Z", "K", 0, Issue),
                new Entry("C", "L", long.MaxValue, Issue) };
            var r = Reconcile(Pallets, long.MaxValue, Racks, Clients, events);
            Assert.That(r.Rejected, Is.Empty);
            Assert.That(r.Open, Is.EqualTo(new[] { (events[1], long.MaxValue),
                (events[0], long.MaxValue), (events[2], 0L) }));
        }
    }
}
