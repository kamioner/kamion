using System;
using Game.Gameplay;
using static Game.Gameplay.CrateMidnightReport;
using static Game.Gameplay.CargoFit;

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
static void Throws<T>(Action run) where T : Exception
{
    try { run(); }
    catch (T) { return; }
    throw new Exception("Expected " + typeof(T));
}

var openings = new[] { ("a", 50L), ("A", 100L), ("B", -7L) };
var events = new[] {
    ("A", 172800L, Kind.Deposit, 999L), ("A", 172799L, Kind.Deduction, 30L),
    ("A", 86400L, Kind.Deposit, 20L), ("a", 86399L, Kind.Payout, 999L),
    ("A", 86401L, Kind.Payout, 150L), ("a", 86401L, Kind.Deposit, 10L)
};
Console.WriteLine("WORKING_VALUE [86400,172800) PLN gr");
foreach (var feature in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var result = Calculate(feature, 86400, openings, events);
    Console.WriteLine($"{feature?.ToString() ?? "null"} {result.Status} rows={result.Rows.Count}");
    if (feature != Feature.Pallets)
    {
        Check(result.Rows.Count == 0 && result.Status == (feature == null ? Verdict.Unknown : Verdict.Incompatible));
        continue;
    }
    Check(result.Status == Verdict.Compatible && result.Rows.Count == 3);
    int index = 0;
    var expected = new[] { ("A", -60L), ("B", -7L), ("a", 60L) };
    foreach (var row in result.Rows)
    {
        Console.WriteLine($"{row.CompanyId} {row.Opening} + {row.Deposits} - {row.Payouts} - {row.Deductions} = {row.Closing}");
        Check((row.CompanyId, row.Closing) == expected[index++]);
    }
    Check(result.Rows[0].Payouts == 150 && result.Rows[0].Deductions == 30);
}
Check(openings[0].Item1 == "a" && events[0].Item2 == 172800);
const Feature p = Feature.Pallets;
var empty = Array.Empty<(string,long)>();
var plus = ("x", 0L, Kind.Deposit, 1L);
var minus = ("x", 1L, Kind.Payout, 1L);
Check(Calculate(p, 0, empty, new[]{plus,plus}).Rows[0].Closing == 2);
var max = new[]{("x",long.MaxValue)};
Check(Calculate(p, 0, max, new[]{plus,minus}).Rows[0].Closing == long.MaxValue);
Throws<OverflowException>(() => Calculate(p, 0, max, new[]{plus}));
Throws<OverflowException>(() => Calculate(p, 0, empty, new[]{plus, ("x",0L,Kind.Deposit,long.MaxValue)}));
Throws<OverflowException>(() => Calculate(p, long.MaxValue / 86400 * 86400, empty, events));
Throws<ArgumentException>(() => Calculate(p, 0, new[]{("x",1L),("x",2L)}, events));
Throws<ArgumentException>(() => Calculate(p, 0, empty, new[]{("x",0L,Kind.Payout,-1L)}));
Throws<ArgumentException>(() => Calculate(p, 0, empty, new[]{(" ",0L,Kind.Deposit,1L)}));
Throws<ArgumentOutOfRangeException>(() => Calculate(p, 1, empty, events));
Throws<ArgumentOutOfRangeException>(() => Calculate(p, 0, empty, new[]{("x",0L,(Kind)99,1L)}));
Throws<ArgumentNullException>(() => Calculate(p, 0, empty, null));
Console.WriteLine("PASS");
