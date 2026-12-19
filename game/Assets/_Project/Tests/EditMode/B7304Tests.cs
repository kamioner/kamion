using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetBanners;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic plans and stock.
    public class B7304Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IssuesOneCurrentCopyPerActiveCode()
        {
            var plan = new[] { new Sector("B", 1, true), new Sector("A", 2, true) };
            var stock = new[] { new Banner("z", "A", 2), new Banner("0", "A", 1),
                new Banner("b", "B", 1), new Banner("Z", "A", 2) };
            var run = Issue(Pallets | CargoFit.Feature.LooseBulk, plan, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.IsTrue(run.Allocation.Complete);
            Assert.AreEqual(new[] { "Z", "b" }, run.Allocation.Issued.Select(x => x.Id));
            Assert.AreEqual(new[] { "0" }, run.Allocation.Outdated.Select(x => x.Id));
            Assert.AreEqual(new[] { "z" }, run.Allocation.Surplus.Select(x => x.Id));
        }

        [Test]
        public void ClosedSectorNeedsNothing()
        {
            var result = Issue(Pallets, new[] { new Sector("A", 2, false) },
                new[] { new Banner("old", "A", 1), new Banner("current", "A", 2) }).Allocation;
            Assert.IsTrue(result.Complete);
            Assert.IsEmpty(result.Issued);
            Assert.AreEqual("current", result.Surplus.Single().Id);
            Assert.AreEqual("old", result.Outdated.Single().Id);
        }

        [Test]
        public void ShortageKeepsPartialAllocationAndExactMissingVersions()
        {
            var plan = new[] { new Sector("a", 1, true), new Sector("A", int.MaxValue, true),
                new Sector("B", 2, true) };
            var result = Issue(Pallets, plan, new[] { new Banner("1", "a", 1),
                new Banner("2", "A", 1), new Banner("3", "X", 1) }).Allocation;
            Assert.IsFalse(result.Complete);
            Assert.AreEqual(new[] { plan[1], plan[2] }, result.Missing);
            Assert.AreEqual("1", result.Issued.Single().Id);
            Assert.AreEqual(new[] { "2", "3" }, result.Outdated.Select(x => x.Id));
            Assert.IsEmpty(result.Surplus);
        }

        [Test]
        public void EmptyStockDoesNotCoverActiveSector()
        {
            var sector = new Sector("A", int.MaxValue, true);
            Assert.AreEqual(sector, Issue(Pallets, new[] { sector }, Array.Empty<Banner>()).Allocation.Missing.Single());
            Assert.IsTrue(Issue(Pallets, Array.Empty<Sector>(), Array.Empty<Banner>()).Allocation.Complete);
        }

        [Test]
        public void CargoGatePrecedesInputAccess()
        {
            var unknown = Issue(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var unsupported = Issue((CargoFit.Feature)int.MaxValue, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Allocation);
            var blocked = Issue(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Allocation);
        }

        [Test]
        public void RejectsMalformedDefinitions()
        {
            var plan = new[] { new Sector("A", 1, true) };
            var stock = new[] { new Banner("1", "A", 1) };
            Assert.Throws<ArgumentNullException>(() => Issue(Pallets, null, stock));
            Assert.Throws<ArgumentNullException>(() => Issue(Pallets, plan, null));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, new[] { new Sector(null, 1, true) }, stock));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, new[] { new Sector("A", 0, true) }, stock));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, plan, new[] { new Banner(" ", "A", 1) }));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, plan, new[] { new Banner("1", " A", 1) }));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, plan, new[] { new Banner("1", "A", int.MinValue) }));
        }

        [Test]
        public void RejectsConflictingCodesAndReusedIds()
        {
            var sector = new Sector("A", 1, true);
            var banner = new Banner("1", "A", 1);
            Assert.Throws<ArgumentException>(() => Issue(Pallets,
                new[] { sector, new Sector("A", 2, false) }, new[] { banner }));
            Assert.Throws<ArgumentException>(() => Issue(Pallets,
                new[] { sector }, new[] { banner, new Banner("1", "B", 2) }));
        }

        [Test]
        public void RepeatedAndReversedSnapshotsGiveSameAllocationWithoutMutation()
        {
            var plan = new[] { new Sector("B", 1, true), new Sector("A", 1, true) };
            var stock = new[] { new Banner("b", "A", 1), new Banner("a", "A", 1) };
            var originalPlan = plan.ToArray();
            var originalStock = stock.ToArray();
            var first = Issue(Pallets, plan, stock).Allocation;
            var again = Issue(Pallets, plan, stock).Allocation;
            var reversed = Issue(Pallets, plan.Reverse(), stock.Reverse()).Allocation;
            Assert.AreEqual(originalPlan, plan);
            Assert.AreEqual(originalStock, stock);
            Assert.AreEqual(first.Issued, again.Issued);
            Assert.AreEqual(first.Issued, reversed.Issued);
            Assert.AreEqual(first.Surplus, reversed.Surplus);
            Assert.AreEqual(first.Missing, reversed.Missing);
        }
    }
}
