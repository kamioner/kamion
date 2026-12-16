using System;
using Game.Gameplay;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE: 80 + 20 km, 20 l/100 km (null = ?), 5 PLN/l");
var rows = new (string OfferId, string VariantId, OfferMargin Margin)[] {
    ("A", "z", OfferMargin.Calculate(99.99m, 80, 20, 20, 5)),
    ("A", "y", OfferMargin.Calculate(101m, 80, 20, 20, 5)),
    ("B", "x", OfferMargin.Calculate(120m, 80, 20, null, 5)),
    ("A", "c", OfferMargin.Calculate(100m, 80, 20, 20, 5)),
    ("B", "b", OfferMargin.Calculate(90m, 80, 20, 20, 5)),
    ("A", "a", OfferMargin.Calculate(100m, 80, 20, null, 5))
};
Console.WriteLine("ID payment cost result shortfall (PLN)");
foreach (var (offer, variant, m) in rows)
    Console.WriteLine($"{offer}/{variant} {m.PaymentPln} {m.FuelCostPln?.ToString() ?? "?"} {m.ResultPln?.ToString() ?? "?"} {m.FuelShortfallPln?.ToString() ?? "?"}");
