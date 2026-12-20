using System;
using System.Collections.Generic;
using Game.Gameplay;
using H = Game.Gameplay.HandballRearUnload;
using P = Game.Gameplay.HandballRearUnload.Pallet;
using R = Game.Gameplay.HandballRearUnload.Row;
using S = Game.Gameplay.HandballRearUnload.Status;

// Offline probe mirroring Game.Tests.EditMode.B10111Tests (fictional Podlasie handball
// tournament scenario data, WORKING_VALUE). Equivalent assertions on copies of
// CargoFit.cs and HandballRearUnload.cs, without Unity (D107).
internal static class Program
{
    private static int _assertions;

    private static void Eq<T>(T expected, T actual, string what)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("FAIL " + what + ": expected " + expected + ", got " + actual);
    }

    private static void SeqEq<T>(T[] expected, IReadOnlyList<T> actual, string what)
    {
        _assertions++;
        if (expected.Length != actual.Count)
            throw new Exception("FAIL " + what + ": length " + actual.Count + " != " + expected.Length);
        for (int i = 0; i < expected.Length; i++)
            if (!EqualityComparer<T>.Default.Equals(expected[i], actual[i]))
                throw new Exception("FAIL " + what + ": index " + i + " expected " + expected[i] + ", got " + actual[i]);
    }

    private static void True(bool value, string what)
    {
        _assertions++;
        if (!value) throw new Exception("FAIL " + what);
    }

    private static R[] TypicalRows() => new[]
    {
        new R("R2", new[]
        {
            new P("P-201", "HALA-C"),
            new P("P-202", "HALA-A"),
            new P("P-203", "HALA-B"),
            new P("P-204", "HALA-A")
        }),
        new R("R1", new[]
        {
            new P("P-101", "HALA-A"),
            new P("P-102", "HALA-B"),
            new P("P-103", "HALA-C")
        })
    };

    private static string[] TypicalRoute() => new[] { "HALA-A", "HALA-C", "HALA-B" };

    private sealed class NegativeCountList<T> : IReadOnlyList<T>
    {
        public T this[int index] => throw new IndexOutOfRangeException();
        public int Count => -1;
        public IEnumerator<T> GetEnumerator() { yield break; }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private static void Typical()
    {
        var result = H.Evaluate(CargoFit.Feature.Pallets, TypicalRows(), TypicalRoute());
        Eq(CargoFit.Verdict.Compatible, result.Verdict, "typical.verdict");
        Eq(S.Complete, result.State, "typical.state");
        True(result.HasPlan, "typical.hasPlan");
        Eq((string)null, result.ErrorCode, "typical.errorCode");
        Eq(0, result.MissingFeatures.Count, "typical.missing");
        Eq(3, result.Stops.Count, "typical.stops");
        Eq(3L, result.TotalTemporaryRemovals, "typical.totalRemoved");
        Eq(2L, result.PeakTemporaryRemovals, "typical.peakRemoved");
        Eq(7L, result.TotalDeliveredPallets, "typical.totalDelivered");

        var stop0 = result.Stops[0];
        Eq(0, stop0.StopIndex, "s0.index");
        Eq("HALA-A", stop0.HallId, "s0.hall");
        Eq(2L, stop0.TemporaryRemovalCount, "s0.removedCount");
        Eq(3L, stop0.DeliveredCount, "s0.deliveredCount");
        SeqEq(new[] { "P-201", "P-203" }, stop0.TemporarilyRemovedPalletIds, "s0.removed");
        SeqEq(new[] { "P-101", "P-202", "P-204" }, stop0.DeliveredPalletIds, "s0.delivered");
        Eq(2, stop0.Rows.Count, "s0.rows");
        Eq("R1", stop0.Rows[0].RowId, "s0.r1.id");
        Eq(0, stop0.Rows[0].TemporarilyRemovedPalletIds.Count, "s0.r1.removed");
        SeqEq(new[] { "P-101" }, stop0.Rows[0].DeliveredPalletIds, "s0.r1.delivered");
        SeqEq(new[] { "P-102", "P-103" }, stop0.Rows[0].RemainingPalletIds, "s0.r1.remaining");
        Eq("R2", stop0.Rows[1].RowId, "s0.r2.id");
        SeqEq(new[] { "P-201", "P-203" }, stop0.Rows[1].TemporarilyRemovedPalletIds, "s0.r2.removed");
        SeqEq(new[] { "P-202", "P-204" }, stop0.Rows[1].DeliveredPalletIds, "s0.r2.delivered");
        SeqEq(new[] { "P-201", "P-203" }, stop0.Rows[1].RemainingPalletIds, "s0.r2.remaining");

        var stop1 = result.Stops[1];
        Eq(1, stop1.StopIndex, "s1.index");
        Eq("HALA-C", stop1.HallId, "s1.hall");
        Eq(1L, stop1.TemporaryRemovalCount, "s1.removedCount");
        Eq(2L, stop1.DeliveredCount, "s1.deliveredCount");
        SeqEq(new[] { "P-102" }, stop1.TemporarilyRemovedPalletIds, "s1.removed");
        SeqEq(new[] { "P-103", "P-201" }, stop1.DeliveredPalletIds, "s1.delivered");
        SeqEq(new[] { "P-102" }, stop1.Rows[0].TemporarilyRemovedPalletIds, "s1.r1.removed");
        SeqEq(new[] { "P-103" }, stop1.Rows[0].DeliveredPalletIds, "s1.r1.delivered");
        SeqEq(new[] { "P-102" }, stop1.Rows[0].RemainingPalletIds, "s1.r1.remaining");
        Eq(0, stop1.Rows[1].TemporarilyRemovedPalletIds.Count, "s1.r2.removed");
        SeqEq(new[] { "P-201" }, stop1.Rows[1].DeliveredPalletIds, "s1.r2.delivered");
        SeqEq(new[] { "P-203" }, stop1.Rows[1].RemainingPalletIds, "s1.r2.remaining");

        var stop2 = result.Stops[2];
        Eq(2, stop2.StopIndex, "s2.index");
        Eq("HALA-B", stop2.HallId, "s2.hall");
        Eq(0L, stop2.TemporaryRemovalCount, "s2.removedCount");
        Eq(2L, stop2.DeliveredCount, "s2.deliveredCount");
        Eq(0, stop2.TemporarilyRemovedPalletIds.Count, "s2.removed");
        SeqEq(new[] { "P-102", "P-203" }, stop2.DeliveredPalletIds, "s2.delivered");
        Eq(0, stop2.Rows[0].RemainingPalletIds.Count, "s2.r1.remaining");
        Eq(0, stop2.Rows[1].RemainingPalletIds.Count, "s2.r2.remaining");

        Eq(2, result.FinalRows.Count, "final.rows");
        Eq("R1", result.FinalRows[0].RowId, "final.r1");
        Eq(0, result.FinalRows[0].RemainingPalletIds.Count, "final.r1.remaining");
        Eq("R2", result.FinalRows[1].RowId, "final.r2");
        Eq(0, result.FinalRows[1].RemainingPalletIds.Count, "final.r2.remaining");
    }

    private static void BoundarySharedBlocker()
    {
        var rows = new[]
        {
            new R("R-MAIN", new[]
            {
                new P("P-BLOCK", "HALA-X"),
                new P("P-1", "HALA-A"),
                new P("P-2", "HALA-A")
            })
        };
        var route = new[] { "HALA-A", "HALA-X" };
        var result = H.Evaluate(CargoFit.Feature.Pallets, rows, route);

        Eq(S.Complete, result.State, "boundary.state");
        Eq(2, result.Stops.Count, "boundary.stops");

        var stop0 = result.Stops[0];
        Eq("HALA-A", stop0.HallId, "b.s0.hall");
        Eq(1L, stop0.TemporaryRemovalCount, "b.s0.removedCount");
        Eq(2L, stop0.DeliveredCount, "b.s0.deliveredCount");
        SeqEq(new[] { "P-BLOCK" }, stop0.TemporarilyRemovedPalletIds, "b.s0.removed");
        SeqEq(new[] { "P-1", "P-2" }, stop0.DeliveredPalletIds, "b.s0.delivered");
        SeqEq(new[] { "P-BLOCK" }, stop0.Rows[0].TemporarilyRemovedPalletIds, "b.s0.row.removed");
        SeqEq(new[] { "P-1", "P-2" }, stop0.Rows[0].DeliveredPalletIds, "b.s0.row.delivered");
        SeqEq(new[] { "P-BLOCK" }, stop0.Rows[0].RemainingPalletIds, "b.s0.row.remaining");

        var stop1 = result.Stops[1];
        Eq("HALA-X", stop1.HallId, "b.s1.hall");
        Eq(0L, stop1.TemporaryRemovalCount, "b.s1.removedCount");
        SeqEq(new[] { "P-BLOCK" }, stop1.DeliveredPalletIds, "b.s1.delivered");
        Eq(0, stop1.Rows[0].RemainingPalletIds.Count, "b.s1.remaining");

        Eq(1L, result.TotalTemporaryRemovals, "b.totalRemoved");
        Eq(1L, result.PeakTemporaryRemovals, "b.peakRemoved");
        Eq(3L, result.TotalDeliveredPallets, "b.totalDelivered");
    }

    private static void CargoFitVerdicts()
    {
        const CargoFit.Feature pallets = CargoFit.Feature.Pallets;

        var unknownNull = H.Evaluate(null, null, null);
        Eq(CargoFit.Verdict.Unknown, unknownNull.Verdict, "cf.null.verdict");
        Eq(S.Unknown, unknownNull.State, "cf.null.state");
        True(!unknownNull.HasPlan, "cf.null.noPlan");
        Eq(0, unknownNull.Stops.Count, "cf.null.stops");
        Eq(0, unknownNull.FinalRows.Count, "cf.null.finalRows");
        Eq(0, unknownNull.MissingFeatures.Count, "cf.null.missing");

        var unknownFlag = H.Evaluate((CargoFit.Feature)128, TypicalRows(), TypicalRoute());
        Eq(CargoFit.Verdict.Unknown, unknownFlag.Verdict, "cf.flag.verdict");
        Eq(S.Unknown, unknownFlag.State, "cf.flag.state");
        True(!unknownFlag.HasPlan, "cf.flag.noPlan");
        Eq(0, unknownFlag.Stops.Count, "cf.flag.stops");

        var incompatible = H.Evaluate(CargoFit.Feature.Refrigeration, TypicalRows(), TypicalRoute());
        Eq(CargoFit.Verdict.Incompatible, incompatible.Verdict, "cf.incompat.verdict");
        Eq(S.Incompatible, incompatible.State, "cf.incompat.state");
        True(!incompatible.HasPlan, "cf.incompat.noPlan");
        Eq(0, incompatible.Stops.Count, "cf.incompat.stops");
        SeqEq(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures, "cf.incompat.missing");

        var incompatibleNone = H.Evaluate(CargoFit.Feature.None, TypicalRows(), TypicalRoute());
        Eq(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict, "cf.none.verdict");
        Eq(S.Incompatible, incompatibleNone.State, "cf.none.state");
        SeqEq(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures, "cf.none.missing");

        var compatibleExtra = H.Evaluate(pallets | CargoFit.Feature.LooseBulk, TypicalRows(), TypicalRoute());
        Eq(CargoFit.Verdict.Compatible, compatibleExtra.Verdict, "cf.extra.verdict");
        Eq(S.Complete, compatibleExtra.State, "cf.extra.state");
        True(compatibleExtra.HasPlan, "cf.extra.hasPlan");
    }

    private static void InvalidData()
    {
        const CargoFit.Feature pallets = CargoFit.Feature.Pallets;
        Eq("rows_null", H.Evaluate(pallets, null, TypicalRoute()).ErrorCode, "inv.rows_null");
        Eq("hall_order_null", H.Evaluate(pallets, TypicalRows(), null).ErrorCode, "inv.hall_null");
        Eq("rows_count_negative", H.Evaluate(pallets, new NegativeCountList<R>(), TypicalRoute()).ErrorCode, "inv.rows_neg");
        Eq("hall_order_count_negative", H.Evaluate(pallets, TypicalRows(), new NegativeCountList<string>()).ErrorCode, "inv.hall_neg");
        Eq("invalid_hall_id", H.Evaluate(pallets, new R[0], new[] { " HALA-A" }).ErrorCode, "inv.hall_id");
        Eq("duplicate_hall_id", H.Evaluate(pallets, new R[0], new[] { "HALA-A", "HALA-A" }).ErrorCode, "inv.hall_dup");
        Eq("invalid_row_id", H.Evaluate(pallets, new[] { new R(" ", new P[0]) }, TypicalRoute()).ErrorCode, "inv.row_id");
        Eq("duplicate_row_id", H.Evaluate(pallets, new[] { new R("R1", new P[0]), new R("R1", new P[0]) }, TypicalRoute()).ErrorCode, "inv.row_dup");
        Eq("row_pallets_null", H.Evaluate(pallets, new[] { new R("R1", null) }, TypicalRoute()).ErrorCode, "inv.pallets_null");
        Eq("row_pallets_count_negative", H.Evaluate(pallets, new[] { new R("R1", new NegativeCountList<P>()) }, TypicalRoute()).ErrorCode, "inv.pallets_neg");
        Eq("invalid_pallet_id", H.Evaluate(pallets, new[] { new R("R1", new[] { new P("P1 ", "HALA-A") }) }, new[] { "HALA-A" }).ErrorCode, "inv.pallet_id");
        Eq("invalid_pallet_hall_id", H.Evaluate(pallets, new[] { new R("R1", new[] { new P("P1", "") }) }, new[] { "HALA-A" }).ErrorCode, "inv.pallet_hall");
        Eq(S.InvalidData, H.Evaluate(pallets, null, TypicalRoute()).State, "inv.state");

        var dupCrossRow = H.Evaluate(pallets, new[]
        {
            new R("R1", new[] { new P("P-DUP", "HALA-A") }),
            new R("R2", new[] { new P("P-DUP", "HALA-A") })
        }, new[] { "HALA-A" });
        Eq(S.InvalidData, dupCrossRow.State, "inv.cross.state");
        Eq("duplicate_pallet_id", dupCrossRow.ErrorCode, "inv.cross.code");

        var dupSameRow = H.Evaluate(pallets, new[]
        {
            new R("R1", new[] { new P("P-DUP", "HALA-A"), new P("P-DUP", "HALA-B") })
        }, new[] { "HALA-A", "HALA-B" });
        Eq(S.InvalidData, dupSameRow.State, "inv.same.state");
        Eq("duplicate_pallet_id", dupSameRow.ErrorCode, "inv.same.code");
    }

    private static void Infeasible()
    {
        var rows = new[]
        {
            new R("R1", new[]
            {
                new P("P-2", "HALA-MISS-B"),
                new P("P-1", "HALA-OK"),
                new P("P-3", "HALA-MISS-A"),
                new P("P-4", "HALA-MISS-B")
            })
        };
        var result = H.Evaluate(CargoFit.Feature.Pallets, rows, new[] { "HALA-OK" });
        Eq(CargoFit.Verdict.Compatible, result.Verdict, "inf.verdict");
        Eq(S.Infeasible, result.State, "inf.state");
        True(!result.HasPlan, "inf.noPlan");
        Eq("hall_not_in_route", result.ErrorCode, "inf.code");
        Eq(0, result.Stops.Count, "inf.stops");
        SeqEq(new[] { "HALA-MISS-A", "HALA-MISS-B" }, result.UnvisitedHallIds, "inf.halls");
        SeqEq(new[] { "P-2", "P-3", "P-4" }, result.UndeliveredPalletIds, "inf.pallets");
    }

    private static void EmptyCases()
    {
        var rows = new[]
        {
            new R("R1", new[] { new P("P-1", "HALA-B") }),
            new R("R2", new P[0])
        };
        var route = new[] { "HALA-A", "HALA-B", "HALA-C" };
        var result = H.Evaluate(CargoFit.Feature.Pallets, rows, route);
        Eq(S.Complete, result.State, "empty.state");
        Eq(0L, result.TotalTemporaryRemovals, "empty.totalRemoved");
        Eq(1L, result.TotalDeliveredPallets, "empty.totalDelivered");
        Eq(0L, result.Stops[0].DeliveredCount, "empty.s0.delivered");
        SeqEq(new[] { "P-1" }, result.Stops[0].Rows[0].RemainingPalletIds, "empty.s0.remaining");
        Eq(1L, result.Stops[1].DeliveredCount, "empty.s1.delivered");
        Eq(0, result.Stops[1].Rows[0].RemainingPalletIds.Count, "empty.s1.remaining");
        Eq(0L, result.Stops[2].DeliveredCount, "empty.s2.delivered");

        var empty = H.Evaluate(CargoFit.Feature.Pallets, new R[0], new string[0]);
        Eq(S.Complete, empty.State, "empty.manifest.state");
        Eq(0, empty.Stops.Count, "empty.manifest.stops");
        Eq(0, empty.FinalRows.Count, "empty.manifest.finalRows");
    }

    private static void Repeatability()
    {
        var r1Pallets = new[]
        {
            new P("P-101", "HALA-A"),
            new P("P-102", "HALA-B"),
            new P("P-103", "HALA-C")
        };
        var r2Pallets = new[]
        {
            new P("P-201", "HALA-C"),
            new P("P-202", "HALA-A"),
            new P("P-203", "HALA-B"),
            new P("P-204", "HALA-A")
        };
        var rowsA = new[] { new R("R2", r2Pallets), new R("R1", r1Pallets) };
        var rowsB = new[] { new R("R1", r1Pallets), new R("R2", r2Pallets) };
        var route = new[] { "HALA-A", "HALA-C", "HALA-B" };

        var first = H.Evaluate(CargoFit.Feature.Pallets, rowsA, route);
        var second = H.Evaluate(CargoFit.Feature.Pallets, rowsB, route);
        var third = H.Evaluate(CargoFit.Feature.Pallets, rowsA, route);

        Eq("R2", rowsA[0].Id, "rep.input.r2");
        Eq("R1", rowsA[1].Id, "rep.input.r1");
        Eq("P-201", r2Pallets[0].Id, "rep.input.p201");
        Eq("P-204", r2Pallets[3].Id, "rep.input.p204");
        Eq("HALA-A", route[0], "rep.input.route");

        Eq(first.State, second.State, "rep.state2");
        Eq(first.State, third.State, "rep.state3");
        Eq(first.TotalTemporaryRemovals, second.TotalTemporaryRemovals, "rep.total2");
        Eq(first.PeakTemporaryRemovals, second.PeakTemporaryRemovals, "rep.peak2");
        Eq(first.TotalDeliveredPallets, second.TotalDeliveredPallets, "rep.delivered2");
        Eq(first.Stops.Count, second.Stops.Count, "rep.stops2");
        Eq(first.Stops.Count, third.Stops.Count, "rep.stops3");
        for (int s = 0; s < first.Stops.Count; s++)
        {
            Eq(first.Stops[s].HallId, second.Stops[s].HallId, "rep.s" + s + ".hall");
            SeqEq(ToArray(first.Stops[s].TemporarilyRemovedPalletIds), second.Stops[s].TemporarilyRemovedPalletIds, "rep.s" + s + ".removed");
            SeqEq(ToArray(first.Stops[s].DeliveredPalletIds), second.Stops[s].DeliveredPalletIds, "rep.s" + s + ".delivered");
            for (int r = 0; r < first.Stops[s].Rows.Count; r++)
            {
                Eq(first.Stops[s].Rows[r].RowId, second.Stops[s].Rows[r].RowId, "rep.s" + s + ".r" + r + ".id");
                SeqEq(ToArray(first.Stops[s].Rows[r].TemporarilyRemovedPalletIds), second.Stops[s].Rows[r].TemporarilyRemovedPalletIds, "rep.s" + s + ".r" + r + ".removed");
                SeqEq(ToArray(first.Stops[s].Rows[r].DeliveredPalletIds), second.Stops[s].Rows[r].DeliveredPalletIds, "rep.s" + s + ".r" + r + ".delivered");
                SeqEq(ToArray(first.Stops[s].Rows[r].RemainingPalletIds), second.Stops[s].Rows[r].RemainingPalletIds, "rep.s" + s + ".r" + r + ".remaining2");
                SeqEq(ToArray(first.Stops[s].Rows[r].RemainingPalletIds), third.Stops[s].Rows[r].RemainingPalletIds, "rep.s" + s + ".r" + r + ".remaining3");
            }
        }
    }

    private static void OrdinalOrdering()
    {
        var rows = new[]
        {
            new R("a", new[] { new P("p-1", "HALA-B"), new P("p-2", "HALA-A") }),
            new R("B", new[] { new P("P-1", "HALA-B"), new P("P-2", "HALA-A") })
        };
        var result = H.Evaluate(CargoFit.Feature.Pallets, rows, new[] { "HALA-A", "HALA-B" });
        Eq(S.Complete, result.State, "ord.state");
        Eq("B", result.Stops[0].Rows[0].RowId, "ord.row0");
        Eq("a", result.Stops[0].Rows[1].RowId, "ord.row1");
        SeqEq(new[] { "P-1", "p-1" }, result.Stops[0].TemporarilyRemovedPalletIds, "ord.removed");
        SeqEq(new[] { "P-2", "p-2" }, result.Stops[0].DeliveredPalletIds, "ord.delivered");
        Eq("B", result.FinalRows[0].RowId, "ord.final0");
        Eq("a", result.FinalRows[1].RowId, "ord.final1");
    }

    private static T[] ToArray<T>(IReadOnlyList<T> list)
    {
        var array = new T[list.Count];
        for (int i = 0; i < list.Count; i++) array[i] = list[i];
        return array;
    }

    private static int Main()
    {
        Typical();
        BoundarySharedBlocker();
        CargoFitVerdicts();
        InvalidData();
        Infeasible();
        EmptyCases();
        Repeatability();
        OrdinalOrdering();
        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
