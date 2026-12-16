using System;
using System.Linq;
using Game.Gameplay;

const double capacity = 60, current = 20, trip = 55, reserve = 10;
const decimal price = 5m;
Console.WriteLine($"WORKING_VALUE capacity={capacity} current={current} trip={trip} reserve={reserve} L price={price} PLN/L");
var request = trip + reserve - current;
var baseline = FuelQuote.Calculate(capacity, current, request, price);
Console.WriteLine($"FuelQuote request={request} L result={baseline} (L, PLN)");
if (baseline != (40d, 200m)) throw new Exception("FuelQuote");

var result = FuelReserveTarget.Calculate(capacity, current, trip, reserve, price);
Console.WriteLine($"FuelReserveTarget added={result.AddedLitres} L final={result.FinalLitres} L cost={result.CostPln} PLN shortfall={result.ShortfallLitres} L");
if ((result.AddedLitres, result.FinalLitres, result.CostPln, result.ShortfallLitres) != (40d, 60d, 200m, 5d))
    throw new Exception("FuelReserveTarget");
{
    var r = FuelReserveTarget.Calculate(60, 60, 55, 10, 5m);
    if ((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres) != (0d, 60d, (decimal?)0m, 5d))
        throw new Exception("FullTank");
}
{
    var r = FuelReserveTarget.Calculate(60, 20, 55, 10, null);
    if ((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres) != (40d, 60d, (decimal?)null, 5d))
        throw new Exception("MissingPrice");
}
{
    var r = FuelReserveTarget.Calculate(60, 20, 5, 10, 5m);
    if ((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres) != (0d, 20d, (decimal?)0m, 0d))
        throw new Exception("EnoughFuel");
}
{
    var r = FuelReserveTarget.Calculate(60, 20, 15.25, 5, 5.123m);
    if ((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres) != (0.25d, 20.25d, (decimal?)1.28075m, 0d))
        throw new Exception("Fraction");
}
{
    var r = FuelReserveTarget.Calculate(60, 20, 50, 10, 0m);
    if ((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres) != (40d, 60d, (decimal?)0m, 0d))
        throw new Exception("ExactCapacity");
}
{
    var r = FuelReserveTarget.Calculate(60, 20, 55, 10, 5m);
    if ((r.AddedLitres, r.FinalLitres, r.CostPln, r.ShortfallLitres) != (40d, 60d, (decimal?)200m, 5d))
        throw new Exception("OverCapacity");
}

var routes = new[] { (58d, 10d), (55d, 10d), (59d, 10d) };
var original = routes.ToArray();
var results = FuelReserveTarget.CalculateAll(60, 20, routes, 5m);
if (!routes.SequenceEqual(original) || !results.Select(r => r.ShortfallLitres).SequenceEqual(new[] { 8d, 5d, 9d }))
    throw new Exception("Order or mutation");

static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentOutOfRangeException) { return; }
    throw new Exception("Accepted invalid input");
}
Reject(() => FuelReserveTarget.Calculate(61, 61, 0, 0, -1m));
Reject(() => FuelReserveTarget.Calculate(60, 61, 0, 0, 5m));
foreach (double bad in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
{
    Reject(() => FuelReserveTarget.Calculate(bad, 20, 55, 10, 5m));
    Reject(() => FuelReserveTarget.Calculate(60, bad, 55, 10, 5m));
    Reject(() => FuelReserveTarget.Calculate(60, 20, bad, 10, 5m));
    Reject(() => FuelReserveTarget.Calculate(60, 20, 55, bad, 5m));
}
try
{
    FuelReserveTarget.Calculate(60, 20, double.MaxValue, double.MaxValue, null);
    throw new Exception("Accepted overflow");
}
catch (OverflowException) { }
Console.WriteLine("PASS volume, price, shortfall, ties, input unchanged, invalid inputs, overflow");
