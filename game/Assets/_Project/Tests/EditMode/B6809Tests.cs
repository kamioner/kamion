using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryDetour;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional stops and simulation minutes.
    public class B6809Tests
    {
        private const F Full = F.Pallets | F.Refrigeration;
        private static readonly Stop Pickup = new Stop("P", 0, 100, 4);
        private static readonly Stop Sort = new Stop("S", 0, 100, 5);

        [Test]
        public void WaitingAbsorbsDetourAndFirstTieWins()
        {
            var route = new[] {
                new Leg(new Stop("Z", 20, 25, 5), 5, 6, 10),
                new Leg(new Stop("A", 40, 45, 5), 5, 5, 6),
                new Leg(Sort, 5, 8, 8)
            };
            var result = Evaluate(Full, 0, route, Pickup);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(Status.Feasible, result.Outcome);
            Assert.AreEqual(0, result.Best.Value.BeforeLegIndex);
            Assert.AreEqual(55L, result.Best.Value.FinishMinute);
            Assert.AreEqual(0L, result.Best.Value.DeltaMinutes);
        }

        [Test]
        public void LaterInsertionWinsAndInputSurvivesRepeat()
        {
            var route = new[] {
                new Leg(new Stop("p", 0, 60, 2), 5, 10, 10),
                new Leg(Sort, 5, 3, 4)
            };
            var copy = (Leg[])route.Clone();
            var first = Evaluate(Full, 0, route, Pickup);
            Assert.AreEqual(1, first.Best.Value.BeforeLegIndex);
            Assert.AreEqual(17L, first.Best.Value.PlannedFinishMinute);
            Assert.AreEqual(23L, first.Best.Value.FinishMinute);
            Assert.AreEqual(6L, first.Best.Value.DeltaMinutes);
            Assert.AreEqual(first.Best, Evaluate(Full, 0, route, Pickup).Best);
            CollectionAssert.AreEqual(copy, route);
        }

        [Test]
        public void EarlyPickupMissesDownstreamWindowAndLaterPickupIsClosed()
        {
            var route = new[] {
                new Leg(new Stop("A", 0, 30, 2), 5, 1, 5),
                new Leg(new Stop("B", 0, 14, 2), 5, 0, 1),
                new Leg(Sort, 2, 0, 1)
            };
            var result = Evaluate(Full, 0, route, new Stop("P", 0, 7, 4));
            Assert.AreEqual(Status.Infeasible, result.Outcome);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void PickupWaitAndSortingEndAcrossMidnight()
        {
            var route = new[] { new Leg(new Stop("S", 1430, 1450, 5), 5, 1, 2) };
            var best = Evaluate(Full, 1435, route, new Stop("P", 1440, 1443, 3)).Best.Value;
            Assert.AreEqual(1445L, best.PlannedFinishMinute);
            Assert.AreEqual(1450L, best.FinishMinute);
            Assert.AreEqual(5L, best.DeltaMinutes);
        }

        [Test]
        public void ZeroServiceStillCannotStartAtClose()
        {
            var route = new[] { new Leg(new Stop("S", 0, 10, 0), 1, 1, 5) };
            Assert.AreEqual(Status.Infeasible, Evaluate(Full, 0, route, Pickup).Outcome);
            Assert.AreEqual(Status.Infeasible, Evaluate(Full, 0, route, new Stop("P", 0, 1, 0)).Outcome);
        }

        [Test]
        public void ImpossibleBaselineHasNoComparison()
        {
            var result = Evaluate(Full, 0, new[] { new Leg(Sort, 96, 1, 1) }, Pickup);
            Assert.AreEqual(Status.Infeasible, result.Outcome);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void RejectsMalformedRouteAndOverflow()
        {
            var leg = new Leg(Sort, 1, 2, 3);
            void Invalid(Leg[] route, long start = 0)
            {
                var result = Evaluate(Full, start, route, Pickup);
                Assert.AreEqual(Status.InvalidData, result.Outcome);
                Assert.IsNull(result.Best);
            }
            Invalid(null);
            Invalid(new Leg[0]);
            Invalid(new[] { leg }, -1);
            Invalid(new[] { leg, leg });
            Invalid(new[] { new Leg(Pickup, 1, 1, 1) });
            Invalid(new[] { new Leg(new Stop(" ", 0, 1, 0), 0, 0, 0) });
            Invalid(new[] { new Leg(new Stop("A", 2, 2, 0), 0, 0, 0) });
            Invalid(new[] { new Leg(new Stop("A", 0, 2, -1), 0, 0, 0) });
            Invalid(new[] { new Leg(Sort, -1, 1, 1) });
            Invalid(new[] { new Leg(Sort, 0, -1, 1) });
            Invalid(new[] { new Leg(Sort, 0, 1, -1) });
            Invalid(new[] { leg }, long.MaxValue);
            Invalid(new[] { new Leg(Sort, 1, 1, long.MaxValue) });
            Assert.AreEqual(Status.InvalidData, Evaluate(Full, 0, new[] { leg }, default).Outcome);
        }

        private static void Blocked(F? declared, CargoFit.Verdict fit, params F[] missing)
        {
            var result = Evaluate(declared, -1, null, default);
            Assert.AreEqual(Status.EquipmentBlocked, result.Outcome);
            Assert.AreEqual(fit, result.Fit);
            CollectionAssert.AreEqual(missing, result.Missing);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void UnknownDeclaration()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((F)8, CargoFit.Verdict.Unknown);
        }

        [Test]
        public void MissingPallets() => Blocked(F.Refrigeration, CargoFit.Verdict.Incompatible, F.Pallets);

        [Test]
        public void MissingRefrigeration() => Blocked(F.Pallets, CargoFit.Verdict.Incompatible, F.Refrigeration);

        [Test]
        public void MissingBoth() => Blocked(F.None, CargoFit.Verdict.Incompatible, F.Pallets, F.Refrigeration);
    }
}
