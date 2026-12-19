using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoFlip;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional module IDs and connector codes.
    public sealed class B8502Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MinimumIsRepeatableAndPreservesInputOrder()
        {
            var modules = new[]
            {
                new Module("z", "B", "A", true),
                new Module("Z", "B", "B", true),
                new Module("a", "B", "C", false),
                new Module("b", "D", "C", true)
            };
            var original = (Module[])modules.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Solve(Pallets | CargoFit.Feature.LooseBulk, modules, "A", "D");
                Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.Status, Is.EqualTo(Outcome.Solved));
                Assert.That(result.Solution.FlipCount, Is.EqualTo(2));
                Assert.That(result.Solution.Flipped, Is.EqualTo(new[] { true, false, false, true }));
                Assert.That(modules, Is.EqualTo(original));
            }
        }

        [Test]
        public void LocallyValidChainMissesRequiredExit()
        {
            var modules = new[] { new Module("1", "A", "B", true), new Module("2", "C", "B", true) };
            var result = Solve(Pallets, modules, "A", "B");
            Assert.That(result.Status, Is.EqualTo(Outcome.Impossible));
            Assert.That(result.Solution, Is.Null);
            Assert.That(Solve(Pallets, modules, "A", "C").Solution.Flipped, Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void LockedModuleCannotBeReversed()
        {
            var modules = new[] { new Module("x", "A", "B", false) };
            Assert.That(Solve(Pallets, modules, "B", "A").Status, Is.EqualTo(Outcome.Impossible));
            Assert.That(Solve(Pallets, modules, "A", "B").Solution.FlipCount, Is.Zero);
        }

        [Test]
        public void ConnectorCodesAreCaseSensitive()
        {
            var modules = new[] { new Module("x", "A", "B", true), new Module("y", "b", "C", true) };
            Assert.That(Solve(Pallets, modules, "A", "C").Status, Is.EqualTo(Outcome.Impossible));
        }

        [Test]
        public void InvalidDataTakesPriorityOverBrokenChain()
        {
            var x = new Module("x", "B", "C", true);
            CheckInvalid(null);
            CheckInvalid(new Module[0]);
            CheckInvalid(new[] { x, x });
            CheckInvalid(new[] { x, default(Module) });
            CheckInvalid(new[] { new Module(" ", "A", "B", true) });
            CheckInvalid(new[] { new Module("x", null, "B", true) });
            CheckInvalid(new[] { new Module("x", "A", "", false) });
            CheckInvalid(new[] { x }, " ");
            CheckInvalid(new[] { x }, "B", null);
        }

        static void CheckInvalid(Module[] modules, string entrance = "A", string exit = "C")
        {
            var result = Solve(Pallets, modules, entrance, exit);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.Solution, Is.Null);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckBlocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Solve(declared, null, null, null);
            Assert.That(result.Verdict, Is.EqualTo(expected));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Solution, Is.Null);
        }
    }
}
