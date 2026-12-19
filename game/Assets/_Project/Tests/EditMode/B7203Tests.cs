using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsSpokes;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample orders and pack sizes.
    public class B7203Tests
    {
        static readonly (int, long)[] Packs = { (300, 10), (280, 8) };

        [Test]
        public void PoolsBothSidesAndWheelsWithinBranchOnly()
        {
            var side = new Side(300, 2);
            var wheels = new[] {
                new Wheel("3", "a", side, side),
                new Wheel("2", "Z", new Side(280, 9), side),
                new Wheel("1", "Z", side, side)
            };
            var result = Plan(Feature.Pallets | Feature.LooseBulk, wheels, Packs);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(3, result.Lines.Count);
            CheckLine(result.Lines[0], "Z", 280, 9, 2, 7);
            CheckLine(result.Lines[1], "Z", 300, 6, 1, 4);
            CheckLine(result.Lines[2], "a", 300, 4, 1, 6);
            var again = Plan(Feature.Pallets, wheels, Packs);
            Assert.AreEqual(result.Lines.Count, again.Lines.Count);
            for (int i = 0; i < result.Lines.Count; i++)
                Assert.AreEqual(result.Lines[i], again.Lines[i]);
            Assert.AreEqual("3", wheels[0].Id);
            Assert.AreEqual(300, Packs[0].Item1);
        }

        static void CheckLine(Line line, string branch, int mm, long required, long packs, long spare)
        {
            Assert.AreEqual(branch, line.BranchId);
            Assert.AreEqual(mm, line.LengthMm);
            Assert.AreEqual(required, line.Required);
            Assert.AreEqual(packs, line.Packs);
            Assert.AreEqual(spare, line.Spare);
        }

        [Test]
        public void ExactMultipleAndIdenticalSides()
        {
            var side = new Side(300, 10);
            var result = Plan(Feature.Pallets, new[] { new Wheel("w", "A", side, side) }, Packs);
            CheckLine(result.Lines[0], "A", 300, 20, 2, 0);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)9, Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.Refrigeration, Verdict.Incompatible);
        }

        static void CheckBlocked(Feature? declared, Verdict expected)
        {
            var result = Plan(declared, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Lines);
        }

        [Test]
        public void MissingLengthGivesNoPartialOrder()
        {
            var wheel = new Wheel("w", "A", new Side(280, 1), new Side(310, 2));
            var result = Plan(Feature.Pallets, new[] { wheel }, Packs);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Lines);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndOverflow()
        {
            var side = new Side(300, 1);
            var w = new Wheel("w", "A", side, side);
            Invalid(null, Packs);
            Invalid(new[] { w }, null);
            Invalid(new[] { w, w }, Packs);
            Invalid(new[] { new Wheel(null, "A", side, side) }, Packs);
            Invalid(new[] { new Wheel("w", " ", side, side) }, Packs);
            Invalid(new[] { new Wheel(" w", "A", side, side) }, Packs);
            Invalid(new[] { new Wheel("w", "A", new Side(0, 1), side) }, Packs);
            Invalid(new[] { new Wheel("w", "A", side, new Side(300, -1)) }, Packs);
            Invalid(new[] { new Wheel("w", "A", side, new Side(300, 0)) }, Packs);
            Invalid(new[] { w }, new[] { (300, 1L), (300, 2L) });
            Invalid(new[] { w }, new[] { (300, 0L) });
            Invalid(new[] { w }, new[] { (-1, 1L) });
            Invalid(new[] { new Wheel("w", "A", side, new Side(300, long.MaxValue)) }, Packs);
        }

        static void Invalid(Wheel[] wheels, (int, long)[] packs)
        {
            var result = Plan(Feature.Pallets, wheels, packs);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Lines);
        }

        [Test]
        public void RoundsAtLongLimitWithoutMultiplication()
        {
            var w = new Wheel("w", "A", new Side(300, long.MaxValue - 1), new Side(300, 1));
            var result = Plan(Feature.Pallets, new[] { w }, new[] { (300, 2L) });
            CheckLine(result.Lines[0], "A", 300, long.MaxValue, long.MaxValue / 2 + 1, 1);
        }

        [Test]
        public void EmptyOrderNeedsNoPacks()
        {
            var result = Plan(Feature.Pallets, new Wheel[0], new (int, long)[0]);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(0, result.Lines.Count);
        }
    }
}
