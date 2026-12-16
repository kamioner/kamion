using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | PLN | 100 loaded km, 0 empty km, 1 PLN/L");
const decimal balance = 8m;
foreach (decimal payment in new[] { 0m, 100m })
{
    var offers = Array.ConvertAll(new double?[] { 8, 11, null },
        rate => OfferMargin.Calculate(payment, 100, 0, rate, 1m));
    foreach (var offer in offers)
        Console.WriteLine($"balance={balance} payment={payment} L/100km={Show(offer.FuelCostPln)} FuelCostPln={Show(offer.FuelCostPln)} FuelShortfallPln={Show(offer.FuelShortfallPln)}");
}

static string Show(decimal? value) => value?.ToString() ?? "null";
