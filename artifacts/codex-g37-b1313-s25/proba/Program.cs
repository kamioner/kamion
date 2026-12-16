using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE PLN: payment / fuel / result");
var a = OfferMargin.Calculate(100m, 100, 0, 20, 1m);
var b = OfferMargin.Calculate(120m, 100, 0, 50, 1m);
foreach (var offer in new[] { a, b })
    Console.WriteLine($"{offer.PaymentPln} / {offer.FuelCostPln} / {offer.ResultPln}");
if (a.ResultPln != 80m || b.ResultPln != 70m) throw new Exception("OfferMargin");
