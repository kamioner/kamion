using System;
using System.Collections.Generic;
using Game.Gameplay;
using H = Game.Gameplay.FloorballHelmetPeak.Hall;
using R = Game.Gameplay.FloorballHelmetPeak.Reservation;
using S = Game.Gameplay.FloorballHelmetPeak.StockLine;
using O = Game.Gameplay.FloorballHelmetPeak.Outcome;
using HP = Game.Gameplay.FloorballHelmetPeak;

// Offline probe mirroring Game.Tests.EditMode.B9905Tests (fictional scenario data, WORKING_VALUE).
internal static class Program
{
    private static int _assertions;

    private static void Eq<T>(T expected, T actual, string what)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("FAIL " + what + ": expected " + expected + ", got " + actual);
    }

    private static void True(bool condition, string what)
    {
        _assertions++;
        if (!condition)
            throw new Exception("FAIL " + what);
    }

    private static H HallA() => new H("HALA-A", new[] { new S("S", 10L), new S("M", 8L), new S("L", 4L) });
    private static H HallB() => new H("HALA-B", new[] { new S("M", 6L), new S("L", 6L) });

    private static R[] TypicalReservations() => new[]
    {
        new R("g1", "HALA-A", "M", 10L, 30L, 5L),
        new R("g2", "HALA-A", "M", 20L, 50L, 6L),
        new R("g3", "HALA-A", "S", 15L, 25L, 12L),
        new R("g4", "HALA-A", "L", 40L, 60L, 3L),
        new R("g5", "HALA-B", "M", 5L, 45L, 4L),
        new R("g6", "HALA-B", "L", 0L, 20L, 7L),
        new R("g7", "HALA-B", "L", 20L, 35L, 2L)
    };

    private static void SizeEq(string id, long stock, long peak, long peakMin, long extra,
        HP.SizePeak s, string what)
    {
        Eq(id, s.SizeId, what + ".id");
        Eq(stock, s.Stock, what + ".stock");
        Eq(peak, s.Peak, what + ".peak");
        Eq(peakMin, s.PeakMinute, what + ".peakMinute");
        Eq(extra, s.ExtraSpare, what + ".extra");
    }

    private static int Main()
    {
        const CargoFit.Feature pallets = CargoFit.Feature.Pallets;

        // 1. Typical scenario, exact result (WORKING_VALUE).
        var typical = HP.Evaluate(pallets, new[] { HallB(), HallA() }, TypicalReservations());
        Eq(CargoFit.Verdict.Compatible, typical.FitStatus, "typical.fit");
        Eq(O.Evaluated, typical.Status, "typical.status");
        Eq(null, typical.Error, "typical.error");
        True(typical.Output != null, "typical.output");
        Eq(2, typical.Output.Halls.Count, "typical.halls");
        Eq("HALA-A", typical.Output.Halls[0].HallId, "typical.hallA");
        Eq(3, typical.Output.Halls[0].Sizes.Count, "typical.hallA.sizes");
        SizeEq("L", 4L, 3L, 40L, 0L, typical.Output.Halls[0].Sizes[0], "typical.A.L");
        SizeEq("M", 8L, 11L, 20L, 3L, typical.Output.Halls[0].Sizes[1], "typical.A.M");
        SizeEq("S", 10L, 12L, 15L, 2L, typical.Output.Halls[0].Sizes[2], "typical.A.S");
        Eq("HALA-B", typical.Output.Halls[1].HallId, "typical.hallB");
        Eq(2, typical.Output.Halls[1].Sizes.Count, "typical.hallB.sizes");
        SizeEq("L", 6L, 7L, 0L, 1L, typical.Output.Halls[1].Sizes[0], "typical.B.L");
        SizeEq("M", 6L, 4L, 5L, 0L, typical.Output.Halls[1].Sizes[1], "typical.B.M");
        Eq(6L, typical.Output.TotalExtraSpare, "typical.total");

        // 2. Boundary: return and issue in the same minute, return booked first.
        var hallsH = new[] { new H("H", new[] { new S("M", 5L) }) };
        var boundary = HP.Evaluate(pallets, hallsH, new[]
        {
            new R("r-out", "H", "M", 10L, 20L, 4L),
            new R("r-in", "H", "M", 20L, 30L, 4L)
        });
        Eq(O.Evaluated, boundary.Status, "boundary.status");
        SizeEq("M", 5L, 4L, 10L, 0L, boundary.Output.Halls[0].Sizes[0], "boundary.M");
        Eq(0L, boundary.Output.TotalExtraSpare, "boundary.total");

        // 3. CargoFit gate precedes validation; all three verdicts without output.
        var unknownNull = HP.Evaluate(null, null, null);
        Eq(CargoFit.Verdict.Unknown, unknownNull.FitStatus, "gate null fit");
        Eq(O.FitBlocked, unknownNull.Status, "gate null status");
        Eq(0, unknownNull.MissingFeatures.Count, "gate null missing");
        Eq(null, unknownNull.Output, "gate null output");
        var unknownFlag = HP.Evaluate((CargoFit.Feature)8, null, null);
        Eq(CargoFit.Verdict.Unknown, unknownFlag.FitStatus, "gate bit8 fit");
        Eq(O.FitBlocked, unknownFlag.Status, "gate bit8 status");
        Eq(null, unknownFlag.Output, "gate bit8 output");
        var none = HP.Evaluate(CargoFit.Feature.None, null, null);
        Eq(CargoFit.Verdict.Incompatible, none.FitStatus, "gate none fit");
        Eq(O.FitBlocked, none.Status, "gate none status");
        Eq(1, none.MissingFeatures.Count, "gate none missing count");
        Eq(CargoFit.Feature.Pallets, none.MissingFeatures[0], "gate none missing pallets");
        Eq(null, none.Output, "gate none output");
        var refrigeration = HP.Evaluate(CargoFit.Feature.Refrigeration, null, null);
        Eq(CargoFit.Verdict.Incompatible, refrigeration.FitStatus, "gate refrig fit");
        Eq(O.FitBlocked, refrigeration.Status, "gate refrig status");
        Eq(null, refrigeration.Output, "gate refrig output");
        var compatibleExtra = HP.Evaluate(pallets | CargoFit.Feature.Refrigeration,
            new H[0], new R[0]);
        Eq(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus, "gate compat fit");
        Eq(O.Evaluated, compatibleExtra.Status, "gate compat status");
        Eq(0, compatibleExtra.Output.Halls.Count, "gate compat halls");
        Eq(0L, compatibleExtra.Output.TotalExtraSpare, "gate compat total");

        // 4. Invalid data: IDs, references, ranges, counts.
        var hallA = HallA();
        var emptyHalls = new H[0];
        var emptyRes = new R[0];
        var okRes = new R("g1", "HALA-A", "M", 10L, 20L, 3L);
        var invalidCases = new List<HP.Result>
        {
            HP.Evaluate(pallets, null, emptyRes),
            HP.Evaluate(pallets, emptyHalls, null),
            HP.Evaluate(pallets, new[] { new H(null, new[] { new S("M", 1L) }) }, emptyRes),
            HP.Evaluate(pallets, new[] { new H(" ", new[] { new S("M", 1L) }) }, emptyRes),
            HP.Evaluate(pallets, new[] { new H(" HALA-A", new[] { new S("M", 1L) }) }, emptyRes),
            HP.Evaluate(pallets, new[] { hallA, HallA() }, emptyRes),
            HP.Evaluate(pallets, new[] { new H("HALA-A", null) }, emptyRes),
            HP.Evaluate(pallets, new[] { new H("HALA-A", new S[0]) }, emptyRes),
            HP.Evaluate(pallets, new[] { new H("HALA-A", new[] { new S("M ", 1L) }) }, emptyRes),
            HP.Evaluate(pallets, new[] { new H("HALA-A", new[] { new S("M", 1L), new S("M", 2L) }) }, emptyRes),
            HP.Evaluate(pallets, new[] { new H("HALA-A", new[] { new S("M", -1L) }) }, emptyRes),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R(null, "HALA-A", "M", 1L, 2L, 1L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1 ", "HALA-A", "M", 1L, 2L, 1L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { okRes, okRes }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1", "UNKNOWN", "M", 1L, 2L, 1L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1", "HALA-A", "XL", 1L, 2L, 1L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1", "HALA-A", "M", -1L, 2L, 1L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1", "HALA-A", "M", 1L, -2L, 1L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1", "HALA-A", "M", 1L, 2L, 0L) }),
            HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g1", "HALA-A", "M", 1L, 2L, -3L) })
        };
        for (int i = 0; i < invalidCases.Count; i++)
        {
            var invalid = invalidCases[i];
            Eq(CargoFit.Verdict.Compatible, invalid.FitStatus, "invalid[" + i + "].fit");
            Eq(O.InvalidData, invalid.Status, "invalid[" + i + "].status");
            True(!string.IsNullOrEmpty(invalid.Error), "invalid[" + i + "].error");
            Eq(null, invalid.Output, "invalid[" + i + "].output");
        }

        // 5. Empty rental window is Infeasible, not InvalidData; InvalidData wins when both.
        var equal = HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g-eq", "HALA-A", "M", 20L, 20L, 3L) });
        Eq(CargoFit.Verdict.Compatible, equal.FitStatus, "infeasible.eq.fit");
        Eq(O.Infeasible, equal.Status, "infeasible.eq.status");
        True(!string.IsNullOrEmpty(equal.Error), "infeasible.eq.error");
        Eq(null, equal.Output, "infeasible.eq.output");
        var reversed = HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g-rev", "HALA-A", "S", 30L, 10L, 1L) });
        Eq(O.Infeasible, reversed.Status, "infeasible.rev.status");
        Eq(null, reversed.Output, "infeasible.rev.output");
        var both = HP.Evaluate(pallets, new[] { hallA }, new[] { new R("g-both", "HALA-A", "M", 20L, 20L, 0L) });
        Eq(O.InvalidData, both.Status, "both.status");
        Eq(null, both.Output, "both.output");

        // 6. Huge counts saturate; repeated calls are deterministic and do not mutate inputs.
        var bigHalls = new[] { new H("H", new[] { new S("M", 0L) }) };
        var bigRes = new[]
        {
            new R("big-1", "H", "M", 0L, 10L, long.MaxValue),
            new R("big-2", "H", "M", 5L, 15L, long.MaxValue)
        };
        var originalHalls = (H[])bigHalls.Clone();
        var originalRes = (R[])bigRes.Clone();
        var first = HP.Evaluate(pallets, bigHalls, bigRes);
        var second = HP.Evaluate(pallets, bigHalls, bigRes);
        Eq(O.Evaluated, first.Status, "big.status");
        SizeEq("M", 0L, long.MaxValue, 0L, long.MaxValue, first.Output.Halls[0].Sizes[0], "big.M");
        Eq(long.MaxValue, first.Output.TotalExtraSpare, "big.total");
        Eq(first.Status, second.Status, "big.repeat.status");
        Eq(first.Output.Halls[0].Sizes[0].Peak, second.Output.Halls[0].Sizes[0].Peak, "big.repeat.peak");
        Eq(first.Output.TotalExtraSpare, second.Output.TotalExtraSpare, "big.repeat.total");
        for (int i = 0; i < originalHalls.Length; i++)
            Eq(originalHalls[i].Id, bigHalls[i].Id, "big.halls[" + i + "] unmutated");
        for (int i = 0; i < originalRes.Length; i++)
        {
            Eq(originalRes[i].Id, bigRes[i].Id, "big.res[" + i + "].id unmutated");
            Eq(originalRes[i].Count, bigRes[i].Count, "big.res[" + i + "].count unmutated");
            Eq(originalRes[i].ReturnMinute, bigRes[i].ReturnMinute, "big.res[" + i + "].ret unmutated");
        }

        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
