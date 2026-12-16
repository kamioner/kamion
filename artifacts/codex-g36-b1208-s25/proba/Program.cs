using System;
using Game.Gameplay;

var rows = new (string Id, OfferMargin Margin)[]
{
    ("A", OfferMargin.Calculate(10, 4, 0, 100, 1)),
    ("B", OfferMargin.Calculate(9, 4, 0, 100, 1)),
    ("C", OfferMargin.Calculate(13, 5, 0, 100, 1)),
    ("D", OfferMargin.Calculate(10, 4, 0, 100, 1)),
    ("E", OfferMargin.Calculate(20, 4, 0, null, 1))
};
Console.WriteLine("WORKING_VALUE | emptyKm=0 price=1 PLN/l consumption=100 l/100km (E=null)");
foreach (var (id, m) in rows)
    Console.WriteLine($"{id} km={(id == "C" ? 5 : 4)} payment={m.PaymentPln} fuel={m.FuelCostPln?.ToString() ?? "null"} result={m.ResultPln?.ToString() ?? "null"} PLN");
