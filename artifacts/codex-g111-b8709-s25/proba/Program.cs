using System;
using System.Collections.Generic;
using Game.Gameplay;
using Probe = Game.Gameplay.DairyHaulProbe;

// Offline probe mirroring Game.Tests.EditMode.B8709Tests (fictional scenario data, WORKING_VALUE).
internal static class Program
{
    private static int _assertions;

    private static void Eq<T>(T expected, T actual, string what)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("FAIL " + what + ": expected " + expected + ", got " + actual);
    }

    private static void SeqEq<T>(T[] expected, T[] actual, string what)
    {
        _assertions++;
        if (expected.Length != actual.Length) throw new Exception("FAIL " + what + ": length differs");
        for (int i = 0; i < expected.Length; i++)
            if (!EqualityComparer<T>.Default.Equals(expected[i], actual[i]))
                throw new Exception("FAIL " + what + ": index " + i);
    }

    private static int Main()
    {
        const CargoFit.Feature ready = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        var empty = Array.Empty<long>();

        // 1. Typical run: exceeded gaps in chronological order plus the largest gap.
        var typical = Probe.Evaluate(ready, 100, 160, 10, new long[] { 100, 118, 130, 150 });
        Eq(CargoFit.Verdict.Compatible, typical.Fit, "typical fit");
        Eq(Probe.Outcome.Infeasible, typical.Status, "typical status");
        Eq(true, typical.Result.HasValue, "typical has result");
        Eq(3, typical.Result.Value.ExceededGaps.Count, "typical exceeded count");
        Eq(100L, typical.Result.Value.ExceededGaps[0].From, "typical g0 from");
        Eq(118L, typical.Result.Value.ExceededGaps[0].Until, "typical g0 until");
        Eq(18L, typical.Result.Value.ExceededGaps[0].Minutes, "typical g0 minutes");
        Eq(118L, typical.Result.Value.ExceededGaps[1].From, "typical g1 from");
        Eq(130L, typical.Result.Value.ExceededGaps[1].Until, "typical g1 until");
        Eq(12L, typical.Result.Value.ExceededGaps[1].Minutes, "typical g1 minutes");
        Eq(130L, typical.Result.Value.ExceededGaps[2].From, "typical g2 from");
        Eq(150L, typical.Result.Value.ExceededGaps[2].Until, "typical g2 until");
        Eq(20L, typical.Result.Value.ExceededGaps[2].Minutes, "typical g2 minutes");
        Eq(130L, typical.Result.Value.LargestGap.From, "typical largest from");
        Eq(150L, typical.Result.Value.LargestGap.Until, "typical largest until");
        Eq(20L, typical.Result.Value.LargestGap.Minutes, "typical largest minutes");
        Eq(10L, typical.Result.Value.MaxGapMinutes, "typical max gap");

        // 2. Boundary: no readings, the whole course is one gap.
        var none = Probe.Evaluate(ready, 0, 90, 120, empty);
        Eq(Probe.Outcome.Feasible, none.Status, "none status");
        Eq(0, none.Result.Value.ExceededGaps.Count, "none exceeded count");
        Eq(0L, none.Result.Value.LargestGap.From, "none largest from");
        Eq(90L, none.Result.Value.LargestGap.Until, "none largest until");
        Eq(90L, none.Result.Value.LargestGap.Minutes, "none largest minutes");
        var noneOver = Probe.Evaluate(ready, 0, 90, 89, empty);
        Eq(Probe.Outcome.Infeasible, noneOver.Status, "none over status");
        Eq(1, noneOver.Result.Value.ExceededGaps.Count, "none over count");
        Eq(90L, noneOver.Result.Value.ExceededGaps[0].Minutes, "none over minutes");

        // 3. Boundary: gap exactly at the limit is not exceeded; tie keeps the earliest largest.
        var exact = Probe.Evaluate(ready, 10, 40, 15, new long[] { 25 });
        Eq(Probe.Outcome.Feasible, exact.Status, "exact status");
        Eq(0, exact.Result.Value.ExceededGaps.Count, "exact exceeded count");
        Eq(10L, exact.Result.Value.LargestGap.From, "exact largest from");
        Eq(25L, exact.Result.Value.LargestGap.Until, "exact largest until");
        Eq(15L, exact.Result.Value.LargestGap.Minutes, "exact largest minutes");

        // 4. Readings outside the window do not split; backwards time is rejected; equal is fine.
        var clipped = Probe.Evaluate(ready, 50, 80, 100, new long[] { 5, 60, 200 });
        Eq(Probe.Outcome.Feasible, clipped.Status, "clipped status");
        Eq(0, clipped.Result.Value.ExceededGaps.Count, "clipped exceeded count");
        Eq(60L, clipped.Result.Value.LargestGap.From, "clipped largest from");
        Eq(80L, clipped.Result.Value.LargestGap.Until, "clipped largest until");
        Eq(20L, clipped.Result.Value.LargestGap.Minutes, "clipped largest minutes");
        Eq(Probe.Outcome.Feasible, Probe.Evaluate(ready, 0, 10, 5, new long[] { 3, 3, 7 }).Status, "equal ok");
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, 0, 10, 5, new long[] { 7, 3 }).Status, "backwards");

        // 5. CargoFit gate first: all three verdicts without a result.
        Eq(CargoFit.Verdict.Unknown, Probe.Evaluate(null, 0, 10, 5, empty).Fit, "fit null");
        Eq(CargoFit.Verdict.Unknown, Probe.Evaluate((CargoFit.Feature)8, 0, 10, 5, empty).Fit, "fit unknown bit");
        Eq(CargoFit.Verdict.Incompatible, Probe.Evaluate(CargoFit.Feature.None, 0, 10, 5, empty).Fit, "fit none");
        Eq(CargoFit.Verdict.Incompatible, Probe.Evaluate(CargoFit.Feature.Pallets, 0, 10, 5, empty).Fit, "fit pallets only");
        Eq(CargoFit.Verdict.Incompatible, Probe.Evaluate(CargoFit.Feature.Refrigeration, 0, 10, 5, empty).Fit, "fit refrigeration only");
        Eq(CargoFit.Verdict.Incompatible, Probe.Evaluate((CargoFit.Feature)6, 0, 10, 5, empty).Fit, "fit loose bulk mix");
        var gate = Probe.Evaluate((CargoFit.Feature)8, 0, 10, 5, empty);
        Eq(false, gate.Status.HasValue, "gate no status");
        Eq(false, gate.Result.HasValue, "gate no result");
        Eq(CargoFit.Verdict.Compatible, CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, ready).Status, "gate compatible");
        Eq(CargoFit.Verdict.Incompatible, CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, CargoFit.Feature.Pallets).Status, "gate missing");
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check(CargoFit.Feature.Pallets, null).Status, "gate null declared");
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check(null, ready).Status, "gate null required");
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check((CargoFit.Feature)16, ready).Status, "gate unknown required");

        // 6. Invalid data: course range, negative limit, null readings.
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, -1, 10, 5, empty).Status, "negative from");
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, 10, 10, 5, empty).Status, "empty course");
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, 12, 10, 5, empty).Status, "until before from");
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, 0, -1, 5, empty).Status, "negative until");
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, 0, 10, -1, empty).Status, "negative max gap");
        Eq(Probe.Outcome.InvalidData, Probe.Evaluate(ready, 0, 10, 5, null).Status, "null readings");
        Eq(false, Probe.Evaluate(ready, -1, 10, 5, empty).Result.HasValue, "invalid no result");

        // 7. Repeatability: same inputs, no mutation.
        var readings = new long[] { 100, 118, 130, 150 };
        var copy = (long[])readings.Clone();
        var first = Probe.Evaluate(ready, 100, 160, 10, readings);
        var second = Probe.Evaluate(ready, 100, 160, 10, readings);
        Eq(first.Fit, second.Fit, "repeat fit");
        Eq(first.Status, second.Status, "repeat status");
        Eq(first.Result.Value.LargestGap.Minutes, second.Result.Value.LargestGap.Minutes, "repeat largest");
        Eq(first.Result.Value.ExceededGaps.Count, second.Result.Value.ExceededGaps.Count, "repeat count");
        SeqEq(copy, readings, "readings unchanged");

        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
