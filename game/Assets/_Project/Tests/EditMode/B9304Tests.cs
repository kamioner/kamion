using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RegattaPontoonStack;

namespace Game.Tests.EditMode
{
    // Fictional scenario dimensions in mm (WORKING_VALUE).
    public class B9304Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesOrderAndSplitsOnLimitAndType()
        {
            var input = new[] {
                new Segment("z", "A", 40), new Segment("b", "A", 30),
                new Segment("a", "A", 20), new Segment("c", "a", 10),
                new Segment("d", "A", 10)
            };
            var before = (Segment[])input.Clone();
            var result = Pack(Pallets, input, 10, 5, 100);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(4, result.Stacks.Count);
            CheckStack(result.Stacks[0], "A", 0, 2, 85);
            CheckStack(result.Stacks[1], "A", 2, 3, 30);
            CheckStack(result.Stacks[2], "a", 3, 4, 20);
            CheckStack(result.Stacks[3], "A", 4, 5, 20);
            var repeat = Pack(Pallets, input, 10, 5, 100);
            CollectionAssert.AreEqual(result.Stacks, repeat.Stacks);
            CollectionAssert.AreEqual(before, input);
        }

        private static void CheckStack(Stack stack, string type, int start, int end, int height)
        {
            Assert.AreEqual(type, stack.TypeId);
            Assert.AreEqual(start, stack.Start);
            Assert.AreEqual(end, stack.EndExclusive);
            Assert.AreEqual(height, stack.HeightMm);
        }

        [Test]
        public void LastSpacerHitsLimitExactly()
        {
            var input = new[] {
                new Segment("x", "T", 30), new Segment("X", "T", 30), new Segment("y", "T", 20)
            };
            var exact = Pack(Pallets, input, 10, 5, 100);
            Assert.AreEqual(1, exact.Stacks.Count);
            CheckStack(exact.Stacks[0], "T", 0, 3, 100);
            var lower = Pack(Pallets, input, 10, 5, 99);
            Assert.AreEqual(2, lower.Stacks.Count);
            CheckStack(lower.Stacks[0], "T", 0, 2, 75);
            CheckStack(lower.Stacks[1], "T", 2, 3, 30);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Pack(null, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Stacks);
            var denied = Pack(CargoFit.Feature.LooseBulk, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Fit);
            Assert.AreEqual(Outcome.Blocked, denied.Status);
            Assert.IsNull(denied.Stacks);
        }

        [Test]
        public void RejectsInvalidManifestEvenAfterOversizedItem()
        {
            var s = new Segment("x", "T", 100);
            Invalid(null);
            Invalid(new[] { s, s });
            Invalid(new[] { new Segment(" ", "T", 1) });
            Invalid(new[] { new Segment("x", null, 1) });
            Invalid(new[] { new Segment("x", "T", 0) });
            Invalid(new[] { s }, 0);
            Invalid(new[] { s }, 1, -1);
            Invalid(new[] { s }, 1, 0, 0);
        }

        private static void Invalid(Segment[] input, int pallet = 1, int spacer = 0, int limit = 100)
        {
            var result = Pack(Pallets, input, pallet, spacer, limit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Stacks);
        }

        [Test]
        public void NoPartialPlanOrIntegerWrap()
        {
            var input = new[] { new Segment("x", "T", 1), new Segment("y", "T", int.MaxValue) };
            var failed = Pack(Pallets, input, 1, 0, int.MaxValue);
            Assert.AreEqual(Outcome.Infeasible, failed.Status);
            Assert.IsNull(failed.Stacks);
            input[1] = new Segment("y", "T", int.MaxValue - 1);
            var split = Pack(Pallets, input, 1, int.MaxValue, int.MaxValue);
            Assert.AreEqual(2, split.Stacks.Count);
            CheckStack(split.Stacks[1], "T", 1, 2, int.MaxValue);
        }

        [Test]
        public void EmptyManifestNeedsNoPallet()
        {
            var result = Pack(Pallets, new Segment[0], 10, 0, 100);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(0, result.Stacks.Count);
        }
    }
}
