using System;
using Game.Gameplay;
using NUnit.Framework;
using Run = Game.Gameplay.LibraryRunReturn;

namespace Game.Tests
{
    public sealed class B8612Tests
    {
        // WORKING_VALUE: fictional branch and copy IDs.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Branches = { "L", "A", "B", "C" };

        [Test]
        public void GroupsByOwnerInVisitOrderWithoutChangingInput()
        {
            var visits = new[] { "C", "B", "L", "A" };
            var copies = new[] { ("Z","A"), ("l","L"), ("c","C"), ("a","A") };
            var before = copies.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var r = Run.Build(Pallets, "L", Branches, visits, copies);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
                Assert.AreEqual(Run.Status.Success, r.State);
                Assert.AreEqual(new[] { "l" }, r.Result.LocalIds);
                Assert.AreEqual(2, r.Result.Stops.Count);
                Assert.AreEqual("C", r.Result.Stops[0].BranchId);
                Assert.AreEqual(new[] { "c" }, r.Result.Stops[0].CopyIds);
                Assert.AreEqual("A", r.Result.Stops[1].BranchId);
                Assert.AreEqual(new[] { "Z", "a" }, r.Result.Stops[1].CopyIds);
                Assert.AreEqual(before, copies);
                Assert.AreEqual(new[] { "C", "B", "L", "A" }, visits);
                Assert.AreEqual(new[] { "L", "A", "B", "C" }, Branches);
            }
        }

        [Test]
        public void AllLocalNeedsNoVisits()
        {
            var r = Run.Build(Pallets, "L", Branches, Array.Empty<string>(),
                new[] { ("z","L"), ("Z","L") });
            Assert.AreEqual(Run.Status.Success, r.State);
            Assert.AreEqual(new[] { "z", "Z" }, r.Result.LocalIds);
            Assert.AreEqual(0, r.Result.Stops.Count);
        }

        [Test]
        public void MissingKnownDestinationGivesNoPartialPlan()
        {
            var r = Run.Build(Pallets, "L", Branches, new[] { "A" },
                new[] { ("a","A"), ("b","B") });
            Assert.AreEqual(Run.Status.Infeasible, r.State);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void RejectsInvalidReferencesAndIds()
        {
            void Invalid(string[] visits, params (string, string)[] copies)
            {
                var r = Run.Build(Pallets, "L", Branches, visits, copies);
                Assert.AreEqual(Run.Status.InvalidData, r.State);
                Assert.IsNull(r.Result);
            }

            Invalid(null);
            Invalid(Branches, null);
            Invalid(new[] { "A", "A" });
            Invalid(new[] { "X" });
            Invalid(Branches, ("a","A"), ("a","L"));
            Invalid(Branches, (" ","L"));
            Invalid(Branches, ("a","x"));
            Invalid(Branches, ("a",null));
        }

        [Test]
        public void UnknownBlocksBeforeValidation()
        {
            var r = Run.Build(null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Fit);
            Assert.AreEqual(Run.Status.Blocked, r.State);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void ExplicitlyMissingPalletsBlocksLocalReturns()
        {
            var r = Run.Build(CargoFit.Feature.None, "L", Branches, Branches,
                new[] { ("a","L") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Fit);
            Assert.AreEqual(Run.Status.Blocked, r.State);
            Assert.IsNull(r.Result);
        }
    }
}
