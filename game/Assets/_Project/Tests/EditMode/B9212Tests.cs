using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragSetTrace;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional loan and scan IDs.
    public class B9212Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CreditsOwnerOnceEvenAfterRescanAtHome()
        {
            var result = Compare(Pallets, new[] { ("S", "A") },
                new[] { ("S", "B"), ("S", "A"), ("S", "C") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan;
            Assert.AreEqual(1, plan.ReturnedCount);
            Assert.IsTrue(plan.Complete);
            Assert.AreEqual("A", plan.Events[0].OwnerId);
            Assert.AreEqual("B", plan.Events[0].HallId);
            Assert.IsTrue(plan.Events[0].ForeignHall);
            Assert.AreEqual(ScanKind.Returned, plan.Events[0].Kind);
            Assert.AreEqual(ScanKind.Duplicate, plan.Events[1].Kind);
            Assert.IsFalse(plan.Events[1].ForeignHall);
            Assert.AreEqual(ScanKind.Duplicate, plan.Events[2].Kind);
        }

        [Test]
        public void KeepsUnknownScansAndOrdersMissingOrdinallyWithoutMutation()
        {
            var loans = new[] { ("a", "B"), ("Z", "A"), ("A", "A") };
            var scans = new[] { ("x", "B"), ("A", "A"), ("x", "A") };
            var first = Compare(Pallets, loans, scans).Plan;
            var second = Compare(Pallets, loans, scans).Plan;
            Assert.AreEqual(new[] { ("Z", "A"), ("a", "B") }, first.Missing);
            Assert.IsFalse(first.Complete);
            Assert.AreEqual(1, first.ReturnedCount);
            Assert.AreEqual(ScanKind.UnknownId, first.Events[0].Kind);
            Assert.IsNull(first.Events[0].OwnerId);
            Assert.IsFalse(first.Events[0].ForeignHall);
            Assert.AreEqual("A", first.Events[1].SetId);
            Assert.AreEqual(ScanKind.UnknownId, first.Events[2].Kind);
            Assert.AreEqual(first.Events, second.Events);
            Assert.AreEqual(first.Missing, second.Missing);
            Assert.AreEqual(new[] { ("a", "B"), ("Z", "A"), ("A", "A") }, loans);
            Assert.AreEqual(new[] { ("x", "B"), ("A", "A"), ("x", "A") }, scans);
        }

        [Test]
        public void GatesBeforeReadingRows()
        {
            var unknown = Compare(null, null, null);
            var blocked = Compare(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndScans()
        {
            var empty = Array.Empty<(string, string)>();
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { ("S", "A"), ("S", "B") }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { (" ", "A") }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { ("S", "") }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, empty, new[] { ("", "A") }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, empty, new[] { ("S", " ") }));
        }
    }
}
