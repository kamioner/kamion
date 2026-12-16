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
