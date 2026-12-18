using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.ExhibitStack.Crate;
using Status = Game.Gameplay.ExhibitStack.Status;

namespace Game.Tests.EditMode
{
    public class B2906Tests
    {
        // WORKING_VALUE
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Check(CargoFit.Feature? declared, string stop, Crate[][] stacks,
            Status expected, params string[] ids)
        {
            var result = ExhibitStack.Plan(declared, stop, stacks);
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.Count, Is.EqualTo(ids.Length));
            Assert.That(result.RemovedIds, Is.EqualTo(ids));
        }

        [Test]
        public void ChecksDeclarationBeforeReadingStacks()
        {
            Check(null, null, null, Status.Unknown);
            Check(CargoFit.Feature.None, null, null, Status.Incompatible);
        }

        [Test]
        public void CountsSharedBlockerOnceAndPreservesStackOrder()
        {
            Check(Pallets, "T", new[]
            {
                new[] { new Crate("Z", "X"), new Crate("1", "T"), new Crate("2", "T") }
            }, Status.Success, "Z");

            Check(Pallets, "T", new[]
            {
                new[] { new Crate("Z", "X"), new Crate("1", "T"), new Crate("B", "t"),
                        new Crate("2", "T"), new Crate("below", "X") },
                new[] { new Crate("skip", "X") },
                new[] { new Crate("A", "X"), new Crate("3", "T") }
            }, Status.Success, "Z", "B", "A");
        }

        [Test]
        public void DistinguishesDirectAccessFromMissingStop()
        {
            var stacks = new[] { new[] { new Crate("1", "T"), new Crate("2", "X") } };
            Check(Pallets, "T", stacks, Status.Success);
            Check(Pallets, "t", stacks, Status.NoSolution);
        }

        [Test]
        public void RejectsMalformedLoadsWithoutPartialResults()
        {
            Check(Pallets, "T", null, Status.InvalidInput);
            Check(Pallets, "T", new Crate[][] { null }, Status.InvalidInput);
            Check(Pallets, " ", new Crate[0][], Status.InvalidInput);
            Check(Pallets, "T", new[] { new[] { new Crate("", "T") } }, Status.InvalidInput);
            Check(Pallets, "T", new[] { new[] { new Crate("1", null) } }, Status.InvalidInput);
            Check(Pallets, "T", new[]
            {
                new[] { new Crate("Z", "X"), new Crate("1", "T") },
                new[] { new Crate("Z", "Y") }
            }, Status.InvalidInput);
        }
    }
}
