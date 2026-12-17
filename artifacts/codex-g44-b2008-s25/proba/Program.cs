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
