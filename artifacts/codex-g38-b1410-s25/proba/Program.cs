using System;
using Game.Gameplay;

var input = (capacity: 60d, before: 30d, after: 50d, request: 20d, price: 5m);
var snapshot = input;
var first = FuelQuote.Calculate(input.capacity, input.before, input.request, input.price);
var second = FuelQuote.Calculate(input.capacity, input.after, input.request, input.price);
Console.WriteLine($"WORKING_VALUE capacity, before, after, request (l), price (PLN/l) = {input}");
Console.WriteLine($"FuelQuote (l, PLN) = {first} -> {second}");
if (first != (20d, 100m) || second != (10d, 50m)) throw new Exception("FuelQuote");

var revision = FuelOrderRevision.Calculate(input.capacity, input.before, input.after, input.request, input.price);
Console.WriteLine($"FuelOrderRevision (delta l, delta PLN, changed) = {revision}");
if (revision != (-10d, -50m, true) || snapshot != input) throw new Exception("Revision");

if (FuelOrderRevision.Calculate(60, 30, 60, 20, 5m) != (-20d, -100m, true)) throw new Exception("60, 30, 60, 20, 5m");
if (FuelOrderRevision.Calculate(60, 60, 60, 20, 5m) != (0d, 0m, false)) throw new Exception("60, 60, 60, 20, 5m");
if (FuelOrderRevision.Calculate(60, 30, 40, 20, 5m) != (0d, 0m, false)) throw new Exception("60, 30, 40, 20, 5m");
if (FuelOrderRevision.Calculate(60, 60, 59.875, 20, 5.123m) != (0.125d, 0.640375m, true)) throw new Exception("60, 60, 59.875, 20, 5.123m");
if (FuelOrderRevision.Calculate(60, 50, 30, 20, 0m) != (10d, 0m, true)) throw new Exception("60, 50, 30, 20, 0m");
if (FuelOrderRevision.Calculate(60, 30, 50, 0, 5m) != (0d, 0m, false)) throw new Exception("60, 30, 50, 0, 5m");
if (FuelOrderRevision.Calculate(60, 30, 60, 20, null).HasValue) throw new Exception("Missing price");
foreach (double bad in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
{
    Reject(() => FuelOrderRevision.Calculate(bad, 0, 0, 20, 5m));
    Reject(() => FuelOrderRevision.Calculate(60, bad, 0, 20, 5m));
    Reject(() => FuelOrderRevision.Calculate(60, 0, bad, 20, 5m));
    Reject(() => FuelOrderRevision.Calculate(60, 0, 0, bad, 5m));
}
Reject(() => FuelOrderRevision.Calculate(60, 61, 0, 20, 5m));
Reject(() => FuelOrderRevision.Calculate(60, 0, 61, 20, 5m));
Reject(() => FuelOrderRevision.Calculate(60, 0, 0, 20, -1m));
Console.WriteLine("PASS: full, tie, fractional PLN, zero price, zero request, missing price, invalid inputs, unchanged input");

static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentOutOfRangeException) { return; }
    throw new Exception("Invalid input accepted");
}
