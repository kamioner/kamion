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
