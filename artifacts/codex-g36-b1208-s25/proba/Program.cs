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

static void Check(OfferTradeoff model, string unpriced, params (string Id, string Expected)[] expected)
{
    var missing = string.Join(",", model.Unpriced);
    if (missing != unpriced || model.BetterVariantIds.Count != expected.Length)
        throw new Exception("Invalid partition");
    Console.WriteLine($"Unpriced=[{missing}]");
    foreach (var (id, alternatives) in expected)
    {
        var actual = string.Join(",", model.BetterVariantIds[id]);
        Console.WriteLine($"{id} -> [{actual}]");
        if (actual != alternatives) throw new Exception(id);
    }
}
Check(new OfferTradeoff(rows), "E", ("A", ""), ("B", "A,D"), ("C", ""), ("D", ""));
Check(new OfferTradeoff(new[]
{
    ("X", OfferMargin.Calculate(3, 5, 0, 100, 1)),
    ("Z", OfferMargin.Calculate(2, 4, 0, 100, 1)),
    ("Y", OfferMargin.Calculate(2, 3, 0, 100, 1))
}), "", ("X", "Z,Y"), ("Z", "Y"), ("Y", ""));
Check(new OfferTradeoff(Array.Empty<(string, OfferMargin)>()), "");
Console.WriteLine("PASS");
