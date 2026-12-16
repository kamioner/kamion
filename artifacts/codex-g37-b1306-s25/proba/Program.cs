using System;
using System.Linq;
using Game.Gameplay;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

Receipt Make(string start) => new Receipt(Guid.ParseExact(start.PadRight(32, '0'), "N"),
    Guid.Parse("abff".PadRight(32, '0')), 5L, 1.25m, 4.12m);
var rows = new[] { Make("ab02"), Make("cdab"), Make("ab01") };
string Ids(Receipt[] items) => string.Join(",", items.Select(r => r.ReceiptId.ToString("N")));
Console.WriteLine($"WORKING_VALUE rows={Ids(rows)} delivery={rows[0].DeliveryId:N} seconds=5 litres=1.25 PLN/l=4.12");
void Check(string prefix, Receipt[] input, bool valid, params Receipt[] expected)
{
    var before = input.Where(r => Guid.TryParseExact(prefix, "N", out var id) && r.ReceiptId == id).ToArray();
    Console.WriteLine($"n={input.Length} filter=[{prefix ?? "<null>"}] before={before.Length} [{Ids(before)}]");
    var snapshot = input.ToArray();
    bool accepted = FuelReceiptLookup.TryFind(input, prefix, out var matches);
    if (accepted != valid || !matches.SequenceEqual(expected) || !snapshot.SequenceEqual(input)
        || matches.Any(r => r.Cost != 5.15m))
        throw new Exception($"Failed [{prefix}]");
    Console.WriteLine($"PASS valid={accepted} after={matches.Count} [{Ids(matches.ToArray())}]");
}
Check("AB", rows, true, rows[0], rows[2]);
Check("a", rows, true, rows[0], rows[2]);
Check("Ab0", rows, true, rows[0], rows[2]);
Check("ab01", rows, true, rows[2]);
Check(rows[0].ReceiptId.ToString("N").ToUpperInvariant(), rows, true, rows[0]);
Check("abff", rows, true);
Check("AB", Array.Empty<Receipt>(), true);
foreach (var bad in new[] { "", "G", null, " AB", "ab-", new string('a', 33), "１" })
    Check(bad, rows, false);
Check("", Array.Empty<Receipt>(), false);
