using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CableReelYardBalance;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjne identyfikatory bębnów i magazynów.
    public class B3615Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Location[] Empty = new Location[0];

        private static void Check(Result result, CargoFit.Verdict fit, Outcome status,
            string missing = "", string extra = "", string moved = "", string ambiguous = "")
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(missing, string.Join(",", result.Missing));
            Assert.AreEqual(extra, string.Join(",", result.Extra));
            Assert.AreEqual(moved, string.Join(",", result.Moved));
            Assert.AreEqual(ambiguous, string.Join(",", result.Ambiguous));
        }

        [Test]
        public void ReconcilesOncePerIdWithoutChangingInputs()
        {
            var plan = new[] { new Location("a", "P"), new Location("Z", "P"),
                new Location("M", "P"), new Location("K", "P") };
            var scans = new[] { new Location("M", "p"), new Location("M", "p"),
                new Location("K", "P"), new Location("E", "Q"), new Location("E", "Q") };
            var beforePlan = (Location[])plan.Clone();
            var beforeScans = (Location[])scans.Clone();
            Check(Compare(Pallets, plan, scans), CargoFit.Verdict.Compatible,
                Outcome.Completed, "Z,a", "E", "M");
            Assert.IsTrue(System.Linq.Enumerable.SequenceEqual(beforePlan, plan));
            Assert.IsTrue(System.Linq.Enumerable.SequenceEqual(beforeScans, scans));
        }

        [Test]
        public void ConflictsOverrideExtraMatchAndMoveInEitherOrder()
        {
            var plan = new[] { new Location("A", "P"), new Location("B", "P") };
            var scans = new[] { new Location("X", "Q"), new Location("X", "R"),
                new Location("B", "Q"), new Location("B", "R"), new Location("A", "P"),
                new Location("A", "R"), new Location("A", "P") };
            Check(Compare(Pallets, plan, scans), CargoFit.Verdict.Compatible,
                Outcome.Completed, ambiguous: "A,B,X");
            System.Array.Reverse(scans);
            Check(Compare(Pallets, plan, scans), CargoFit.Verdict.Compatible,
                Outcome.Completed, ambiguous: "A,B,X");
        }

        [Test]
        public void EmptyInventoryIsBalanced()
        {
            Check(Compare(Pallets, Empty, Empty), CargoFit.Verdict.Compatible, Outcome.Completed);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            Check(Compare(null, null, null), CargoFit.Verdict.Unknown, Outcome.Skipped);
            Check(Compare((CargoFit.Feature)8, null, null), CargoFit.Verdict.Unknown, Outcome.Skipped);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            Check(Compare(CargoFit.Feature.None, null, null), CargoFit.Verdict.Incompatible,
                Outcome.Skipped);
        }

        [Test]
        public void RejectsDuplicatePlanIdsEvenForSameYard()
        {
            foreach (var yard in new[] { "P", "Q" })
                Check(Compare(Pallets, new[] { new Location("A", "P"), new Location("A", yard) },
                    Empty), CargoFit.Verdict.Compatible, Outcome.InvalidData);
        }

        [Test]
        public void InvalidRowsAndNullListsReturnNoPartialResults()
        {
            var valid = new[] { new Location("A", "P") };
            foreach (var bad in new Location[][] { null, new[] { default(Location) },
                new[] { new Location(" ", "P") }, new[] { new Location("B", "") } })
            {
                Check(Compare(Pallets, bad, valid), CargoFit.Verdict.Compatible, Outcome.InvalidData);
                Check(Compare(Pallets, valid, bad), CargoFit.Verdict.Compatible, Outcome.InvalidData);
            }
        }
    }
}
