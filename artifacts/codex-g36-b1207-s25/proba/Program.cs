using System;
using System.Linq;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | PLN | 100 loaded km, 0 empty km, 1 PLN/L");
var rates = new double?[] { 8, 11, null };
foreach (decimal payment in new[] { 0m, 100m })
{
    var offers = Array.ConvertAll(rates, rate => OfferMargin.Calculate(payment, 100, 0, rate, 1m));
    Check(8m, new decimal?[] { 0m, 3m, null });
    Check(10.99m, new decimal?[] { 0m, 0.01m, null });

    void Check(decimal balance, decimal?[] expected)
    {
        var actual = OfferCashReserve.ShortfallsPln(offers, balance);
        if (!actual.SequenceEqual(expected))
            throw new Exception($"Unexpected shortfalls for {balance} PLN, payment {payment}");
        for (int i = 0; i < offers.Length; i++)
        {
            var offer = offers[i];
            Console.WriteLine($"balance={balance} payment={payment} L/100km={rates[i]?.ToString() ?? "null"} FuelCostPln={Show(offer.FuelCostPln)} FuelShortfallPln={Show(offer.FuelShortfallPln)} missing={Show(actual[i])}");
        }
    }
}
Console.WriteLine("PASS");

static string Show(decimal? value) => value?.ToString() ?? "null";
