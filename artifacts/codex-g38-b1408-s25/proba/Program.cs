using System;
using Game.Gameplay;

var plan = new[] { (10d,12d), (0d,9d) };
Console.WriteLine("WORKING_VALUE 20 L, 15 L, 4 PLN/L, (10,12), (0,9)");
var quote = FuelQuote.Calculate(20,15,plan[0].Item1,4m).Value;
if (quote != (5d,20m)) throw new Exception();
Console.WriteLine($"BASE FuelQuote first purchase {quote.AddedLitres} L, {quote.CostPln} PLN; no route result");
var result = FuelPlanReplay.Calculate(20,15,4m,plan);
if (result != (2,8d,1d,20m)) throw new Exception();
Console.WriteLine($"REPLAY leg {result.FailedLegNumber}, remaining {result.RemainingLitres} L, shortfall {result.ShortfallLitres} L, {result.CostPln} PLN");

Check(FuelPlanReplay.Calculate(20, 15, 4m, plan) == ((int? Leg, double Fuel, double Missing, decimal? Cost))(2, 8d, 1d, 20m), "StopBeforeSecond");

Check(FuelPlanReplay.Calculate(20, 20, 4m, new[] { (10d, 20d) }) == ((int? Leg, double Fuel, double Missing, decimal? Cost))(null, 0d, 0d, 0m), "FullTankExactRange");

Check(FuelPlanReplay.Calculate(20, 0, 4m, new[] { (2d, 3d),  (2d, 0d) }) == ((int? Leg, double Fuel, double Missing, decimal? Cost))(1, 2d, 1d, 8m), "EqualRequestsKeepOrder");

Check(FuelPlanReplay.Calculate(20, 15, null, plan) == ((int? Leg, double Fuel, double Missing, decimal? Cost))(2, 8d, 1d, null), "MissingPrice");

Check(FuelPlanReplay.Calculate(1, 0, 1.235m, new[] { (0.25, 0.25),  (0.5, 0d) }) == ((int? Leg, double Fuel, double Missing, decimal? Cost))(null, 0.5, 0d, 0.92625m), "UnroundedTotal");

Check(FuelPlanReplay.Calculate(20, 15, null, Array.Empty<(double, double)>()) == ((int? Leg, double Fuel, double Missing, decimal? Cost))(null, 15d, 0d, null), "Empty");
Check(plan[0] == (10d,12d) && plan[1] == (0d,9d), "Unchanged");
foreach (double x in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
{
    Reject(() => FuelPlanReplay.Calculate(x, 0, 4m, plan));
    Reject(() => FuelPlanReplay.Calculate(20, x, 4m, plan));
    Reject(() => FuelPlanReplay.Calculate(20, 15, 4m, new[] { (x, 1d) }));
    Reject(() => FuelPlanReplay.Calculate(20, 15, 4m, new[] { (0d, 21d),  (0d, x) }));
}
Reject(() => FuelPlanReplay.Calculate(20, 21, 4m, plan));
Reject(() => FuelPlanReplay.Calculate(20, 15, -1m, plan));
Reject(() => FuelPlanReplay.Calculate(20, 15, 4m, null));
Console.WriteLine("PASS invalid inputs");

static void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}

static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Invalid input accepted");
}
