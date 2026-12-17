using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using Entry = Game.Gameplay.DairySeal.Entry;
using Kind = Game.Gameplay.DairySeal.Action;
using Outcome = Game.Gameplay.DairySeal.Outcome;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2606Tests
    {
        [Test]
        public void ChecksFirstErrorAndExpectedSeal()
        {
            // WORKING_VALUE
            const Feature full = Feature.Pallets | Feature.Refrigeration;
            var inspect = new Entry(Kind.Inspect, "001");
            var open = new Entry(Kind.Open, "001", true);
            var reseal = new Entry(Kind.Reseal, "002");
            var depart = new Entry(Kind.Depart, "002");
            var departOld = new Entry(Kind.Depart, "001");
            var inspectNew = new Entry(Kind.Inspect, "002");
            var openNew = new Entry(Kind.Open, "002", true);
            var reuseOld = new Entry(Kind.Reseal, "001");
            var unauthorized = new Entry(Kind.Open, "001");
            var blank = new Entry(Kind.Inspect, " ");
            var unknownAction = new Entry((Kind)int.MaxValue, "001");
            Verify(full, new[] { inspect, open, reseal, depart }, Verdict.Compatible, Outcome.Success, -1, "002");
            Verify(full, new[] { inspect, open, reseal, departOld, unauthorized }, Verdict.Compatible, Outcome.NumberMismatch, 3, "002");
            Verify(full, new[] { inspect, open, reseal, inspectNew, openNew, reuseOld }, Verdict.Compatible, Outcome.ReusedNumber, 5, "002");
            Verify(full, new[] { inspect, unauthorized }, Verdict.Compatible, Outcome.UnauthorizedOpening, 1, "001");
            Verify(full, new[] { inspect, open, departOld }, Verdict.Compatible, Outcome.MissingReseal, 2, "001");
            Verify(full, new[] { inspect, open }, Verdict.Compatible, Outcome.MissingReseal, 2, "001");
            Verify(full, new[] { open }, Verdict.Compatible, Outcome.MissingInspection, 0, "001");
            Verify(full, new[] { inspect }, Verdict.Compatible, Outcome.MissingDeparture, 1, "001");
            Verify(full, new[] { inspect, reseal }, Verdict.Compatible, Outcome.UnexpectedAction, 1, "001");
            Verify(full, new[] { inspect, departOld, inspect }, Verdict.Compatible, Outcome.UnexpectedAction, 2, "001");
            Verify(full, new[] { blank }, Verdict.Compatible, Outcome.InvalidInput, 0, "001");
            Verify(full, new[] { unknownAction }, Verdict.Compatible, Outcome.InvalidInput, 0, "001");
            Verify(full, new[] { inspect, departOld }, Verdict.Compatible, Outcome.Success, -1, "001");
            Verify(null, new[] { inspect, open, reseal, departOld }, Verdict.Unknown, Outcome.NotEvaluated, -1, null);
            Verify(Feature.Pallets, new[] { inspect, open, reseal, departOld }, Verdict.Incompatible, Outcome.NotEvaluated, -1, null);
            Verify((Feature)int.MaxValue, new[] { inspect, open, reseal, departOld }, Verdict.Unknown, Outcome.NotEvaluated, -1, null);
            Verify(full, null, Verdict.Compatible, Outcome.InvalidInput, -1, null);
        }

        static void Verify(Feature? declared, Entry[] entries, Verdict fit, Outcome status, int index, string number)
        {
            var result = DairySeal.Check(declared, "001", entries);
            Assert.AreEqual((fit, status, index, number), result);
        }
    }
}
