using System;
using System.Linq;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE PLN: wypłata/koszt => ResultPln");
OfferMargin M(decimal payment, decimal? cost) => OfferMargin.Calculate(payment, 100, 0, 1, cost);
Check(new[] { M(100,50), M(60,30), M(10,0), M(4,null) }, new[]{0,1}, new[]{2}, new[]{3});
Check(new[] { M(7,null), M(5,null) }, Array.Empty<int>(), Array.Empty<int>(), new[]{0,1});
Check(Array.Empty<OfferMargin>(), Array.Empty<int>(), Array.Empty<int>(), Array.Empty<int>());
Check(new[] { M(1,2), M(80,100), M(0,0), M(8,10) }, new[]{1,3}, new[]{2}, Array.Empty<int>());
Check(new[] { M(1.05m,1), M(0.11m,0.10m) }, new[]{1}, Array.Empty<int>(), Array.Empty<int>());

void Check(OfferMargin[] input, int[] leaders, int[] zero, int[] unknown)
{
    Console.WriteLine("[" + string.Join(", ", input.Select(m =>
        $"{m.PaymentPln}/{m.FuelCostPln?.ToString() ?? "?"} => {m.ResultPln?.ToString() ?? "?"}")) + "]");
    var before = input.ToArray();
    var result = new OfferReturnRatio(input);
    if (!before.SequenceEqual(input) || !leaders.SequenceEqual(result.Leaders)
        || !zero.SequenceEqual(result.ZeroCost) || !unknown.SequenceEqual(result.UnknownCost))
        throw new Exception("Błędny ranking lub zmiana wejścia");
    Console.WriteLine($"PASS liderzy [{string.Join(",", result.Leaders)}] zero [{string.Join(",", result.ZeroCost)}] brak [{string.Join(",", result.UnknownCost)}], wejście bez zmian");
}

Check(new[] { M(decimal.MaxValue - 1, decimal.MaxValue), M(decimal.MaxValue, decimal.MaxValue) },
    new[]{1}, Array.Empty<int>(), Array.Empty<int>());
