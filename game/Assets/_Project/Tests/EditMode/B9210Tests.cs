using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Wash = Game.Gameplay.CragWashBatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional wash programs and returns.
    public class B9210Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FifoSplitsAcrossSeveralLoadsAndSkipsUnusedPrograms()
        {
            var result = Wash.Plan(Pallets, new[] { ("P", 4), ("unused", 2) },
                new[] { ("Z", "P", 3), ("A", "P", 7), ("B", "P", 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Wash.Outcome.Planned, result.Status);
            var loads = result.Batches.ToArray();
            Assert.AreEqual(3, loads.Length);
            CollectionAssert.AreEqual(new[] { ("Z", 3), ("A", 1) }, loads[0].Contents);
            CollectionAssert.AreEqual(new[] { ("A", 4) }, loads[1].Contents);
            CollectionAssert.AreEqual(new[] { ("A", 2), ("B", 1) }, loads[2].Contents);
            CollectionAssert.AreEqual(new[] { 0, 0, 1 }, loads.Select(x => x.Free));
        }

        [Test]
        public void PartialProgramsStaySeparateInOrdinalOrder()
        {
            var programs = new[] { ("a", 5), ("Z", 4) };
            var returns = new[] { ("r3", "a", 1), ("r2", "Z", 2), ("r1", "a", 1) };
            var loads = Wash.Plan(Pallets, programs, returns, 2).Batches.ToArray();
            CollectionAssert.AreEqual(new[] { "Z", "a" }, loads.Select(x => x.ProgramId));
            CollectionAssert.AreEqual(new[] { 2, 3 }, loads.Select(x => x.Free));
            CollectionAssert.AreEqual(new[] { ("r2", 2) }, loads[0].Contents);
            CollectionAssert.AreEqual(new[] { ("r3", 1), ("r1", 1) }, loads[1].Contents);
            var blocked = Wash.Plan(Pallets, programs, returns, 1);
            Assert.AreEqual(Wash.Outcome.Infeasible, blocked.Status);
            Assert.IsNull(blocked.Batches);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Wash.Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Wash.Outcome.CargoBlocked, unknown.Status);
            Assert.IsNull(unknown.Batches);
            var missing = Wash.Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.AreEqual(Wash.Outcome.CargoBlocked, missing.Status);
            Assert.IsNull(missing.Batches);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndReturnsBeforePlanning()
        {
            var programs = new[] { ("P", 2), ("Q", 1) };
            var returns = new[] { ("r", "P", 1) };
            const Wash.Outcome invalid = Wash.Outcome.InvalidData;
            Assert.AreEqual(invalid, Wash.Plan(Pallets, null, returns).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, programs, null).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, new[] { (" ", 1) }, returns).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, new[] { ("P", 0) }, returns).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, new[] { ("P", 1), ("P", 2) }, returns).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, programs, new[] { ("", "P", 1) }).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, programs, new[] { ("r", "p", 1) }).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, programs, new[] { ("r", "P", 0) }).Status);
            Assert.AreEqual(invalid, Wash.Plan(Pallets, programs, returns, -1).Status);
            var duplicate = Wash.Plan(Pallets, programs, new[] { ("r", "P", 1), ("r", "Q", 1) }, 0);
            Assert.AreEqual(invalid, duplicate.Status);
            Assert.IsNull(duplicate.Batches);
        }

        [Test]
        public void LargeTotalsAndExactFillDoNotWrapOrLeaveEmptyLoad()
        {
            var returns = new[] { ("r", "P", int.MaxValue), ("s", "P", int.MaxValue) };
            var loads = Wash.Plan(Pallets, new[] { ("P", int.MaxValue) }, returns, 2).Batches;
            CollectionAssert.AreEqual(new[] { 0, 0 }, loads.Select(x => x.Free));
            Assert.AreEqual(Wash.Outcome.Infeasible,
                Wash.Plan(Pallets, new[] { ("P", 1) }, returns, int.MaxValue).Status);
            Assert.IsEmpty(Wash.Plan(Pallets, new[] { ("P", 1) },
                new (string, string, int)[0], 0).Batches);
        }

        [Test]
        public void PlanningIsRepeatableAndIsolatedFromInputChanges()
        {
            var programs = new[] { ("P", 2) };
            var returns = new[] { ("z", "P", 3), ("a", "P", 1) };
            var first = Wash.Plan(Pallets, programs, returns).Batches;
            var second = Wash.Plan(Pallets, programs, returns).Batches;
            CollectionAssert.AreEqual(new[] { ("P", 2) }, programs);
            CollectionAssert.AreEqual(new[] { ("z", "P", 3), ("a", "P", 1) }, returns);
            programs[0] = ("P", 1);
            returns[0] = ("x", "P", 1);
            CollectionAssert.AreEqual(new[] { ("z", 2), ("z", 1), ("a", 1) },
                first.SelectMany(x => x.Contents));
            CollectionAssert.AreEqual(first.SelectMany(x => x.Contents), second.SelectMany(x => x.Contents));
        }
    }
}
