using System;
using System.Collections.Generic;
using Game.Gameplay;
using Run = Game.Gameplay.ShuttleReserveRun;
using M = Game.Gameplay.ShuttleReserveRun.Move;

// Offline probe mirroring Game.Tests.EditMode.B9613Tests (fictional scenario data, WORKING_VALUE).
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

    private static void Throws<T>(Action action, string what) where T : Exception
    {
        _assertions++;
        try { action(); }
        catch (T) { return; }
        catch (Exception e) { throw new Exception("FAIL " + what + ": expected " + typeof(T).Name + ", got " + e.GetType().Name); }
        throw new Exception("FAIL " + what + ": expected " + typeof(T).Name + ", nothing thrown");
    }

    private static int Main()
    {
        const CargoFit.Feature pallets = CargoFit.Feature.Pallets;

        // 1. Typical run: first shortage and minimal extra stock.
        var consumption = new[] { new M("c1", 30, 5), new M("c2", 90, 10), new M("c3", 150, 6), new M("c4", 240, 15) };
        var deliveries = new[] { new M("d1", 60, 8), new M("d2", 180, 20) };
        var typical = Run.Calculate(pallets, 12, consumption, deliveries);
        Eq(CargoFit.Verdict.Compatible, typical.Status, "typical status");
        Eq(150L, typical.Result.Value.FirstShortageMinute, "typical first shortage minute");
        Eq(1L, typical.Result.Value.ShortageTubes, "typical shortage tubes");
        Eq(1L, typical.Result.Value.MinimalExtraInitialStock, "typical extra stock");

        // 2. Boundary: a later delivery does not remove an earlier gap.
        var boundary = Run.Calculate(pallets, 0, new[] { new M("c", 10, 5) }, new[] { new M("d", 20, 10) });
        Eq(10L, boundary.Result.Value.FirstShortageMinute, "boundary minute");
        Eq(5L, boundary.Result.Value.ShortageTubes, "boundary tubes");
        Eq(5L, boundary.Result.Value.MinimalExtraInitialStock, "boundary extra");

        // 3. Delivery booked before consumption at the same minute.
        var balanced = Run.Calculate(pallets, 0, new[] { new M("c", 10, 5) }, new[] { new M("d", 10, 5) });
        Eq(-1L, balanced.Result.Value.FirstShortageMinute, "balanced minute");
        Eq(0L, balanced.Result.Value.ShortageTubes, "balanced tubes");
        Eq(0L, balanced.Result.Value.MinimalExtraInitialStock, "balanced extra");
        var shortByOne = Run.Calculate(pallets, 0,
            new[] { new M("b", 10, 6), new M("a", 10, 1) }, new[] { new M("d", 10, 6) });
        Eq(10L, shortByOne.Result.Value.FirstShortageMinute, "short minute");
        Eq(1L, shortByOne.Result.Value.ShortageTubes, "short tubes");
        Eq(1L, shortByOne.Result.Value.MinimalExtraInitialStock, "short extra");

        // 4. CargoFit gate precedes validation; all three verdicts without a result.
        var unknown = Run.Calculate(null, 0, null, null);
        Eq(CargoFit.Verdict.Unknown, unknown.Status, "unknown status");
        Eq(false, unknown.Result.HasValue, "unknown has no result");
        var unknownBit = Run.Calculate((CargoFit.Feature)8, 0, null, null);
        Eq(CargoFit.Verdict.Unknown, unknownBit.Status, "unknown bit status");
        Eq(false, unknownBit.Result.HasValue, "unknown bit has no result");
        var rejected = Run.Calculate(CargoFit.Feature.None, 0, null, null);
        Eq(CargoFit.Verdict.Incompatible, rejected.Status, "incompatible status");
        Eq(false, rejected.Result.HasValue, "incompatible has no result");
        Eq(CargoFit.Verdict.Compatible, CargoFit.Check(CargoFit.Feature.Pallets, pallets).Status, "gate compatible");
        Eq(CargoFit.Verdict.Incompatible, CargoFit.Check(CargoFit.Feature.Pallets, CargoFit.Feature.None).Status, "gate missing");
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check(CargoFit.Feature.Pallets, null).Status, "gate null declared");
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check(null, pallets).Status, "gate null required");
        Eq(CargoFit.Verdict.Unknown, CargoFit.Check((CargoFit.Feature)16, pallets).Status, "gate unknown required");

        // 5. Invalid data.
        var empty = Array.Empty<M>();
        Throws<ArgumentNullException>(() => Run.Calculate(pallets, 0, null, empty), "null consumption");
        Throws<ArgumentNullException>(() => Run.Calculate(pallets, 0, empty, null), "null deliveries");
        Throws<ArgumentException>(() => Run.Calculate(pallets, -1, empty, empty), "negative initial stock");
        var c = new M("c", 0, 1);
        Throws<ArgumentException>(() => Run.Calculate(pallets, 0, new[] { c, c }, empty), "duplicate consumption id");
        Throws<ArgumentException>(() => Run.Calculate(pallets, 0, new[] { new M(" ", 0, 1) }, empty), "blank id");
        Throws<ArgumentException>(() => Run.Calculate(pallets, 0, new[] { new M("c", -1, 1) }, empty), "negative minute");
        Throws<ArgumentException>(() => Run.Calculate(pallets, 0, new[] { new M("c", 0, 0) }, empty), "zero tubes");
        Throws<ArgumentException>(() => Run.Calculate(pallets, 0, new[] { new M("c", 0, -3) }, empty), "negative tubes");
        var d = new M("d", 0, 1);
        Throws<ArgumentException>(() => Run.Calculate(pallets, 0, empty, new[] { d, d }), "duplicate delivery id");

        // 6. Overflow of the balance.
        Throws<OverflowException>(() => Run.Calculate(pallets, long.MaxValue, empty, new[] { new M("d", 0, 1) }), "overflow on delivery");
        Throws<OverflowException>(() => Run.Calculate(pallets, 0,
            new[] { new M("a", 0, long.MaxValue), new M("b", 1, long.MaxValue) }, empty), "overflow on consumption");

        // 7. Repeatability: same inputs, no mutation.
        var cons = new[] { new M("c2", 90, 20), new M("c1", 30, 5) };
        var dels = new[] { new M("d1", 60, 8) };
        var consCopy = (M[])cons.Clone();
        var delsCopy = (M[])dels.Clone();
        var first = Run.Calculate(pallets, 12, cons, dels);
        var second = Run.Calculate(pallets, 12, cons, dels);
        Eq(90L, first.Result.Value.FirstShortageMinute, "repeat minute");
        Eq(5L, first.Result.Value.ShortageTubes, "repeat tubes");
        Eq(5L, first.Result.Value.MinimalExtraInitialStock, "repeat extra");
        Eq(first.Result, second.Result, "repeat equal");
        SeqEq(consCopy, cons, "consumption unchanged");
        SeqEq(delsCopy, dels, "deliveries unchanged");

        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
