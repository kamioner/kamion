using System;
using Game.Gameplay;
using static Game.Gameplay.OfferFuelStatus;

Console.WriteLine("WORKING_VALUE PLN | loaded=100 km empty=0 km price=5 PLN/l");
foreach (var (goal, rate, limit, spare, status) in new (decimal, double?, decimal, decimal?, OfferFuelStatus)[] {
    (30m, 15, 70m, -5m, OverLimit), (101m, 15, -1m, -76m, UnreachableTarget),
    (30m, null, 70m, null, MissingEstimate), (101m, null, -1m, null, UnreachableTarget),
    (30m, 14, 70m, 0m, WithinLimit), (30.01m, 13.99, 69.99m, 0.04m, WithinLimit) })
{
    var margin = OfferMargin.Calculate(100m, 100, 0, rate, 5m);
    var result = OfferFuelCeiling.Calculate(margin, goal);
    Console.WriteLine($"payment={margin.PaymentPln} goal={goal} l/100km={rate} cost={margin.FuelCostPln} result={margin.ResultPln} limit={result.LimitPln} spare={result.HeadroomPln} {result.Status}");
    if (result.LimitPln != limit || result.HeadroomPln != spare || result.Status != status)
        throw new Exception($"goal={goal} rate={rate}");
}
if (OfferFuelCeiling.CalculateAll(Array.Empty<OfferMargin>(), 30m).Length != 0)
    throw new Exception("empty");
var input = new[] { OfferMargin.Calculate(105m, 100, 0, 16, 5m), OfferMargin.Calculate(100m, 100, 0, 15, 5m) };
var before = (OfferMargin[])input.Clone();
var rows = OfferFuelCeiling.CalculateAll(input, 30m);
if (rows.Length != 2 || rows[0].LimitPln != 75m || rows[1].LimitPln != 70m ||
    rows[0].HeadroomPln != -5m || rows[1].HeadroomPln != -5m || !input.AsSpan().SequenceEqual(before))
    throw new Exception("order or mutation");
Console.WriteLine("PASS 6 cases + empty + tie order and unchanged input");
