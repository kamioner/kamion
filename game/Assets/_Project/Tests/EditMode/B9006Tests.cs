using NUnit.Framework;
using static Game.Gameplay.GlazingRackAccess;

namespace Game.Tests
{
    // WORKING_VALUE: fikcyjne pakiety i punkty dostawy.
    public sealed class B9006Tests
    {
        [Test]
        public void StopsAtDeepestMatchAndRestoresInReverse()
        {
            var stack = new[] { new Package("B", "x"), new Package("Z", "y"),
                new Package("A", "x"), new Package("2", "p"), new Package("1", "p"),
                new Package("C", "z") };
            var result = Plan(stack, "p");
            Assert.That(result.Outcome, Is.EqualTo(Status.Success));
            Assert.That(result.RemoveIds, Is.EqualTo(new[] { "B", "Z", "A", "2", "1" }));
            Assert.That(result.RestoreIds, Is.EqualTo(new[] { "A", "Z", "B" }));
        }

        [Test]
        public void ForeignSheetSeparatesTwoDeliveries()
        {
            var result = Plan(new[] { new Package("a", "p"), new Package("b", "P"),
                new Package("A", "p") }, "p");
            Assert.That(result.Outcome, Is.EqualTo(Status.Success));
            Assert.That(result.RemoveIds, Is.EqualTo(new[] { "a", "b", "A" }));
            Assert.That(result.RestoreIds, Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void InvalidDataNeverReturnsPartialPlan()
        {
            var item = new Package("1", "p");
            AssertEmpty(Plan(null, "p"), Status.InvalidInput);
            AssertEmpty(Plan(new[] { item }, " "), Status.InvalidInput);
            AssertEmpty(Plan(new[] { item, new Package("1", "x") }, "p"), Status.InvalidInput);
            AssertEmpty(Plan(new[] { new Package(null, "x") }, "p"), Status.InvalidInput);
            AssertEmpty(Plan(new[] { new Package("2", " ") }, "p"), Status.InvalidInput);
        }

        [Test]
        public void MissingStopHasNoSolution()
        {
            AssertEmpty(Plan(new Package[0], "p"), Status.NoSolution);
            AssertEmpty(Plan(new[] { new Package("1", "x") }, "p"), Status.NoSolution);
        }

        static void AssertEmpty(Result result, Status expected)
        {
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.RemoveIds, Is.Empty);
            Assert.That(result.RestoreIds, Is.Empty);
        }

        [Test]
        public void RepeatedPlansLeaveStackUnchanged()
        {
            var stack = new[] { new Package("2", "x"), new Package("1", "p") };
            var before = (Package[])stack.Clone();
            var first = Plan(stack, "p");
            Assert.That(stack, Is.EqualTo(before));
            var second = Plan(stack, "p");
            Assert.That(second.Outcome, Is.EqualTo(first.Outcome));
            Assert.That(second.RemoveIds, Is.EqualTo(first.RemoveIds));
            Assert.That(second.RestoreIds, Is.EqualTo(first.RestoreIds));
            Assert.That(stack, Is.EqualTo(before));
        }
    }
}
