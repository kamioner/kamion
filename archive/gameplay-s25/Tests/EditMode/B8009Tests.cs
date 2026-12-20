using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrienteerDetour;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes and meters.
    public class B8009Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Stop[] Route(long close = 18) => new[]
        {
            new Stop("A", 0, 5, 0), new Stop("B", 10, 12, 2), new Stop("C", 0, close, 1)
        };
        static Gap[] Roads(long last = 51) => new[]
        {
            new Gap("z", (100, 5), (60, 3), (60, 4)),
            new Gap("a", (100, 5), (50, 2), (last, 2))
        };
        static readonly Stop Supply = new Stop("S", 0, 20, 2);

        [Test]
        public void WaitingAbsorbsDelayAndShortestMissesDeadline()
        {
            var r = Choose(Pallets, 0, Route(), Roads(), Supply);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Status.Scheduled, r.State);
            Assert.AreEqual("z", r.Result.GapId);
            Assert.AreEqual(20L, r.Result.ExtraMeters);
            Assert.AreEqual(4, r.Result.Visits.Count);
            Assert.AreEqual(("A", 0L, 0L, 0L), r.Result.Visits[0]);
            Assert.AreEqual(("S", 3L, 3L, 5L), r.Result.Visits[1]);
            Assert.AreEqual(("B", 9L, 10L, 12L), r.Result.Visits[2]);
            Assert.AreEqual(("C", 17L, 17L, 18L), r.Result.Visits[3]);
        }

        [Test]
        public void ExtraMetersDecideBeforeId()
        {
            var r = Choose(Pallets, 0, Route(19), Roads(), Supply);
            Assert.AreEqual("a", r.Result.GapId);
            Assert.AreEqual(1L, r.Result.ExtraMeters);
            Assert.AreEqual(("C", 18L, 18L, 19L), r.Result.Visits[3]);
            Assert.AreEqual("z", Choose(Pallets, 0, Route(19), Roads(71), Supply).Result.GapId);
        }

        [Test]
        public void TieIsRepeatableAndInputsUnchanged()
        {
            var stops = Route(19);
            var gaps = Roads(70);
            var first = Choose(Pallets, 0, stops, gaps, Supply).Result;
            var second = Choose(Pallets, 0, stops, gaps, Supply).Result;
            Assert.AreEqual("a", first.GapId);
            Assert.AreEqual(first.GapId, second.GapId);
            for (int i = 0; i < 4; i++) Assert.AreEqual(first.Visits[i], second.Visits[i]);
            for (int i = 0; i < 3; i++) Assert.AreEqual(Route(19)[i], stops[i]);
            for (int i = 0; i < 2; i++) Assert.AreEqual(Roads(70)[i], gaps[i]);
        }

        [Test]
        public void WindowsAndContinuousMinutes()
        {
            var stops = new[] { new Stop("x", 1439, 1440, 1), new Stop("y", 0, 1450, 1) };
            var gaps = new[] { Roads()[0] };
            var ok = Choose(Pallets, 1439, stops, gaps, new Stop("S", 1444, 1445, 1));
            Assert.AreEqual(("S", 1443L, 1444L, 1445L), ok.Result.Visits[1]);
            Assert.AreEqual(1450L, ok.Result.Visits[2].Finish);
            var late = Choose(Pallets, 1439, stops, gaps, new Stop("S", 0, 1443, 0));
            Assert.AreEqual(Status.Infeasible, late.State);
            Assert.AreEqual(null, late.Result);
            Assert.AreEqual(Status.Infeasible, Choose(Pallets, 0, Route(17), Roads(), Supply).State);
        }

        [Test]
        public void CargoBeforeValidation()
        {
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);

            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var r = Choose(declared, -1, null, null, default);
                Assert.AreEqual(expected, r.Fit);
                Assert.AreEqual(Status.Blocked, r.State);
                Assert.AreEqual(null, r.Result);
            }
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            Invalid(null, Roads(), Supply);
            Invalid(Route(), null, Supply);
            Invalid(Route(), new[] { Roads()[0] }, Supply);
            Invalid(Route(), Roads(), new Stop("A", 0, 1, 0));
            Invalid(Route(), Roads(), new Stop(" ", 0, 1, 0));
            Invalid(Route(), Roads(), new Stop("S", 1, 1, 0));
            Invalid(Route(), Roads(), new Stop("S", 0, 1, -1));
            Invalid(Route(), new[] { Roads()[0], Roads()[0] }, Supply);
            Invalid(Route(), new[] { Roads()[0], new Gap("b", (1, 1), (-1, 1), (1, 1)) }, Supply);
            Invalid(Route(), Roads(), Supply, -1);
        }

        [Test]
        public void OverflowIsInvalidEvenAfterFeasibleChoice()
        {
            Invalid(Route(), Roads(long.MaxValue), Supply);
            Invalid(Route(), Roads(), new Stop("S", 0, long.MaxValue, long.MaxValue));
            Invalid(Route(), new[] { Roads()[0], new Gap("b", (long.MaxValue, 1), (1, 1), (1, 1)) }, Supply);
        }

        static void Invalid(Stop[] stops, Gap[] gaps, Stop supply, long start = 0)
        {
            var r = Choose(Pallets, start, stops, gaps, supply);
            Assert.AreEqual(Status.Invalid, r.State);
            Assert.AreEqual(null, r.Result);
        }
    }
}
