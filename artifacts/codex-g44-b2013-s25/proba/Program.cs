using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using Line = Game.Gameplay.ReceiptClaimEstimate.Line;
using static Game.Gameplay.ReceiptClaimEstimate;

static void Check(bool ok)
{
    if (!ok) throw new Exception("B2013 FAIL");
}

static void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception("Expected " + typeof(T));
}

var lines = new[] { new Line("a", 3, 200, 600), new Line("A", 4, 250, 500) };
var zero = new[] { new Line("A", 0, 250, 500) };
var product = new[] { new Line("A", 2, long.MaxValue, 500) };
var sum = new[] { new Line("A", 1, long.MaxValue, 500), new Line("a", 1, 1, 1) };
Console.WriteLine("WORKING_VALUE gr | wspolny 900");
foreach (var input in new[] { lines, zero, product, sum })
foreach (var (declared, expected) in new (F?, V)[] {
    (null, V.Unknown), (F.None, V.Incompatible), (F.Pallets, V.Compatible) })
{
    Console.Write(string.Join(" ", Array.ConvertAll(input,
        x => $"{x.Id}:{x.DisputedUnits}*{x.UnitValueGr}/{x.LimitGr}")) + $" | {declared?.ToString() ?? "null"} | ");
    if (expected == V.Compatible && (input == product || input == sum))
    {
        Throws<OverflowException>(() => Calculate(declared, input, 900));
        Console.WriteLine("OverflowException");
        continue;
    }
    var (status, amounts) = Calculate(declared, input, 900);
    Check(status == expected);
    if (expected != V.Compatible)
    {
        Check(amounts == null);
        Console.WriteLine(status + " | brak wyceny");
        continue;
    }
    var totals = (amounts.BeforeGr, amounts.AfterLineLimitsGr, amounts.AfterGr);
    Check(totals == (input == zero ? (0L, 0L, 0L) : (1600L, 1100L, 900L)));
    if (input == lines)
        Check(amounts.Lines.Count == 2 && amounts.Lines[0] == ("A", 1000L, 500L)
            && amounts.Lines[1] == ("a", 600L, 600L) && lines[0].Id == "a");
    Console.WriteLine($"{status} | {totals}");
}
Throws<ArgumentNullException>(() => Calculate(F.Pallets, null, 0));
Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { lines[0], lines[0] }, 0));
Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { new Line(" ", 1, 1, 1) }, 0));
Throws<ArgumentOutOfRangeException>(() => Calculate(F.Pallets, lines, -1));
foreach (var bad in new[] { new Line("A", -1, 1, 1), new Line("A", 1, -1, 1), new Line("A", 1, 1, -1) })
    Throws<ArgumentOutOfRangeException>(() => Calculate(F.Pallets, new[] { bad }, 0));
Check(Calculate(F.Pallets, Array.Empty<Line>(), 0).Amounts.AfterGr == 0);
Check(Calculate(F.Pallets, lines, 2000).Amounts.AfterGr == 1100);
Console.WriteLine("PASS");
