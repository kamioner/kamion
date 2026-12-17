using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryStopStack;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3308Tests
    {
        [Test]
        public void MovesOnlyTheCrateBetweenTargets()
        {
            Check(new[] { ("1", "A"), ("2", "B"), ("3", "A"), ("4", "B") },
                Outcome.Success, new[] { "2" }, new[] { "2" });
        }

        [Test]
        public void UsesStackOrderAndRestoresInReverse()
        {
            Check(new[] { ("z", "a"), ("1", "A"), ("a", "C"), ("2", "A") },
                Outcome.Success, new[] { "z", "a" }, new[] { "a", "z" });
        }

        [Test]
        public void AccessibleTargetNeedsNoMoves()
            => Check(new[] { ("1", "A"), ("2", "B") }, Outcome.Success);

        [Test]
        public void MissingBranchHasNoSolution()
            => Check(new[] { ("1", "a") }, Outcome.NoSolution);

        [Test]
        public void EmptyStackHasNoSolution()
            => Check(System.Array.Empty<(string, string)>(), Outcome.NoSolution);

        [Test]
        public void RejectsDuplicateBelowTarget()
            => Check(new[] { ("1", "A"), ("1", "B") }, Outcome.InvalidData);

        [Test]
        public void RejectsBlankCrate()
            => Check(new[] { (" ", "A") }, Outcome.InvalidData);

        [Test]
        public void RejectsEmptyDestination()
            => Check(new[] { ("1", "") }, Outcome.InvalidData);

        [Test]
        public void RejectsBlankStop()
            => Check(new[] { ("1", "A") }, Outcome.InvalidData, branch: " ");

        [Test]
        public void RejectsMissingStack()
            => Check(null, Outcome.InvalidData);

        [Test]
        public void UnknownSkipsValidation()
            => Check(null, Outcome.Unknown, declared: null);

        [Test]
        public void IncompatibleSkipsValidation()
            => Check(null, Outcome.Incompatible, declared: Feature.Refrigeration);

        private static void Check((string, string)[] stack, Outcome expected,
            string[] remove = null, string[] restore = null,
            string branch = "A", Feature? declared = Feature.Pallets)
        {
            var before = stack?.Clone();
            var plan = Plan(declared, branch, stack);
            Assert.AreEqual(expected, plan.Status);
            CollectionAssert.AreEqual(remove ?? System.Array.Empty<string>(), plan.Remove);
            CollectionAssert.AreEqual(restore ?? System.Array.Empty<string>(), plan.Restore);
            if (stack != null) Assert.AreEqual(before, stack);
        }
    }
}
