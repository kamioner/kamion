using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RinkStops;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, routes and loads are synthetic.
    public class B5008Tests
    {
        private static readonly string[] Route = { "Z", "B", "A" };
        private static readonly Pallet First = new Pallet("p", "Z");

        [Test]
        public void RechecksBothTopsAfterEveryLiftAndLeavesInputsIntact()
        {
            var left = new[] { First, new Pallet("A", "Z"), new Pallet("b", "B") };
            var right = new[] { new Pallet("q", "Z"), new Pallet("a", "A") };
            var stacks = new[] { new Stack("R", right), new Stack("L", left) };
            var result = Plan(Feature.Pallets | Feature.Refrigeration, Route, stacks);
            Assert.AreEqual(Status.Ready, result.State);
            Assert.AreEqual(new[] { "p", "A", "q", "b", "a" }, result.Sequence);
            Assert.AreEqual(result.Sequence, Plan(Feature.Pallets, Route, stacks).Sequence);
            Assert.AreEqual(result.Sequence, Plan(Feature.Pallets, Route,
                new[] { stacks[1], stacks[0] }).Sequence);
            Assert.AreEqual(new[] { "Z", "B", "A" }, Route);
            Assert.AreEqual("R", stacks[0].Id);
            Assert.AreEqual(First, left[0]);
            Assert.AreEqual("q", right[0].Id);
            Assert.IsNull(result.BlockedId);
            Assert.IsNull(result.ObstacleId);
        }

        [Test]
        public void ReportsCurrentTopAtFirstBlockedStopWithoutPartialPlan()
        {
            var stacks = new[]
            {
                new Stack("L", First, new Pallet("top", "A"), new Pallet("z", "B")),
                new Stack("R", new Pallet("ok", "B"), new Pallet("lid", "A"),
                    new Pallet("middle", "A"), new Pallet("Z", "B"))
            };
            var result = Plan(Feature.Pallets, Route, stacks);
            Assert.AreEqual(Status.Blocked, result.State);
            Assert.AreEqual("Z", result.BlockedId);
            Assert.AreEqual("lid", result.ObstacleId);
            Assert.AreEqual(0, result.Sequence.Count);
            Assert.AreEqual("lid", Plan(Feature.Pallets, Route, stacks).ObstacleId);
        }

        [Test]
        public void RouteOrderWinsOverOrdinalAcrossStops()
        {
            var result = Plan(Feature.Pallets, Route, new[]
            {
                new Stack("L", new Pallet("x", "A"), new Pallet("a", "B")),
                new Stack("R", new Pallet("y", "B"), First)
            });
            Assert.AreEqual("p", result.BlockedId);
            Assert.AreEqual("y", result.ObstacleId);
        }

        [Test]
        public void SinglePalletWithUnusedStackAndStop()
        {
            var result = Plan(Feature.Pallets, Route, new[] { new Stack("s"), new Stack("S", First) });
            Assert.AreEqual(Status.Ready, result.State);
            Assert.AreEqual(new[] { "p" }, result.Sequence);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, null, null).State);
            Assert.AreEqual(Status.Unknown, Plan((Feature)128, null, null).State);
            Assert.AreEqual(Status.Incompatible, Plan(Feature.None, null, null).State);
            var stacks = new[] { new Stack("S", First) };
            Assert.AreEqual(0, Plan(null, Route, stacks).Sequence.Count);
            Assert.AreEqual(0, Plan(Feature.LooseBulk, Route, stacks).Sequence.Count);
        }

        [Test]
        public void RejectsMissingOrDuplicateDefinitionsAndEmptyLoads()
        {
            var valid = new[] { new Stack("s", First) };
            void Invalid(string[] route, params Stack[] stacks)
            {
                var result = Plan(Feature.Pallets, route, stacks);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.AreEqual(0, result.Sequence.Count);
                Assert.IsNull(result.BlockedId);
            }

            Invalid(null, valid);
            Invalid(new string[0], valid);
            Invalid(new[] { "Z", " " }, valid);
            Invalid(new[] { "Z", "Z" }, valid);
            Invalid(new[] { "z" }, valid);
            Invalid(Route, null);
            Invalid(Route);
            Invalid(Route, new Stack("s"));
            Invalid(Route, new Stack(" ", First));
            Invalid(Route, new Stack("s", null));
            Invalid(Route, valid[0], new Stack("s"));
            Invalid(Route, valid[0], new Stack("t", First));
            Invalid(Route, new Stack("s", new Pallet(null, "Z")));
            Invalid(Route, new Stack("s", new Pallet("p", null)));
            Invalid(Route, new Stack("s", new Pallet("x", "A"), First, First));
        }
    }
}
