using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibrarySealScan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate and seal IDs.
    public class B3307Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Pair[] Plan() => new[] { new Pair("B", "2"), new Pair("A", "1") };

        [Test]
        public void CorrectPairsReleaseEvenWithRepeatedScan()
        {
            var plan = Plan();
            var scans = new[] { plan[1], plan[0], plan[1] };
            var r = Check(Pallets, plan, scans);
            Assert.IsTrue(r.Fit == CargoFit.Verdict.Compatible);
            Assert.IsTrue(r.Status == Decision.Release);
            Assert.IsTrue(r.SharedSeals.Count == 0);
            Assert.IsTrue(plan[0].Crate == "B" && scans[1].Crate == "B");
        }

        [Test]
        public void SwappedSealsKeepFullSetButFailBothPairs()
        {
            var r = Check(Pallets, Plan(), new[] { new Pair("B", "1"), new Pair("A", "2") });
            Assert.IsTrue(r.Status == Decision.Hold);
            Assert.IsTrue(r.Mismatches.Count == 2);
            Assert.IsTrue(r.Mismatches[0] == ("A", "1", "2"));
            Assert.IsTrue(r.Mismatches[1] == ("B", "2", "1"));
            Assert.IsTrue(r.Missing.Count == 0 && r.Foreign.Count == 0 && r.SharedSeals.Count == 0);
        }

        [Test]
        public void ForeignCratesAlsoParticipateInSealReuse()
        {
            var r = Check(Pallets, Plan(), new[] { new Pair("a", "1"), new Pair("A", "1"), new Pair("Z", "1") });
            Assert.IsTrue(r.Status == Decision.Hold);
            Assert.IsTrue(r.Missing.Count == 1 && r.Missing[0] == "B");
            Assert.IsTrue(r.Foreign.Count == 2 && r.Foreign[0] == "Z" && r.Foreign[1] == "a");
            Assert.IsTrue(r.SharedSeals.Count == 1 && r.SharedSeals[0] == "1");
            Assert.IsTrue(r.Mismatches.Count == 0);
        }

        [Test]
        public void CorrectReadDoesNotEraseConflictingRead()
        {
            var wrong = new Pair("A", "2");
            var r = Check(Pallets, Plan(), new[] { wrong, Plan()[0], Plan()[1], wrong });
            Assert.IsTrue(r.Status == Decision.Hold);
            Assert.IsTrue(r.Mismatches.Count == 1 && r.Mismatches[0] == ("A", "1", "2"));
            Assert.IsTrue(r.SharedSeals.Count == 1 && r.SharedSeals[0] == "2");
        }

        [Test]
        public void NoReadsMeansAllMissing()
        {
            var r = Check(Pallets, Plan(), new Pair[0]);
            Assert.IsTrue(r.Status == Decision.Hold);
            Assert.IsTrue(r.Missing.Count == 2 && r.Missing[0] == "A" && r.Missing[1] == "B");
        }

        [Test]
        public void InvalidInputsNeverRelease()
        {
            Assert.IsTrue(Check(Pallets, null, Plan()).Status == Decision.InvalidData);
            Assert.IsTrue(Check(Pallets, Plan(), null).Status == Decision.InvalidData);
            Assert.IsTrue(Check(Pallets, new Pair[0], Plan()).Status == Decision.InvalidData);
            Assert.IsTrue(Check(Pallets, new[] { new Pair(" ", "1") }, Plan()).Status == Decision.InvalidData);
            Assert.IsTrue(Check(Pallets, Plan(), new[] { new Pair("A", "") }).Status == Decision.InvalidData);
            Assert.IsTrue(Check(Pallets, new[] { Plan()[0], new Pair("B", "3") }, Plan()).Status == Decision.InvalidData);
            Assert.IsTrue(Check(Pallets, new[] { Plan()[0], new Pair("C", "2") }, Plan()).Status == Decision.InvalidData);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var r = Check(null, null, null);
            Assert.IsTrue(r.Fit == CargoFit.Verdict.Unknown);
            Assert.IsTrue(r.Status == Decision.NotChecked);
        }

        [Test]
        public void IncompatibleSkipsComparison()
        {
            var r = Check(CargoFit.Feature.None, Plan(), new Pair[0]);
            Assert.IsTrue(r.Fit == CargoFit.Verdict.Incompatible);
            Assert.IsTrue(r.Status == Decision.NotChecked && r.Missing.Count == 0);
        }
    }
}
