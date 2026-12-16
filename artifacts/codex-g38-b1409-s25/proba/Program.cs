using System;
using Game.Gameplay;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE capacity=50 current=40 request=20 reserve=5 price=6.12345 PLN/l");
foreach (double route in new[] {42d, 45d, 46d})
{
    var volume = RefuelVolume.Calculate(50, 40, 20);
    var quote = FuelQuote.Calculate(50, 40, 20, 6.12345m);
    Console.WriteLine($"route={route} baseline (added,final)={volume} (added,PLN)={quote}");
    if (volume != (10d, 50d) || quote != (10d, 61.2345m)) throw new Exception("baseline");
    var result = FuelDetourLimit.Calculate(50, 40, 20, route, 5, 6.12345m);
    Console.WriteLine($"after detour={result.DetourLitres} deficit={result.DeficitLitres} covered={result.BasePlanCovered}");
    Check(result.Volume == volume && result.CostPln == quote.Value.CostPln);
    Check(result.DetourLitres == (route == 42 ? 3 : 0));
    Check(result.DeficitLitres == (route == 46 ? 1 : 0) && result.BasePlanCovered == (route != 46));
}
var full = FuelDetourLimit.Calculate(50, 50, 20, 42, 5, null);
Check(full.Volume == (0d, 50d) && full.CostPln == null && full.DetourLitres == 3);
var requests = new[] { 0.25, 0.5 };
var snapshot = (double[])requests.Clone();
var ties = Array.ConvertAll(requests, x => FuelDetourLimit.Calculate(50, 40, x, x, 5, 6.12345m));
Check(requests.AsSpan().SequenceEqual(snapshot));
Check(ties[0].DetourLitres == 35 && ties[1].DetourLitres == 35);
Check(ties[0].CostPln == 1.5308625m && ties[1].CostPln == 3.061725m);
foreach (var x in new[] {-1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity})
{
    Reject(() => FuelDetourLimit.Calculate(x, 0, 0, 0, 0, null));
    Reject(() => FuelDetourLimit.Calculate(50, x, 0, 0, 0, null));
    Reject(() => FuelDetourLimit.Calculate(50, 0, x, 0, 0, null));
    Reject(() => FuelDetourLimit.Calculate(50, 0, 0, x, 0, null));
    Reject(() => FuelDetourLimit.Calculate(50, 0, 0, 0, x, null));
}
Reject(() => FuelDetourLimit.Calculate(50, 51, 0, 0, 0, null));
Reject(() => FuelDetourLimit.Calculate(50, 40, 0, 0, 0, -1m));
Console.WriteLine("PASS baseline, balance, full tank, missing price, precision, ties, unchanged input, invalid inputs");

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentOutOfRangeException) { return; }
    throw new Exception("Expected rejection");
}
