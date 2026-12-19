using Game.Gameplay;
using NUnit.Framework;
using Model = Game.Gameplay.OrienteerStack;
using Stack = Game.Gameplay.OrienteerStack.Stack;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B8006Tests
    {
        // WORKING_VALUE: synthetic crate and stack IDs, top first.
        static Stack[] Load() => new[]
        {
            new Stack("R", new[] { "r", "z", "a", "finish" }),
            new Stack("L", new[] { "A", "B" })
        };

        [Test]
        public void InterleavedOrderEmptiesBothStacks()
        {
            var result = Model.Check(Feature.Pallets | Feature.Refrigeration, Load(),
                new[] { "A", "r", "B", "z", "a", "finish" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Model.Outcome.Completed, result.Operation.Status);
            Assert.AreEqual(6, result.Operation.IssuedCount);
            Assert.IsEmpty(result.Operation.Blockers);
            Assert.IsNull(result.Operation.StackId);
            Assert.IsNull(result.Operation.TargetId);
        }

        [Test]
        public void OtherStackStillBlocked()
        {
            var op = Model.Check(Feature.Pallets, Load(), new[] { "r", "B", "finish" }).Operation;
            Assert.AreEqual(Model.Outcome.Blocked, op.Status);
            Assert.AreEqual(1, op.IssuedCount);
            Assert.AreEqual("L", op.StackId);
            Assert.AreEqual("B", op.TargetId);
            CollectionAssert.AreEqual(new[] { "A" }, op.Blockers);
        }

        [Test]
        public void FirstBlockagePreservesPhysicalOrderAndInputs()
        {
            var stacks = Load();
            var order = new[] { "r", "finish", "B" };
            for (int pass = 0; pass < 2; pass++)
            {
                var op = Model.Check(Feature.Pallets, stacks, order).Operation;
                Assert.AreEqual(Model.Outcome.Blocked, op.Status);
                Assert.AreEqual(1, op.IssuedCount);
                Assert.AreEqual("R", op.StackId);
                Assert.AreEqual("finish", op.TargetId);
                CollectionAssert.AreEqual(new[] { "z", "a" }, op.Blockers);
            }
            CollectionAssert.AreEqual(new[] { "r", "finish", "B" }, order);
            CollectionAssert.AreEqual(new[] { "r", "z", "a", "finish" }, stacks[0].TopFirst);
            CollectionAssert.AreEqual(new[] { "A", "B" }, stacks[1].TopFirst);
        }

        [Test]
        public void BlockedFromStart()
        {
            var op = Model.Check(Feature.Pallets, Load(), new[] { "finish" }).Operation;
            Assert.AreEqual(0, op.IssuedCount);
            CollectionAssert.AreEqual(new[] { "r", "z", "a" }, op.Blockers);
        }

        [Test]
        public void EmptyOrderNeedsNoCrates()
        {
            var op = Model.Check(Feature.Pallets, new[] { new Stack("S", new string[0]) },
                new string[0]).Operation;
            Assert.AreEqual(Model.Outcome.Completed, op.Status);
            Assert.AreEqual(0, op.IssuedCount);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Model.Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Operation);
            var bits = Model.Check((Feature)8, Load(), new[] { "r" });
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Fit);
            Assert.IsNull(bits.Operation);
            var missing = Model.Check(Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Operation);
        }

        static void Invalid(Stack[] stacks, params string[] order)
        {
            Assert.AreEqual(Model.Outcome.InvalidData,
                Model.Check(Feature.Pallets, stacks, order).Operation.Status);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Invalid(null);
            Invalid(new[] { new Stack(" ", new string[0]) });
            Invalid(new[] { new Stack("S", null) });
            Invalid(new[] { new Stack("S", new[] { " " }) });
            Invalid(new[] { new Stack("S", new[] { "x", "x" }) });
            Invalid(new[] { new Stack("S", new[] { "x" }), new Stack("T", new[] { "x" }) });
            Invalid(new[] { new Stack("S", new[] { "x" }), new Stack("S", new[] { "y" }) });
        }

        [Test]
        public void InvalidRequestsEvenAfterBlockage()
        {
            Invalid(Load(), null);
            Invalid(Load(), (string)null);
            Invalid(Load(), " ");
            Invalid(Load(), "r", "r");
            Invalid(Load(), "B", "unknown");
            Invalid(new Stack[0], "r");
        }
    }
}
