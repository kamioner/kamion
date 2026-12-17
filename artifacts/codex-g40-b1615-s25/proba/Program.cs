using System;
using System.Collections.Generic;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.PalletReturnBalance;

int passed = 0;
void Check(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
{
    if (!ok) throw new Exception($"Failed at line {line}");
    passed++;
}
// WORKING_VALUE
var initial = new Dictionary<string, int> { ["A"] = 1, ["B"] = 4 };
var routes = new[] {
    new[] { (1, "A", 2), (2, "A", -1), (2, "B", -4) },
    new[] { (1, "A", -3), (2, "A", 2) }
};
const Feature p = Feature.Pallets;
Result Move(params (int, string, int)[] moves) => Calculate(p, initial, moves);
foreach (Feature? declaration in new Feature?[] { null, Feature.None, p })
foreach (var route in routes)
{
    var result = Calculate(declaration, initial, route);
    Console.Write($"WORKING_VALUE {declaration?.ToString() ?? "null"} A=1 B=4 {string.Join(" ", route)} => {result.State}");
    if (declaration != p)
        Check(result.State == (declaration == null ? Status.Unknown : Status.Incompatible));
    else if (route == routes[0])
    {
        Check(result.State == Status.Complete && result.FinalCounts["A"] == 2 && result.FinalCounts["B"] == 0);
        Console.Write($" A={result.FinalCounts["A"]} B={result.FinalCounts["B"]}");
    }
    else
    {
        Check(result.State == Status.Shortage && result.MoveIndex == 0 && result.Missing == 2 && result.FinalCounts == null);
        Console.Write($" index={result.MoveIndex} missing={result.Missing}");
    }
    Console.WriteLine();
}
Check(Calculate(null, null, null).State == Status.Unknown);
Check(Calculate(Feature.None, null, null).State == Status.Incompatible);
Check(Calculate((Feature)8, null, null).State == Status.Unknown);
Check(Calculate(p, null, routes[0]).State == Status.InvalidInput);
Check(Calculate(p, initial, null).State == Status.InvalidInput);
Check(Calculate(p, new Dictionary<string, int> { ["A"] = -1 }, routes[0]).State == Status.InvalidInput);
Check(Move((1, null, 1)).State == Status.InvalidInput);
Check(Move((1, " ", 1)).State == Status.InvalidInput);
Check(Move((1, "A", 0)).State == Status.InvalidInput);
Check(Move((-1, "A", 1)).State == Status.InvalidInput);
Check(Move((2, "A", 1), (1, "A", 1)).State == Status.InvalidInput);
Check(Move((1, "A", int.MaxValue)).State == Status.Overflow);
Check(Move((1, "C", int.MinValue)).Missing == 2147483648L);
Check(Move((1, "C", int.MaxValue)).FinalCounts["C"] == int.MaxValue);
Check(Move((1, "B", -1), (1, "A", -2), (1, "A", 2)).MoveIndex == 1);
Check(Move((1, "A", 1), (1, "A", -2)).FinalCounts["A"] == 0);
Check(Move().FinalCounts["B"] == 4);
Check(initial["A"] == 1 && initial["B"] == 4 && initial.Count == 2);
Check(routes[0][0] == (1, "A", 2) && routes[1][0] == (1, "A", -3));
Console.WriteLine($"PASS {passed}");
