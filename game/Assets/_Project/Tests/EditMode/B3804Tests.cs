using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardPressScale;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses and counts in all scenarios.
    public class B3804Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(994, -6, Status.OutsideTolerance)]
        [TestCase(995, -5, Status.WithinTolerance)]
        [TestCase(1000, 0, Status.WithinTolerance)]
        [TestCase(1005, 5, Status.WithinTolerance)]
        [TestCase(1006, 6, Status.OutsideTolerance)]
        public void CompareTicket(int loaded, int difference, Status expected)
        {
            var types = new[] { new Packaging("b", 10), new Packaging("B", 20) };
            var loads = new[] { new Load("b", 2), new Load("B", 1), new Load("b", 1) };
            var result = Weigh(Pallets | CargoFit.Feature.Refrigeration, loaded, 700, 250, 5, types, loads);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(250L + difference, result.NetKg);
            Assert.AreEqual((long)difference, result.DifferenceKg);
            Assert.AreEqual("b", types[0].Id);
            Assert.AreEqual(2L, loads[0].Count);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((CargoFit.Feature)9, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        [TestCase(Pallets, Status.InvalidData)]
        public void GateBeforeValidation(CargoFit.Feature? declared, Status expected)
        {
            var result = Weigh(declared, -1, 0, -1, -1, null, null);
            Assert.AreEqual(expected, result.Outcome);
            Assert.IsNull(result.NetKg);
            Assert.IsNull(result.DifferenceKg);
        }

        [Test]
        public void ZeroAndExtremeValues()
        {
            var types = new[] { new Packaging("a", 1) };
            var loads = new[] { new Load("a", long.MaxValue - 1) };
            var zero = Weigh(Pallets, long.MaxValue, 1, 0, 0, types, loads);
            Assert.AreEqual(Status.WithinTolerance, zero.Outcome);
            Assert.AreEqual(0L, zero.NetKg);
            Assert.AreEqual(0L, zero.DifferenceKg);
            var low = Weigh(Pallets, long.MaxValue, 1, long.MaxValue, long.MaxValue, types, loads);
            Assert.AreEqual(Status.WithinTolerance, low.Outcome);
            Assert.AreEqual(-long.MaxValue, low.DifferenceKg);
        }

        [Test]
        public void RejectBadInput()
        {
            var a = new Packaging("a", 2);
            var types = new[] { a };
            var loads = new[] { new Load("a", 1) };
            void Reject(long gross, long empty, long ticket, long tolerance, Packaging[] defs, Load[] rows)
            {
                var result = Weigh(Pallets, gross, empty, ticket, tolerance, defs, rows);
                Assert.AreEqual(Status.InvalidData, result.Outcome);
                Assert.IsNull(result.NetKg);
                Assert.IsNull(result.DifferenceKg);
            }

            Reject(4, 5, 0, 0, types, loads);
            Reject(4, 0, 0, 0, types, loads);
            Reject(4, 1, -1, 0, types, loads);
            Reject(4, 1, 0, -1, types, loads);
            Reject(4, 1, 0, 0, null, loads);
            Reject(4, 1, 0, 0, types, null);
            Reject(4, 1, 0, 0, new[] { a, a }, loads);
            Reject(4, 1, 0, 0, new[] { a, new Packaging(" ", 1) }, loads);
            Reject(4, 1, 0, 0, new[] { new Packaging("a", 0) }, loads);
            Reject(4, 1, 0, 0, types, new[] { new Load("", 1) });
            Reject(4, 1, 0, 0, types, new[] { new Load("A", 1) });
            Reject(4, 1, 0, 0, types, new[] { new Load("a", 0) });
            Reject(4, 1, 0, 0, types, new[] { loads[0], loads[0] });
            Reject(long.MaxValue, 1, 0, 0, types, new[] { new Load("a", long.MaxValue) });
        }
    }
}
