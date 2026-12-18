using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CandleDetour;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes and simulation minutes.
    public class B4809Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Stop X = new Stop("X", 0, 100, 2);
        private static readonly Stop A = new Stop("A", 0, 100, 1);
        private static readonly Stop B = new Stop("B", 0, 100, 1);

        private static void NoPlan(Result result, Outcome status,
            CargoFit.Verdict verdict = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(false, result.Best.HasValue);
        }

        private static void Found(Result result, int gap, long minute)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(gap, result.Best.Value.Gap);
            Assert.AreEqual(minute, result.Best.Value.ReturnMinute);
        }

        [Test]
        public void CargoGatePrecedesRouteValidation()
        {
            NoPlan(Evaluate(null, null, -1, null, default, null),
                Outcome.NotEvaluated, CargoFit.Verdict.Unknown);
            NoPlan(Evaluate(CargoFit.Feature.None, null, -1, null, default, null),
                Outcome.NotEvaluated, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void MiddleGapWinsAndInputsStayOrdered()
        {
            var route = new[] { A, B };
            var arcs = new[] {
                new Arc("D","A",2), new Arc("A","B",5), new Arc("B","D",3),
                new Arc("D","X",4), new Arc("X","A",4), new Arc("A","X",1),
                new Arc("X","B",2), new Arc("B","X",6), new Arc("X","D",7)
            };
            Found(Evaluate(Pallets, "D", 0, route, X, arcs), 1, 12);
            Assert.AreEqual(A, route[0]);
            Assert.AreEqual(B, route[1]);
            Assert.AreEqual(new Arc("D","A",2), arcs[0]);
        }

        [Test]
        public void EqualReturnsPreferFirstGap()
        {
            Found(Evaluate(Pallets, "D", 0, new[] { A }, X, new[] {
                new Arc("D","A",1), new Arc("A","X",1), new Arc("X","D",1),
                new Arc("D","X",1), new Arc("X","A",1), new Arc("A","D",1)
            }), 0, 6);
        }

        [Test]
        public void MissingReverseArcLeavesOnlyFinalGap()
        {
            Found(Evaluate(Pallets, "D", 0, new[] { A }, X, new[] {
                new Arc("D","X",1), new Arc("A","D",1), new Arc("D","A",5),
                new Arc("A","X",1), new Arc("X","D",6)
            }), 1, 15);
        }

        [Test]
        public void EmptyRouteWaitsAcrossMidnightAndAllowsExactFinish()
        {
            var arcs = new[] { new Arc("D","X",2), new Arc("X","D",4) };
            Found(Evaluate(Pallets, "D", 1438, new Stop[0],
                new Stop("X",1445,1447,2), arcs), 0, 1451);
            NoPlan(Evaluate(Pallets, "D", 1438, new Stop[0],
                new Stop("X",1445,1446,2), arcs), Outcome.NoSolution);
        }

        [Test]
        public void MissingReturnIsNotInvalidData()
        {
            NoPlan(Evaluate(Pallets, "D", 0, new Stop[0], X,
                new[] { new Arc("D","X",1) }), Outcome.NoSolution);
        }

        [Test]
        public void OnlyLaterStopMissesFinishDeadline()
        {
            var arcs = new[] { new Arc("D","X",1), new Arc("X","A",1),
                new Arc("A","B",1), new Arc("B","D",1), new Arc("D","A",1) };
            NoPlan(Evaluate(Pallets, "D", 0, new[] { A, new Stop("B",0,6,1) },
                X, arcs), Outcome.NoSolution);
            Found(Evaluate(Pallets, "D", 0, new[] { A, new Stop("B",0,7,1) },
                X, arcs), 0, 8);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReferences()
        {
            var none = new Arc[0];
            NoPlan(Evaluate(Pallets, " ", 0, new[] { A }, X, none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, new[] { A, A }, X, none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, new[] { X }, X, none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, null, X, none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, new[] { A }, default, none), Outcome.InvalidData);
            var arc = new Arc("D","A",1);
            NoPlan(Evaluate(Pallets, "D", 0, new[] { A }, X, new[] { arc, arc }), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, new[] { A }, X,
                new[] { new Arc("D","a",1) }), Outcome.InvalidData);
        }

        [Test]
        public void RejectsNegativeTimesAndReversedWindow()
        {
            var route = new Stop[0];
            var none = new Arc[0];
            NoPlan(Evaluate(Pallets, "D", -1, route, X, none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, route, new Stop("X",2,1,0), none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, route, new Stop("X",-1,1,0), none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, route, new Stop("X",0,1,-1), none), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", 0, route, X,
                new[] { new Arc("D","X",-1) }), Outcome.InvalidData);
        }

        [Test]
        public void ChecksArrivalServiceAndReturnOverflow()
        {
            const long max = long.MaxValue;
            var route = new Stop[0];
            var arcs = new[] { new Arc("D","X",1), new Arc("X","D",1) };
            var stop = new Stop("X",0,max,1);
            NoPlan(Evaluate(Pallets, "D", max, route, stop, arcs), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", max-1, route, stop, arcs), Outcome.InvalidData);
            NoPlan(Evaluate(Pallets, "D", max-2, route, stop, arcs), Outcome.InvalidData);
            Found(Evaluate(Pallets, "D", max-3, route, stop, arcs), 0, max);
        }
    }
}
