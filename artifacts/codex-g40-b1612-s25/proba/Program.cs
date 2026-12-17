using System;
using Game.Gameplay;
using static Game.Gameplay.PalletDropConflicts;

int count = 0;
void Verify(bool ok)
{
    if (!ok) throw new Exception($"Failed assertion {count + 1}");
    count++;
}

Console.WriteLine("WORKING_VALUE mm floor=20x20 A=(0,0,10,10) B=(9,10,10,10)");
foreach (var stops in new[] { (2,1), (1,1), (1,2) })
foreach (var declaration in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
{
    var a = new Pallet("A", 0, 0, 10, 10, stops.Item1);
    var b = new Pallet("B", 9, 10, 10, 10, stops.Item2);
    var result = Check(declaration, 20, 20, new[] { a, b });
    var expected = declaration == null ? Status.Unknown :
        declaration == CargoFit.Feature.None ? Status.Incompatible : Status.Compatible;
    Verify(result.State == expected);
    bool blocked = expected == Status.Compatible && stops.Item1 > stops.Item2;
    Verify(result.Groups.Count == (blocked ? 1 : 0));
    if (blocked)
    {
        var group = result.Groups[0];
        Verify(group.Stop == 1 && group.Pairs.Count == 1 && group.Pairs[0] == ("A", "B"));
    }
    var fit = CargoFit.Check(CargoFit.Feature.Pallets, declaration);
    Console.Write($"A,B stops={stops} declared={declaration?.ToString() ?? "null"} base={fit.Status} after={result.State}");
    foreach (var g in result.Groups)
        Console.Write($" stop={g.Stop} pairs={string.Join(",", g.Pairs)}");
    Console.WriteLine($" groups={result.Groups.Count}");
}

const CargoFit.Feature feature = CargoFit.Feature.Pallets;
Verify(Check(null, 0, 0, null).State == Status.Unknown);
Verify(Check(CargoFit.Feature.None, 0, 0, null).State == Status.Incompatible);
Verify(Check(feature, 1, 1, null).State == Status.InvalidInput);
Verify(Check(feature, 0, 1, Array.Empty<Pallet>()).State == Status.InvalidInput);
Verify(Check(feature, 1, 1, Array.Empty<Pallet>()).State == Status.Compatible);

var front = new Pallet("A", 0, 0, 1, 1, 3);
var middle = new Pallet("a", 0, 1, 1, 1, 2);
var rear = new Pallet("C", 0, 2, 1, 1, 1);
var adjacent = new Pallet("D", 1, 0, 1, 1, 4);
var input = new[] { middle, front, rear, adjacent };
var groups = Check(feature, 2, 3, input).Groups;
Verify(groups.Count == 2 && groups[0].Stop == 1 && groups[1].Stop == 2);
Verify(groups[0].Pairs.Count == 2 && groups[0].Pairs[0] == ("a", "C") &&
    groups[0].Pairs[1] == ("A", "C"));
Verify(groups[1].Pairs.Count == 1 && groups[1].Pairs[0] == ("A", "a"));
Verify(input[0].Equals(middle) && input[1].Equals(front) &&
    input[2].Equals(rear) && input[3].Equals(adjacent));

foreach (var bad in new[]
{
    new Pallet("A", 1, 0, 1, 1, 1), new Pallet(" ", 1, 0, 1, 1, 1),
    new Pallet("X", 0, 0, 1, 1, 1), new Pallet("X", 1, 0, 1, 1, 0),
    new Pallet("X", -1, 0, 1, 1, 1), new Pallet("X", 1, 0, 0, 1, 1),
    new Pallet("X", int.MaxValue, 0, 1, 1, 1),
    new Pallet("X", 1, int.MaxValue, 1, 1, 1)
})
{
    var invalid = Check(feature, int.MaxValue, int.MaxValue, new[] { front, middle, bad });
    Verify(invalid.State == Status.InvalidInput && invalid.Groups.Count == 0);
}
Console.WriteLine($"PASS {count} assertions");
