using System;
using Game.Gameplay;
var used = new double[] {10,25,26};
const decimal price = 6.12345m;
Console.WriteLine("WORKING_VALUE capacity=50 start=30 reserve=5 price=6.12345 PLN/l");
foreach (double u in used)
{
    var q = FuelQuote.Calculate(50,30-u,50,price).Value;
    Console.WriteLine($"FuelQuote used={u} arrival={30-u} added={q.AddedLitres} PLN={q.CostPln}");
}
var before = (double[])used.Clone();
var stop = FuelLastSafeStop.Calculate(50,30,5,used,price).Value;
Console.WriteLine($"selected={stop.StationIndex+1} arrival={stop.ArrivalLitres} added={stop.AddedLitres} PLN={stop.CostPln}");
Check(stop == (1,5d,45d,275.55525m));
Check(System.Linq.Enumerable.SequenceEqual(before,used));
Check(FuelLastSafeStop.Calculate(50,30,5,new double[]{25,25},null).Value == (0,5d,45d,(decimal?)null));
Check(FuelLastSafeStop.Calculate(50,50,5,new double[]{0},price).Value == (0,50d,0d,0m));
Check(FuelLastSafeStop.Calculate(50,30,5,new double[]{26},price) == null);
Check(FuelLastSafeStop.Calculate(50,30,5,Array.Empty<double>(),price) == null);
Check(FuelLastSafeStop.Calculate(50,50,0,new[]{0.25},price).Value.CostPln == 1.5308625m);
foreach (var bad in new[]{-1d,double.NaN,double.NegativeInfinity,double.PositiveInfinity})
{
    Reject(() => FuelLastSafeStop.Calculate(bad,0,0,used,price));
    Reject(() => FuelLastSafeStop.Calculate(50,bad,0,used,price));
    Reject(() => FuelLastSafeStop.Calculate(50,30,bad,used,price));
    Reject(() => FuelLastSafeStop.Calculate(50,30,5,new[]{26d,bad},price));
}
Reject(() => FuelLastSafeStop.Calculate(50,51,5,used,price));
Reject(() => FuelLastSafeStop.Calculate(50,30,5,used,-1m));
Reject(() => FuelLastSafeStop.Calculate(50,30,5,new double[]{25,10},price));
Reject(() => FuelLastSafeStop.Calculate(50,30,5,null,price));
Console.WriteLine("PASS");
static void Check(bool ok) { if (!ok) throw new Exception("Assertion failed"); }
static void Reject(Action action)
{
    try { action(); } catch (ArgumentException) { return; }
    throw new Exception("Invalid input accepted");
}
