using System;
using System.Linq;
using Game.Gameplay;
using Delivery = Game.Gameplay.DeliveryLedger.Delivery;

Console.WriteLine("WORKING_VALUE PLN, DefinitionId=A");
Check(("A", 100m), ("A", null), ("A", 130m));
Check(("A", null));
Check();
Check(("A", 0m));
Check(("A", 12.35m), ("a", 900m), ("A", 12.34m), ("A", 12.35m));

static void Check(params (string route, decimal? amount)[] rows)
{
    var entries = rows.Select(r => new Delivery(Guid.NewGuid(), r.route, r.amount)).ToArray();
    var paid = entries.Where(d => d.DefinitionId == "A" && d.Payment.HasValue)
                      .Select(d => d.Payment).ToArray();
    var expected = (paid.Length, paid.Min(), paid.Max(), paid.Max() - paid.Min());
    string input = string.Join(", ", entries.Select(d => $"{d.DefinitionId}={Show(d.Payment)}"));
    Console.WriteLine($"[{input}] baza (n,min,max,rozstęp) = {expected.Item1}, {Show(expected.Item2)}, {Show(expected.Item3)}, {Show(expected.Item4)}");
    var before = entries.ToArray();
    var result = RoutePayoutRange.Calculate(entries, "A");
    var actual = (result.PaidCount, result.Minimum, result.Maximum, result.Spread);
    if (actual != expected || !entries.SequenceEqual(before))
        throw new Exception($"Błąd wyniku lub mutacja dla [{input}] {actual}");
    Console.WriteLine($"PASS po = {result.PaidCount}, {Show(result.Minimum)}, {Show(result.Maximum)}, {Show(result.Spread)} | wejście bez zmian");
}

static string Show(decimal? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null";
