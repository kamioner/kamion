using System;
using Game.Gameplay;
using NUnit.Framework;
using Reason = Game.Gameplay.UnassignedTrips.Reason;

namespace Game.Tests.EditMode
{
    public class B1103Tests
    {
        [Test]
        public void SeparatesRecoveryFromRemovalAndReasonChange()
        {
            // WORKING_VALUE
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var c = Guid.NewGuid();
            var before = new[] { (a, Reason.MissingEntry), (b, Reason.MissingEntry), (c, Reason.MissingEntry) };
            var after = new[] { (c, Reason.BlankBranchId) };
            var remaining = new[] { b, c };

            var delta = BranchRepairDelta.Compare(before, new[] { a, b, c }, after, remaining);
            CollectionAssert.AreEqual(new[] { b }, delta.RecoveredTripIds);
            CollectionAssert.AreEqual(new[] { (c, Reason.MissingEntry, Reason.BlankBranchId) }, delta.ReasonChanges);

            var repeated = BranchRepairDelta.Compare(after, remaining, after, remaining);
            Assert.IsEmpty(repeated.RecoveredTripIds);
            Assert.IsEmpty(repeated.ReasonChanges);
        }

        [Test]
        public void ExcludesTripsOutsideEitherExplicitSet()
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var c = Guid.NewGuid();
            var before = new[] { (a, Reason.MissingEntry), (b, Reason.MissingEntry), (c, Reason.MissingEntry) };
            var after = new[] { (c, Reason.BlankBranchId) };

            var delta = BranchRepairDelta.Compare(before, new[] { a }, after, new[] { b, c });
            Assert.IsEmpty(delta.RecoveredTripIds);
            Assert.IsEmpty(delta.ReasonChanges);
        }
    }
}
