using Game.Gameplay;
using NUnit.Framework;
using Bay = Game.Gameplay.CableReelBayAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet IDs and lane layouts.
    public class B3606Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SharedBlockerAppearsOnceInDoorAndLaneOrder()
        {
            var lanes = new[] { new[] { "Z", "T", "B", "U", "X" },
                new[] { "W" }, new[] { "A", "V" } };
            var targets = new[] { "V", "U", "T", "T" };
            var result = Bay.Plan(Pallets | CargoFit.Feature.Refrigeration, lanes, targets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Bay.Outcome.Success, result.Status);
            CollectionAssert.AreEqual(new[] { "Z", "B", "A" }, result.Blockers);
            CollectionAssert.AreEqual(new[] { "Z", "T", "B", "U", "X" }, lanes[0]);
            CollectionAssert.AreEqual(new[] { "V", "U", "T", "T" }, targets);
        }

        [Test]
        public void DoorTargetNeedsNoRemoval()
        {
            var result = Bay.Plan(Pallets, new[] { new string[0], new[] { "T", "X" } }, new[] { "T" });
            Assert.AreEqual(Bay.Outcome.Success, result.Status);
            Assert.AreEqual(0, result.Blockers.Count);
        }

        [Test]
        public void EmptyStopIsValid()
        {
            var result = Bay.Plan(Pallets, new[] { new[] { "A" } }, new string[0]);
            Assert.AreEqual(Bay.Outcome.Success, result.Status);
            Assert.AreEqual(0, result.Blockers.Count);
        }

        [Test]
        public void UnknownDeclarationSkipsInput()
        {
            var result = Bay.Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Bay.Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(0, result.Blockers.Count);
        }

        [Test]
        public void MissingPalletsSkipsInput()
        {
            var result = Bay.Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Bay.Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(0, result.Blockers.Count);
        }

        private static void Invalid(string[][] lanes, string[] targets)
        {
            var result = Bay.Plan(Pallets, lanes, targets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Bay.Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Blockers.Count);
        }

        [Test]
        public void UnknownOrdinalTargetDiscardsPartialPlan()
        {
            Invalid(new[] { new[] { "A", "T" } }, new[] { "T", "t" });
        }

        [Test]
        public void DuplicateEvenBeyondTargetsIsInvalid()
        {
            Invalid(new[] { new[] { "A", "T" }, new[] { "A" } }, new[] { "T" });
            Invalid(new[] { new[] { "T", "T" } }, new[] { "T" });
        }

        [Test]
        public void RejectsMissingCollectionsAndLane()
        {
            Invalid(null, new string[0]);
            Invalid(new string[0][], null);
            Invalid(new string[][] { null }, new string[0]);
        }

        [Test]
        public void RejectsBlankIdentifiers()
        {
            foreach (string id in new[] { null, "", " " })
            {
                Invalid(new[] { new[] { "T", id } }, new[] { "T" });
                Invalid(new[] { new[] { "T" } }, new[] { id });
            }
        }
    }
}
