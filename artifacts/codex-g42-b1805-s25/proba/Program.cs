using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using R = Game.Gameplay.BulkWashGate.Result;
using Rule = Game.Gameplay.BulkWashGate.Rule;

Console.WriteLine("WORKING_VALUE A>B=true B>A=false | declared from to unload check wash | CargoFit | BulkWashGate");
Run(null, "A", "B", 10, 20, null, R.Unknown);
Run(F.None, "A", "B", 10, 20, null, R.Incompatible);
Run(F.LooseBulk, "A", "B", 10, 20, null, R.Required);
Run(F.LooseBulk, "B", "A", 10, 20, null, R.NotRequired);
Run(F.LooseBulk, "A", "C", 10, 20, null, R.MissingRule);
Run(F.LooseBulk, "a", "B", 10, 20, null, R.MissingRule);
Run(F.LooseBulk, "A", "B", 10, 20, 9, R.Required);
Run(F.LooseBulk, "A", "B", 10, 20, 10, R.Required);
Run(F.LooseBulk, "A", "B", 10, 20, 11, R.Washed);
Run(F.LooseBulk, "A", "B", 10, 20, 20, R.Required);
Run(F.LooseBulk, "A", "B", 10, 20, 21, R.Required);
Run(F.LooseBulk, "A", "B", 10, 20, -1, R.InvalidInput);
Run(F.LooseBulk, "A", "B", 10, long.MaxValue, long.MaxValue-1, R.Washed);
Run(F.LooseBulk, "A", "B", 21, 20, null, R.InvalidInput);
Run(F.LooseBulk, " ", "B", 10, 20, null, R.InvalidInput);

static void Run(F? declared, string from, string to, long unload, long check, long? wash, R expected)
{
    var before = CargoFit.Check(F.LooseBulk, declared).Status;
    var rules = new[] { new Rule("A", "B", true), new Rule("B", "A", false) };
    var history = wash.HasValue ? new[] { wash.Value } : Array.Empty<long>();
    var after = BulkWashGate.Check(declared, from, to, unload, check, history, rules);
    Console.WriteLine($"{declared?.ToString() ?? "null"} '{from}' '{to}' {unload} {check} {wash?.ToString() ?? "-"} | {before} | {after}");
    if (after != expected) throw new Exception($"Expected {expected}");
}

var mixed = new long[] { 21, 11, 9 };
var rule = new Rule("A", "B", true);
if (BulkWashGate.Check(F.LooseBulk, "A", "B", 10, 20, mixed, new[] { rule }) != R.Washed ||
    mixed[0] != 21 || mixed[1] != 11 || mixed[2] != 9 ||
    BulkWashGate.Check(F.LooseBulk, "A", "B", 10, 20, mixed, new[] { rule, new Rule("A", "B", false) }) != R.InvalidInput ||
    BulkWashGate.Check(null, null, null, -1, -1, null, null) != R.Unknown ||
    BulkWashGate.Check(F.None, null, null, -1, -1, null, null) != R.Incompatible)
    throw new Exception("History, duplicate or precedence failure");
Console.WriteLine("PASS including mixed history, unchanged input, duplicate rule and declaration precedence");
