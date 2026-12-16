using System;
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
