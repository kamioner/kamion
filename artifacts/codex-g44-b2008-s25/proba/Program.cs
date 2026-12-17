using System.Collections.Generic;
using static Game.Gameplay.ReceiptRecountVote;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var cases = new (F? declared, string ids, long[] counts, string expected)[] {
    (null, "AB", new long[]{7,7}, "Unknown"),
    (F.None, "AB", new long[]{7,7}, "Incompatible"),
    (F.Pallets, "AB", new long[]{7,7}, "Agreement/7"),
    (F.Pallets, "AB", new long[]{7,9}, "NeedThird/"),
    (F.Pallets, "ABC", new long[]{7,9,7}, "Majority/7"),
    (F.Pallets, "ABC", new long[]{7,9,9}, "Majority/9"),
    (F.Pallets, "ABC", new long[]{7,9,8}, "Disputed/"),
    (F.Pallets, "AA", new long[]{7,7}, "DuplicateController/")
};
foreach (var c in cases)
{
    var fit = CargoFit.Check(F.Pallets, c.declared).Status;
    Console.Write($"{c.declared?.ToString() ?? "null"} {c.ids} [{string.Join(",", c.counts)}] base={fit} expected={c.expected}");
    var votes = new Vote[c.counts.Length];
    for (int i = 0; i < votes.Length; i++) votes[i] = new Vote(c.ids[i].ToString(), c.counts[i]);
    var result = Evaluate(c.declared, 10, new (string, IReadOnlyList<Vote>)[]{("P", votes)});
    string actual = result.Items.Count == 0 ? result.Fit.ToString()
        : $"{result.Items[0].Status}/{result.Items[0].AcceptedCount}";
    Console.WriteLine($" actual={actual}");
    if (result.Fit != fit || actual != c.expected || result.Items.Count != (fit == CargoFit.Verdict.Compatible ? 1 : 0))
        throw new Exception(actual);
}

var items = new (string Id, IReadOnlyList<Vote> Votes)[] {
    ("a", new[] { new Vote("A", 0), new Vote("a", 0) }),
    ("Z", new[] { new Vote("A", long.MaxValue), new Vote("B", long.MaxValue) }),
    ("x", new[] { new Vote("A", 7), new Vote("B", 9), new Vote("A", 9) }),
    ("y", new[] { new Vote("A", 7) })
};
var rows = Evaluate(F.Pallets, long.MaxValue, items).Items;
if (rows.Count != 4 || rows[0].ItemId != "Z" || rows[0].AcceptedCount != long.MaxValue ||
    rows[1].AcceptedCount != 0 || items[0].Id != "a" || rows[2].Status != Decision.DuplicateController ||
    rows[2].AcceptedCount != null || rows[3].Status != Decision.NeedSecond ||
    Evaluate(null, -1, null).Fit != CargoFit.Verdict.Unknown ||
    Evaluate(F.None, -1, null).Fit != CargoFit.Verdict.Incompatible)
    throw new Exception("Boundary or gate");
Console.WriteLine("PASS ordinal, unchanged input order, 0, Int64.MaxValue, repeated third, single, gate");
void Reject<T>(Action action) where T : ArgumentException
{
    try { action(); }
    catch (T error) when (error.GetType() == typeof(T)) { return; }
    throw new Exception(typeof(T).Name);
}
void Check(params Vote[] votes) =>
    Evaluate(F.Pallets, 10, new (string, IReadOnlyList<Vote>)[]{("P", votes)});
Reject<ArgumentException>(() => Check());
Reject<ArgumentException>(() => Check(default(Vote)));
Reject<ArgumentOutOfRangeException>(() => Check(new Vote("A", -1)));
Reject<ArgumentOutOfRangeException>(() => Check(new Vote("A", 11)));
Reject<ArgumentNullException>(() => Evaluate(F.Pallets, 10, null));
Reject<ArgumentException>(() => Evaluate(F.Pallets, 10, new[]{items[0], items[0]}));
Reject<ArgumentException>(() => Check(new Vote[4]));
Console.WriteLine("PASS empty, missing ID, negative, above limit, null, repeated item, fourth vote");
