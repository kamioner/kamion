using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE PLN: payment / fuel / result");
var a = OfferMargin.Calculate(100m, 100, 0, 20, 1m);
var b = OfferMargin.Calculate(120m, 100, 0, 50, 1m);
foreach (var offer in new[] { a, b })
    Console.WriteLine($"{offer.PaymentPln} / {offer.FuelCostPln} / {offer.ResultPln}");
if (a.ResultPln != 80m || b.ResultPln != 70m) throw new Exception("OfferMargin");

void Check(OfferMargin oldOffer, OfferMargin newOffer, decimal payment, decimal? cost, decimal? result)
{
    var change = OfferPairChoice.Compare(oldOffer, newOffer).Value;
    if (change.PaymentDeltaPln != payment || change.FuelCostDeltaPln != cost || change.ResultDeltaPln != result)
        throw new Exception("Unexpected delta");
    Console.WriteLine($"PASS delta {payment} / {cost?.ToString() ?? "?"} / {result?.ToString() ?? "?"}");
}

var unknown = OfferMargin.Calculate(120m, 100, 0, 50, null);
var pair = new[] { a, b };
Check(pair[0], pair[1], 20m, 30m, -10m);
Check(pair[1], pair[0], -20m, -30m, 10m);
Check(a, unknown, 20m, null, null);
Check(unknown, a, -20m, null, null);
Check(unknown, unknown, 0m, null, null);
Check(a, OfferMargin.Calculate(100.01m, 100, 0, 20.01, 1m), .01m, .01m, 0m);
if (OfferPairChoice.Compare(null, null).HasValue || OfferPairChoice.Compare(a, null).HasValue
    || OfferPairChoice.Compare(null, b).HasValue || !pair[0].Equals(a) || !pair[1].Equals(b))
    throw new Exception("Incomplete pair or mutation");
Console.WriteLine("PASS empty, incomplete, unchanged inputs");
