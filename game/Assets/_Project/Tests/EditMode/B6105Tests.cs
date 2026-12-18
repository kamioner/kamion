using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FossilTourSpine;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic specimen and crate IDs.
    public class B6105Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;
        static readonly Crate A = new Crate("box-A", "A");
        static readonly Crate B = new Crate("box-B", "B");

        [Test]
        public void InterleavesStacksInAssemblyOrder()
        {
            var run = Unpack(P | CargoFit.Feature.LooseBulk, new[] { "B", "A", "a" },
                new[] { new[] { A, new Crate("box-a", "a") }, Array.Empty<Crate>(), new[] { B } });
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Verdict);
            Assert.AreEqual(Outcome.Complete, run.Operation.Status);
            CollectionAssert.AreEqual(new[] { "B", "A", "a" }, run.Operation.Prefix);
            Assert.IsNull(run.Operation.RequiredPartId);
            Assert.IsNull(run.Operation.BlockingCrateId);
        }

        [Test]
        public void EmptyOrderCompletes()
        {
            var op = Unpack(P, Array.Empty<string>(), Array.Empty<Crate[]>()).Operation;
            Assert.AreEqual(Outcome.Complete, op.Status);
            Assert.IsEmpty(op.Prefix);
        }

        [Test]
        public void FirstMissingStopsBeforeAvailablePart()
        {
            var op = Unpack(P, new[] { "A", "x", "B" }, new[] { new[] { A, B } }).Operation;
            Assert.AreEqual(Outcome.Missing, op.Status);
            CollectionAssert.AreEqual(new[] { "A" }, op.Prefix);
            Assert.AreEqual("x", op.RequiredPartId);
            Assert.IsNull(op.BlockingCrateId);
        }

        [Test]
        public void EmptyCargoIsMissing()
        {
            var op = Unpack(P, new[] { "A" }, Array.Empty<Crate[]>()).Operation;
            Assert.AreEqual(Outcome.Missing, op.Status);
            Assert.IsEmpty(op.Prefix);
        }

        [Test]
        public void CannotMoveAnUnrequestedCrate()
        {
            var op = Unpack(P, new[] { "B" }, new[] { new[] { A, B } }).Operation;
            Assert.AreEqual(Outcome.Blocked, op.Status);
            Assert.IsEmpty(op.Prefix);
            Assert.AreEqual("box-A", op.BlockingCrateId);
        }

        [Test]
        public void ReportsCurrentTopAfterPartialUnloadWithoutMutation()
        {
            var order = new[] { "A", "B", "missing" };
            var stack = new[] { A, new Crate("z", "C"), new Crate("a", "D"), B };
            var original = (Crate[])stack.Clone();
            var stacks = new[] { stack };
            for (int i = 0; i < 2; i++)
            {
                var op = Unpack(P, order, stacks).Operation;
                Assert.AreEqual(Outcome.Blocked, op.Status);
                CollectionAssert.AreEqual(new[] { "A" }, op.Prefix);
                Assert.AreEqual("B", op.RequiredPartId);
                Assert.AreEqual("z", op.BlockingCrateId);
                CollectionAssert.AreEqual(original, stacks[0]);
                CollectionAssert.AreEqual(new[] { "A", "B", "missing" }, order);
            }
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void FitStopsBeforeValidation(int? flags, CargoFit.Verdict expected)
        {
            var run = Unpack((CargoFit.Feature?)flags, null, null);
            Assert.AreEqual(expected, run.Verdict);
            Assert.IsNull(run.Operation);
        }

        [Test]
        public void RejectsMalformedManifestEvenBeyondFirstFailure()
        {
            var order = new[] { "missing" };
            var stacks = new[] { new[] { A } };
            Assert.Throws<ArgumentNullException>(() => Unpack(P, null, stacks));
            Assert.Throws<ArgumentNullException>(() => Unpack(P, order, null));
            Assert.Throws<ArgumentException>(() => Unpack(P, order, new Crate[][] { null }));
            Assert.Throws<ArgumentException>(() => Unpack(P, new[] { "A", "A" }, stacks));
            Assert.Throws<ArgumentException>(() => Unpack(P, new[] { " " }, stacks));
            Assert.Throws<ArgumentException>(() => Unpack(P, order, new[] { new[] { new Crate(null, "B") } }));
            Assert.Throws<ArgumentException>(() => Unpack(P, order, new[] { new[] { new Crate("b", "") } }));
            Assert.Throws<ArgumentException>(() => Unpack(P, order, new[] { stacks[0], new[] { new Crate(A.Id, "B") } }));
            Assert.Throws<ArgumentException>(() => Unpack(P, order, new[] { stacks[0], new[] { new Crate("b", "A") } }));
        }
    }
}
