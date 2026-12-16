using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE PLN | loaded=100 km empty=0 km price=5 PLN/l");
foreach (var (goal, rate) in new (decimal, double?)[] {
    (30m, 15), (101m, 15), (30m, null), (101m, null), (30m, 14), (30.01m, 13.99) })
{
    var margin = OfferMargin.Calculate(100m, 100, 0, rate, 5m);
    Console.WriteLine($"payment={margin.PaymentPln} goal={goal} l/100km={rate} cost={margin.FuelCostPln} result={margin.ResultPln}");
}
