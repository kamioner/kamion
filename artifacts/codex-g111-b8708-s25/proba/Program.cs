using System;
using System.Collections.Generic;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.DairyHaulDoor;
using static Game.Gameplay.DairyHaulDoor.Outcome;

// Offline mirror of Game.Tests.EditMode.B8708Tests (NUnit cases run by the wave collector in Unity).
static class Program
{
    static int checks, failures;

    static void Eq<T>(T expected, T actual, string what)
    {
        checks++;
        if (!Equals(expected, actual))
        {
            failures++;
            Console.WriteLine($"  FAIL {what}: expected {expected}, got {actual}");
        }
    }

    static void Case(string name, Action body)
    {
        int before = failures;
        body();
        Console.WriteLine((failures == before ? "PASS " : "FAIL ") + name);
    }

    static readonly string[] Doors = { "L", "P" };

    static void Verify(Outcome status, (Outcome Status, Report? Report) result)
    {
        Eq(status, result.Status, "status");
        Eq(false, result.Report.HasValue, "no result");
    }

    static int Main()
    {
        Feature? declared = Pallets | Refrigeration;

        Case("TypicalResultIsExact", () =>
        {
            var openings = new[]
            {
                new Opening("o1", "L", 470, 500),
                new Opening("o2", "P", 495, 520),
                new Opening("o3", "L", 530, 560),
            };
            var r = Evaluate(declared, 480, 600, Doors, openings);
            Eq(Computed, r.Status, "status");
            Eq(true, r.Report.HasValue, "has result");
            Eq(70L, r.Report.Value.TotalOpenMinutes, "total");
            Eq(40L, r.Report.Value.LongestContinuousMinutes, "longest");
            Eq(480L, r.Report.Value.LongestFrom, "longestFrom");
            Eq(520L, r.Report.Value.LongestTo, "longestTo");
            Eq(2, r.Report.Value.Periods.Count, "periods");
            Eq((480L, 520L), r.Report.Value.Periods[0], "period0");
            Eq((530L, 560L), r.Report.Value.Periods[1], "period1");
        });

        Case("TouchingOpeningsFormOnePeriodWithoutBreak", () =>
        {
            var openings = new[]
            {
                new Opening("o1", "L", 0, 10),
                new Opening("o2", "P", 10, 20),
                new Opening("o3", "L", 25, 30),
            };
            var r = Evaluate(declared, 0, 30, Doors, openings);
            Eq(Computed, r.Status, "status");
            Eq(25L, r.Report.Value.TotalOpenMinutes, "total");
            Eq(20L, r.Report.Value.LongestContinuousMinutes, "longest");
            Eq(0L, r.Report.Value.LongestFrom, "longestFrom");
            Eq(20L, r.Report.Value.LongestTo, "longestTo");
            Eq(2, r.Report.Value.Periods.Count, "periods");
            Eq((0L, 20L), r.Report.Value.Periods[0], "period0");
            Eq((25L, 30L), r.Report.Value.Periods[1], "period1");
        });

        Case("OpeningsAreClippedToTheCourseWindow", () =>
        {
            var openings = new[]
            {
                new Opening("o1", "L", 0, 50),
                new Opening("o2", "P", 250, 300),
                new Opening("o3", "L", 50, 250),
                new Opening("o4", "P", 200, 260),
            };
            var r = Evaluate(declared, 100, 200, Doors, openings);
            Eq(Computed, r.Status, "status");
            Eq(100L, r.Report.Value.TotalOpenMinutes, "total");
            Eq(100L, r.Report.Value.LongestContinuousMinutes, "longest");
            Eq(100L, r.Report.Value.LongestFrom, "longestFrom");
            Eq(200L, r.Report.Value.LongestTo, "longestTo");
            Eq(1, r.Report.Value.Periods.Count, "periods");
        });

        Case("InvalidDataIsReportedWithoutResult", () =>
        {
            var ok = new[] { new Opening("o1", "L", 0, 10) };
            Verify(InvalidData, Evaluate(declared, -1, 10, Doors, ok));
            Verify(InvalidData, Evaluate(declared, 10, 10, Doors, ok));
            Verify(InvalidData, Evaluate(declared, 20, 10, Doors, ok));
            Verify(InvalidData, Evaluate(declared, 0, 10, null, ok));
            Verify(InvalidData, Evaluate(declared, 0, 10, Doors, null));
            Verify(InvalidData, Evaluate(declared, 0, 10, new[] { "L", "L" }, ok));
            Verify(InvalidData, Evaluate(declared, 0, 10, new[] { " " }, ok));
            Verify(InvalidData, Evaluate(declared, 0, 10, new[] { "L" }, new[] { new Opening("o1", "X", 0, 10) }));
            Verify(InvalidData, Evaluate(declared, 0, 10, Doors, new[] { new Opening(" ", "L", 0, 10) }));
            Verify(InvalidData, Evaluate(declared, 0, 10, Doors, new[] { new Opening("o1", "L", 0, 10), new Opening("o1", "P", 5, 8) }));
            Verify(InvalidData, Evaluate(declared, 0, 10, Doors, new[] { new Opening("o1", "L", -1, 10) }));
            Verify(InvalidData, Evaluate(declared, 0, 10, Doors, new[] { new Opening("o1", "L", 10, 10) }));
            Verify(InvalidData, Evaluate(declared, 0, 10, Doors, new[] { new Opening("o1", "L", 12, 10) }));
        });

        Case("CargoFitVerdictsReturnVerdictWithoutResult", () =>
        {
            var ok = new[] { new Opening("o1", "L", 0, 10) };
            Verify(Unknown, Evaluate(null, 0, 30, Doors, ok));
            Verify(Unknown, Evaluate((Feature)8 | Pallets, 0, 30, Doors, ok));
            Verify(Incompatible, Evaluate(Pallets, 0, 30, Doors, ok));
            Verify(Incompatible, Evaluate(LooseBulk, 0, 30, Doors, ok));
            var r = Evaluate(Pallets | Refrigeration | LooseBulk, 0, 30, Doors, ok);
            Eq(Computed, r.Status, "status");
            Eq(10L, r.Report.Value.TotalOpenMinutes, "total");
        });

        Case("NoOpeningsInsideTheCourseIsInfeasibleNotInvalidData", () =>
        {
            var openings = new[]
            {
                new Opening("o1", "L", 0, 10),
                new Opening("o2", "P", 40, 50),
            };
            var r = Evaluate(declared, 20, 30, Doors, openings);
            Eq(NoOpenings, r.Status, "status");
            Eq(false, r.Report.HasValue, "no result");
        });

        Case("RepeatedEvaluationIsStableAndInputUnchanged", () =>
        {
            var openings = new List<Opening>
            {
                new Opening("o2", "P", 495, 520),
                new Opening("o1", "L", 470, 500),
                new Opening("o3", "L", 530, 560),
            };
            var snapshot = openings.ToArray();
            var first = Evaluate(declared, 480, 600, Doors, openings);
            var second = Evaluate(declared, 480, 600, Doors, openings);
            Eq(first.Status, second.Status, "status");
            Eq(first.Report.Value.TotalOpenMinutes, second.Report.Value.TotalOpenMinutes, "total");
            Eq(first.Report.Value.LongestContinuousMinutes, second.Report.Value.LongestContinuousMinutes, "longest");
            Eq(first.Report.Value.LongestFrom, second.Report.Value.LongestFrom, "longestFrom");
            Eq(first.Report.Value.LongestTo, second.Report.Value.LongestTo, "longestTo");
            Eq(first.Report.Value.Periods.Count, second.Report.Value.Periods.Count, "periods");
            for (int i = 0; i < first.Report.Value.Periods.Count; i++)
                Eq(first.Report.Value.Periods[i], second.Report.Value.Periods[i], "period" + i);
            Eq(snapshot.Length, openings.Count, "count");
            for (int i = 0; i < snapshot.Length; i++)
                Eq(snapshot[i], openings[i], "input" + i);
        });

        Case("ExtremeMinutesDoNotOverflow", () =>
        {
            var full = new[] { new Opening("o1", "L", 0, long.MaxValue) };
            var r1 = Evaluate(declared, 0, long.MaxValue, Doors, full);
            Eq(Computed, r1.Status, "status1");
            Eq(long.MaxValue, r1.Report.Value.TotalOpenMinutes, "total1");
            Eq(long.MaxValue, r1.Report.Value.LongestContinuousMinutes, "longest1");

            var r2 = Evaluate(declared, long.MaxValue - 10, long.MaxValue, Doors, full);
            Eq(Computed, r2.Status, "status2");
            Eq(10L, r2.Report.Value.TotalOpenMinutes, "total2");
            Eq(10L, r2.Report.Value.LongestContinuousMinutes, "longest2");
            Eq(long.MaxValue - 10, r2.Report.Value.LongestFrom, "longestFrom2");
            Eq(long.MaxValue, r2.Report.Value.LongestTo, "longestTo2");
        });

        Console.WriteLine($"ASSERTIONS {checks - failures}/{checks}");
        return failures == 0 ? 0 : 1;
    }
}
