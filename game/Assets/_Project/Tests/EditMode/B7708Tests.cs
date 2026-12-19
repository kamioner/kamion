using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletCrusher;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses, rates and simulation times.
    public class B7708Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly Stop[] Empty = Array.Empty<Stop>();

        private static void Verify(CargoFit.Feature? declared, long start, long mass, long rate,
            Stop[] stops, CargoFit.Verdict fit, Outcome status, long? end)
        {
            var result = Calculate(declared, start, mass, rate, stops);
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(end, result.EndMinute);
        }

        [Test]
        public void RoundsOnceAcrossMidnight()
        {
            Verify(Bulk | CargoFit.Feature.Pallets, 1439, 201, 100, Empty,
                CargoFit.Verdict.Compatible, Outcome.Completed, 1442);
        }

        [Test]
        public void UnionIsRepeatableAndLeavesInputUntouched()
        {
            var stops = new[] { new Stop("z", 8, 12), new Stop("A", 4, 10),
                new Stop("a", 4, 6), new Stop("b", 12, 14), new Stop("old", 0, 2) };
            var original = (Stop[])stops.Clone();
            for (int i = 0; i < 2; i++)
                Verify(Bulk, 2, 41, 10, stops, CargoFit.Verdict.Compatible, Outcome.Completed, 17);
            for (int i = 0; i < stops.Length; i++)
                Assert.AreEqual(original[i], stops[i]);
            Array.Reverse(stops);
            Verify(Bulk, 2, 41, 10, stops, CargoFit.Verdict.Compatible, Outcome.Completed, 17);
        }

        [Test]
        public void FinishAtStopStart()
        {
            Verify(Bulk, 5, 30, 10, new[] { new Stop("x", 8, long.MaxValue) },
                CargoFit.Verdict.Compatible, Outcome.Completed, 8);
        }

        [Test]
        public void StartInsideStopAndCrossAnotherGap()
        {
            Verify(Bulk, 5, 31, 10, new[] { new Stop("x", 3, 7), new Stop("y", 9, 12) },
                CargoFit.Verdict.Compatible, Outcome.Completed, 14);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Verify(null, -1, 0, 0, null, CargoFit.Verdict.Unknown, Outcome.CargoBlocked, null);
            Verify((CargoFit.Feature)8, 0, 1, 1, Empty, CargoFit.Verdict.Unknown, Outcome.CargoBlocked, null);
            Verify(CargoFit.Feature.None, -1, 0, 0, null, CargoFit.Verdict.Incompatible, Outcome.CargoBlocked, null);
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            Verify(Bulk, -1, 1, 1, Empty, CargoFit.Verdict.Compatible, Outcome.InvalidData, null);
            Verify(Bulk, 0, 0, 1, Empty, CargoFit.Verdict.Compatible, Outcome.InvalidData, null);
            Verify(Bulk, 0, 1, 0, Empty, CargoFit.Verdict.Compatible, Outcome.InvalidData, null);
            Verify(Bulk, 0, 1, 1, null, CargoFit.Verdict.Compatible, Outcome.InvalidData, null);
        }

        [Test]
        public void ValidatesEvenUnusedStops()
        {
            foreach (var bad in new[] { new Stop(null, 3, 4), new Stop(" ", 3, 4),
                new Stop(" x", 3, 4), new Stop("x", 3, 4), new Stop("y", -1, 4),
                new Stop("y", 4, 4), new Stop("y", 5, 4) })
                Verify(Bulk, 0, 1, 1, new[] { new Stop("x", 1, 2), bad },
                    CargoFit.Verdict.Compatible, Outcome.InvalidData, null);
        }

        [Test]
        public void ClockLimitAndOverflow()
        {
            Verify(Bulk, 0, long.MaxValue, 1, Empty, CargoFit.Verdict.Compatible, Outcome.Completed, long.MaxValue);
            Verify(Bulk, 0, long.MaxValue, long.MaxValue, Empty, CargoFit.Verdict.Compatible, Outcome.Completed, 1);
            Verify(Bulk, 1, long.MaxValue, 1, Empty, CargoFit.Verdict.Compatible, Outcome.Infeasible, null);
            Verify(Bulk, 0, 1, 1, new[] { new Stop("x", 0, long.MaxValue) },
                CargoFit.Verdict.Compatible, Outcome.Infeasible, null);
        }
    }
}
