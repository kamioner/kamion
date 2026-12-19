using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryUnloadAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample pallet IDs, rows and plans.
    public class B8211Tests
    {
        private const CargoFit.Feature Cold = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void InterleavesIndependentRowsWithOrdinalIds()
        {
            var rows = new[] { new[] { "A", "B" }, new string[0], new[] { "a", "C" } };
            var result = Check(Cold | CargoFit.Feature.LooseBulk, rows, new[] { "a", "A", "C", "B" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Feasible, result.Operation.Status);
            Assert.IsNull(result.Operation.BlockedStep);
            Assert.IsNull(result.Operation.BlockedPallet);
            Assert.AreEqual(0, result.Operation.Obstacles.Count);
        }

        [Test]
        public void StopsAtFirstBlockAndPreservesDoorOrder()
        {
            var rows = new[] { new[] { "X", "Z", "A", "B" }, new[] { "C", "D" } };
            var plan = new[] { "X", "B", "D", "C", "A", "Z" };
            for (int run = 0; run < 2; run++)
            {
                var result = Check(Cold, rows, plan).Operation;
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.AreEqual(2, result.BlockedStep);
                Assert.AreEqual("B", result.BlockedPallet);
                CollectionAssert.AreEqual(new[] { "Z", "A" }, result.Obstacles);
                CollectionAssert.AreEqual(new[] { "X", "Z", "A", "B" }, rows[0]);
                CollectionAssert.AreEqual(new[] { "C", "D" }, rows[1]);
                CollectionAssert.AreEqual(new[] { "X", "B", "D", "C", "A", "Z" }, plan);
            }
        }

        [Test]
        public void FirstStepBlockIsASnapshot()
        {
            var rows = new[] { new[] { "A", "B" } };
            var result = Check(Cold, rows, new[] { "B", "A" }).Operation;
            rows[0][0] = "X";
            Assert.AreEqual(1, result.BlockedStep);
            CollectionAssert.AreEqual(new[] { "A" }, result.Obstacles);
        }

        [Test]
        public void MissingPalletInvalidatesEvenABlockedPlan()
        {
            var result = Check(Cold, new[] { new[] { "A", "B" } }, new[] { "B" }).Operation;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.BlockedStep);
            Assert.AreEqual(0, result.Obstacles.Count);
        }

        [Test]
        public void RejectsMalformedDefinitions()
        {
            var plan = new[] { "A", "B" };
            Invalid(null, plan);
            Invalid(new string[][] { null }, plan);
            Invalid(new[] { new[] { "A" }, new[] { "A" } }, plan);
            foreach (string id in new[] { null, "", " ", " B", "B " })
                Invalid(new[] { new[] { "A", id } }, new[] { "A", id });
        }

        [Test]
        public void RejectsMalformedPlansBeforeSimulation()
        {
            var rows = new[] { new[] { "A", "B" } };
            Invalid(rows, null);
            Invalid(rows, new[] { "B", "B" });
            Invalid(rows, new[] { "B", "X" });
            Invalid(rows, new[] { "A", null });
            Invalid(rows, new[] { "A", "B", "C" });
        }

        private static void Invalid(string[][] rows, string[] plan)
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Cold, rows, plan).Operation.Status);
        }

        [Test]
        public void EmptyLoadHasNoSteps()
        {
            Assert.AreEqual(Outcome.Feasible, Check(Cold, new string[0][], new string[0]).Operation.Status);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Gate(null, CargoFit.Verdict.Unknown);
            Gate((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Gate(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Gate(CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible);
            Gate(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void Gate(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Operation);
        }
    }
}
