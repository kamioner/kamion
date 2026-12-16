using System;
using System.Linq;
using Game.Gameplay;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

Console.WriteLine("WORKING_VALUE PLN");
Receipt Buy(decimal litres, decimal price) => new(Guid.NewGuid(), Guid.NewGuid(), 0, litres, price);
Check(Array.Empty<Receipt>(), 5m, 0m);
Check(new[] { Buy(2m, 6m) }, 5m, 12m, 2m);
Check(new[] { Buy(2m, 6m) }, 6m, 12m, 0m);
Check(new[] { Buy(2m, 6m), Buy(1.25m, 4.99m), Buy(1m, 5m) }, 5m, 23.2375m, 2m, -0.0125m, 0m);

void Check(Receipt[] input, decimal price, decimal historical, params decimal[] expected)
{
    var snapshot = new FuelLedger.Snapshot(input.ToList());
    if (snapshot.TotalCost != historical) throw new Exception("TotalCost");
    Console.WriteLine($"[{string.Join(", ", input.Select(r => $"{r.Litres}L x {r.PricePerLitre}={r.Cost}"))}] ref={price} TotalCost={snapshot.TotalCost}");
    var original = input.ToArray();
    var report = FuelPriceVariance.Calculate(input, price);
    if (!input.SequenceEqual(original) || !report.Rows.Select(r => r.Receipt).SequenceEqual(original)
        || !report.Rows.Select(r => r.Difference).SequenceEqual(expected)
        || report.TotalDifference != expected.Sum() || input.Sum(r => r.Cost) != historical)
        throw new Exception("Variance or input changed");
    Console.WriteLine($"PASS [{string.Join(" | ", report.Rows.Select(r => r.Difference))}] total={report.TotalDifference}");
}
