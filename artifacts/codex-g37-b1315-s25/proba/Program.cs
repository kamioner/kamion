using System;
using System.Linq;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE PLN");
var offers = new[] { Row(50,20), Row(55,25), Row(61,30) };
static OfferMargin Row(decimal payment, decimal? cost) =>
    OfferMargin.Calculate(payment, 100, 0, 1, cost);
foreach (var o in offers)
    Console.WriteLine($"{o.PaymentPln}/{o.FuelCostPln} netto={o.ResultPln}");
foreach (decimal budget in new[] {20m, 10m})
{
    var best = offers.Where(o => o.FuelCostPln <= budget).Max(o => o.ResultPln);
    Console.WriteLine($"budzet={budget} baza={best?.ToString() ?? "brak"} doplata poza modelem OfferMargin");
}
Check(offers, 20, 0, 30, 2, 10);
Check(offers, 10, null, null, null, null);
Check(offers, 25, 0, 30, 2, 5);
Check(offers, 30, 2, 31, null, null);
Check(Array.Empty<OfferMargin>(), 20, null, null, null, null);
Check(new[] { Row(999,null), Row(55,25), Row(50,20) }, 20, 2, 30, null, null);
Check(new[] { Row(999,null), Row(90,40), Row(23,22.01m), Row(80,22.01m),
    Row(1,10), Row(19,20) }, 21.99m, 5, -1, 2, 0.02m);

static void Check(OfferMargin[] input, decimal budget, int? baseline, decimal? best,
    int? upgrade, decimal? extra)
{
    var before = input.ToArray();
    var r = OfferUpgradeCost.Calculate(input, budget);
    if ((r.BaselineIndex, r.BestResultPln, r.UpgradeIndex, r.AdditionalBudgetPln)
        != (baseline, best, upgrade, extra) || !input.SequenceEqual(before))
        throw new Exception($"Failed for budget {budget}");
    Console.WriteLine($"PASS budget={budget} base={baseline} net={best} upgrade={upgrade} extra={extra} unchanged");
}
