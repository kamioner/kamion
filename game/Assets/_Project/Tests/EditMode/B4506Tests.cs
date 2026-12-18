using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraDeparture;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic times in simulation minutes.
    public class B4506Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Check(Result result, CargoFit.Verdict cargo, Outcome status,
            long? minute = null, string hall = null)
        {
            Assert.AreEqual(cargo, result.Cargo);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(minute, result.LatestDepartureMinute);
            Assert.AreEqual(hall, result.LimitingHallId);
        }

        [Test]
        public void EarlierHallLimitsAndReadyAtDeadlineWorks()
        {
            var route = new[] { new Stop("Z", 20, 10, 100), new Stop("A", 15, 5, 150) };
            Check(Calculate(Pallets, 70, route), CargoFit.Verdict.Compatible, Outcome.Feasible, 70, "Z");
            Assert.AreEqual("Z", route[0].HallId);
            Assert.AreEqual("A", route[1].HallId);
            Check(Calculate(Pallets, 71, route), CargoFit.Verdict.Compatible, Outcome.Infeasible);
        }

        [Test]
        public void LastHallCountsBothLegsAcrossMidnight()
        {
            var route = new[] { new Stop("Z", 20, 10, 1470), new Stop("A", 15, 5, 1480) };
            Check(Calculate(Pallets | CargoFit.Feature.LooseBulk, 1400, route),
                CargoFit.Verdict.Compatible, Outcome.Feasible, 1430, "A");
        }

        [Test]
        public void TiesUseOrdinalIdRegardlessOfPosition()
        {
            var a = new Stop("a", 0, 0, 0);
            var z = new Stop("Z", 0, 0, 0);
            Check(Calculate(Pallets, 0, new[] { a, z }), CargoFit.Verdict.Compatible, Outcome.Feasible, 0, "Z");
            Check(Calculate(Pallets, 0, new[] { z, a }), CargoFit.Verdict.Compatible, Outcome.Feasible, 0, "Z");
        }

        [Test]
        public void CargoGatePrecedesRouteValidation()
        {
            Check(Calculate(null, -1, null), CargoFit.Verdict.Unknown, Outcome.NoPlan);
            Check(Calculate((CargoFit.Feature)128, 0, null), CargoFit.Verdict.Unknown, Outcome.NoPlan);
            Check(Calculate(CargoFit.Feature.None, 0, null), CargoFit.Verdict.Incompatible, Outcome.NoPlan);
        }

        [Test]
        public void MissingOrRepeatedHallsAreInvalidEvenAfterMissedDeadline()
        {
            var late = new Stop("X", 1, 0, 0);
            Check(Calculate(Pallets, 0, null), CargoFit.Verdict.Compatible, Outcome.InvalidData);
            Invalid();
            Invalid(default(Stop));
            Invalid(new Stop("", 0, 0, 0));
            Invalid(new Stop(" ", 0, 0, 0));
            Invalid(late, late);
            Check(Calculate(Pallets, 0, new[] { late }), CargoFit.Verdict.Compatible, Outcome.Infeasible);
        }

        [Test]
        public void NegativeMinutesAreInvalid()
        {
            Check(Calculate(Pallets, -1, new[] { new Stop("X", 0, 0, 0) }),
                CargoFit.Verdict.Compatible, Outcome.InvalidData);
            Invalid(new Stop("X", -1, 0, 0));
            Invalid(new Stop("X", 0, -1, 0));
            Invalid(new Stop("X", 0, 0, -1));
        }

        [Test]
        public void MaximumMinuteIsValidButDurationOverflowIsInvalid()
        {
            const long max = long.MaxValue;
            var full = new Stop("X", max, 0, max);
            Check(Calculate(Pallets, 0, new[] { full }), CargoFit.Verdict.Compatible, Outcome.Feasible, 0, "X");
            Check(Calculate(Pallets, max, new[] { new Stop("Y", 0, 0, max) }),
                CargoFit.Verdict.Compatible, Outcome.Feasible, max, "Y");
            Invalid(new Stop("X", max, 1, max));
            Invalid(full, new Stop("Y", 1, 0, max));
        }

        private static void Invalid(params Stop[] route)
        {
            Check(Calculate(Pallets, 0, route), CargoFit.Verdict.Compatible, Outcome.InvalidData);
        }
    }
}
