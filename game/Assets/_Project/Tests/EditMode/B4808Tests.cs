using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandleCart;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample scans, cart limits and distances.
    public class B4808Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void NoPlan(Result result, CargoFit.Verdict verdict, Outcome status)
        {
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.IsNull(result.Trips);
            Assert.IsNull(result.WalkingMeters);
        }

        [Test]
        public void KeepsScanOrderAndStopsAtFirstNonFittingCarton()
        {
            var scans = new[] { new Carton("Z", 7), new Carton("a", 8),
                new Carton("A", 2), new Carton("B", 1) };
            var original = (Carton[])scans.Clone();
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, scans, 10, 4, 17);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(3, result.Trips.Count);
            Assert.AreEqual(new[] { "Z" }, result.Trips[0]);
            Assert.AreEqual(new[] { "a", "A" }, result.Trips[1]);
            Assert.AreEqual(new[] { "B" }, result.Trips[2]);
            Assert.AreEqual(85L, result.WalkingMeters);
            Assert.AreEqual(original, scans);
        }

        [Test]
        public void SlotsForceReturnEvenWithMassToSpare()
        {
            var result = Plan(Pallets, new[] { new Carton("C", 1), new Carton("B", 1),
                new Carton("A", 1) }, 10, 2, 5);
            Assert.AreEqual(2, result.Trips.Count);
            Assert.AreEqual(new[] { "C", "B" }, result.Trips[0]);
            Assert.AreEqual(new[] { "A" }, result.Trips[1]);
            Assert.AreEqual(15L, result.WalkingMeters);
        }

        [Test]
        public void EmptyScansNeedNoWalking()
        {
            var result = Plan(Pallets, new Carton[0], 10, 1, long.MaxValue);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(0, result.Trips.Count);
            Assert.AreEqual(0L, result.WalkingMeters);
        }

        [Test]
        public void ExactLimitsNeedOnlyOneLeg()
        {
            var result = Plan(Pallets, new[] { new Carton("X", 10) }, 10, 1, long.MaxValue);
            Assert.AreEqual(1, result.Trips.Count);
            Assert.AreEqual(long.MaxValue, result.WalkingMeters);
        }

        [Test]
        public void OverweightHasNoPartialPlan()
        {
            NoPlan(Plan(Pallets, new[] { new Carton("X", 5), new Carton("Y", 11) }, 10, 1, 5),
                CargoFit.Verdict.Compatible, Outcome.Overweight);
        }

        [Test]
        public void CargoFitPrecedesScanValidation()
        {
            NoPlan(Plan(null, null, 0, 0, -1), CargoFit.Verdict.Unknown, Outcome.NotEvaluated);
            NoPlan(Plan(CargoFit.Feature.None, null, 0, 0, -1),
                CargoFit.Verdict.Incompatible, Outcome.NotEvaluated);
        }

        [Test]
        public void RejectsInvalidScansEvenAfterOverweight()
        {
            foreach (var scan in new[] { new Carton(null, 1), new Carton("", 1),
                new Carton(" ", 1), new Carton("X", 1), new Carton("Y", 0), new Carton("Y", -1) })
                NoPlan(Plan(Pallets, new[] { new Carton("X", 11), scan }, 10, 2, 5),
                    CargoFit.Verdict.Compatible, Outcome.InvalidData);
        }

        [Test]
        public void RejectsMissingListAndInvalidLimits()
        {
            var scans = new[] { new Carton("X", 1) };
            NoPlan(Plan(Pallets, null, 1, 1, 1), CargoFit.Verdict.Compatible, Outcome.InvalidData);
            NoPlan(Plan(Pallets, scans, 0, 1, 1), CargoFit.Verdict.Compatible, Outcome.InvalidData);
            NoPlan(Plan(Pallets, scans, 1, 0, 1), CargoFit.Verdict.Compatible, Outcome.InvalidData);
            NoPlan(Plan(Pallets, scans, 1, 1, -1), CargoFit.Verdict.Compatible, Outcome.InvalidData);
        }

        [Test]
        public void AvoidsMassOverflowAndRejectsDistanceOverflow()
        {
            var scans = new[] { new Carton("X", long.MaxValue), new Carton("Y", 1) };
            var result = Plan(Pallets, scans, long.MaxValue, 2, 0);
            Assert.AreEqual(2, result.Trips.Count);
            Assert.AreEqual(0L, result.WalkingMeters);
            NoPlan(Plan(Pallets, scans, long.MaxValue, 2, long.MaxValue / 3 + 1),
                CargoFit.Verdict.Compatible, Outcome.InvalidData);
        }
    }
}
