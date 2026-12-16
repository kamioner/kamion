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

var result = new OfferBreakEvenList(rows);
Check("Covered", result.Covered, ("A", "y"), ("A", "c"));
Check("Deficit PLN", result.Deficit, ("A", "z", 0.01m), ("B", "b", 10m));
Check("Unpriced", result.Unpriced, ("B", "x"), ("A", "a"));

static void Check<T>(string group, System.Collections.Generic.IReadOnlyList<T> actual, params T[] expected)
{
    Console.WriteLine($"{group}: {string.Join(", ", actual)}");
    if (!System.Linq.Enumerable.SequenceEqual(actual, expected))
        throw new Exception(group);
    Console.WriteLine("PASS");
}
