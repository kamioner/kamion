using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GlassArtAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample routes and loads.
    public class B5506Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] Route = { "Z", "B", "A" };

        [Test]
        public void ConsecutiveCratesLeaveTogetherAndOtherRowWaits()
        {
            var rows = new[] {
                new Row("left", new Crate("z2", "Z"), new Crate("z1", "Z"), new Crate("b", "B")),
                new Row("right", new Crate("a", "A"))
            };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, Route, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsTrue(result.Plan.Accessible);
            Assert.IsNull(result.Plan.BlockedStopId);
            Assert.AreEqual(0, result.Plan.Blocks.Count);
        }

        [Test]
        public void FirstFailureReportsOnePairPerAffectedRowInOrdinalOrder()
        {
            var rows = new[] {
                new Row("a", new Crate("z", "Z"), new Crate("b", "B"), new Crate("x", "A"),
                    new Crate("y", "B"), new Crate("c", "B")),
                new Row("Z", new Crate("p", "A"), new Crate("q", "A"), new Crate("r", "B")),
                new Row("other", new Crate("s", "A"))
            };
            var plan = Check(Pallets, Route, rows).Plan;
            Assert.IsFalse(plan.Accessible);
            Assert.AreEqual("B", plan.BlockedStopId);
            Assert.AreEqual(2, plan.Blocks.Count);
            Assert.AreEqual(("Z", "p", "r"), Pair(plan.Blocks[0]));
            Assert.AreEqual(("a", "x", "y"), Pair(plan.Blocks[1]));
        }

        static (string, string, string) Pair(Block b) => (b.RowId, b.BlockingId, b.BlockedId);

        [Test]
        public void StopsAtFirstFailureAndLeavesInputsIntact()
        {
            var crates = new[] { new Crate("b", "B"), new Crate("z", "Z") };
            var rows = new[] { new Row("R", crates), new Row("L", new Crate("a", "A"), new Crate("d", "B")) };
            var first = Check(Pallets, Route, rows).Plan;
            var again = Check(Pallets, Route, rows).Plan;
            Assert.AreEqual("Z", first.BlockedStopId);
            Assert.AreEqual(1, first.Blocks.Count);
            Assert.AreEqual(("R", "b", "z"), Pair(first.Blocks[0]));
            Assert.AreEqual(first.BlockedStopId, again.BlockedStopId);
            CollectionAssert.AreEqual(first.Blocks, again.Blocks);
            Assert.AreEqual("R", rows[0].Id);
            Assert.AreEqual("b", crates[0].Id);
            CollectionAssert.AreEqual(new[] { "Z", "B", "A" }, Route);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Check(null, null, null);
            var missing = Check(CargoFit.Feature.None, Route, new Row[0]);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void InvalidDefinitionsAndReferencesProduceNoPlan()
        {
            var row = new Row("R", new Crate("id", "Z"));
            Invalid(null, row);
            Invalid(Route, null);
            Invalid(new[] { "Z", "Z" }, row);
            Invalid(new[] { "Z", " " }, row);
            Invalid(Route, new Row(" "));
            Invalid(Route, new Row("L", null));
            Invalid(Route, row, new Row("R"));
            Invalid(Route, row, new Row("L", new Crate("id", "B")));
            Invalid(Route, new Row("L", new Crate("", "B")));
            Invalid(Route, new Row("L", new Crate("x", null)));
            Invalid(Route, new Row("L", new Crate("x", "B"), new Crate("y", "Z"), new Crate("u", "b")));
        }

        static void Invalid(string[] route, params Row[] rows)
        {
            var result = Check(Pallets, route, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.IsNull(result.Plan);
        }
    }
}
