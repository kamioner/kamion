using System;
using System.Linq;
using static Game.Gameplay.SeedlingRackPick;
using static Game.Gameplay.CargoFit;

// WORKING_VALUE. Separate oracle for small inventories, no NUnit execution.
int assertions = 0, scenarios = 0;
void Require(bool ok)
{
    if (!ok) throw new Exception($"Failed assertion {assertions + 1}");
    assertions++;
}

void Verify(int trays, params Rack[] racks)
{
    scenarios++;
    var copy = racks.ToArray();
    var options = Enumerable.Range(0, 1 << racks.Length)
        .Select(mask => racks.Where((r,i) => (mask & (1 << i)) != 0).ToArray())
        .Where(set => set.All(r => r.Available))
        .Select(set => new { Sum = set.Sum(r => (long)r.Capacity),
            Ids = set.Select(r => r.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray() })
        .Where(x => x.Sum >= trays)
        .OrderBy(x => x.Ids.Length).ThenBy(x => x.Sum)
        .ThenBy(x => string.Join("|", x.Ids), StringComparer.Ordinal);
    // All fixture IDs are single characters.
    var expected = options.FirstOrDefault();
    foreach (var feature in new[] { Feature.Pallets, Feature.Pallets | Feature.Refrigeration, Feature.Pallets })
    {
        var pick = Pick(feature, trays, racks);
        Require(pick.Verdict == Verdict.Compatible);
        Require(pick.Operation.Status == (expected == null ? Outcome.Infeasible : Outcome.Selected));
        Require(pick.Operation.RackIds.SequenceEqual(expected?.Ids ?? Array.Empty<string>()));
        Require(pick.Operation.EmptySlots == (expected == null ? 0 : expected.Sum - trays));
        Require(racks.SequenceEqual(copy));
    }
}

var sample = new[] { new Rack("Z", 8), new Rack("B", 4), new Rack("A", 6), new Rack("X", 10, false) };
Verify(10, sample);
var result = Pick(Feature.Pallets, 10, sample).Operation;
Console.WriteLine($"10 trays: largest + smallest = {8+4-10} empty, pick {string.Join(",",result.RackIds)} = {result.EmptySlots} empty");
Verify(5, new Rack("A",3), new Rack("B",2), new Rack("C",7));
Verify(10, new Rack("a",4), new Rack("A",6), new Rack("Z",4));
Verify(0);
Verify(8, new Rack("A",4), new Rack("B",8,false));
Verify(int.MaxValue, new Rack("A",int.MaxValue-1), new Rack("B",2));
for (int code = 0; code < 1024; code++)
{
    int bits = code;
    var racks = "ZaABb".Select(id => {
        int value = bits & 3;
        bits >>= 2;
        return new Rack(id.ToString(), Math.Max(1,value), value != 0);
    }).ToArray();
    for (int n = 0; n <= 16; n++) Verify(n, racks);
}
foreach (var bad in new Rack[][] { null, new[] {new Rack("A",0)}, new[] {new Rack("A",-1)},
    new[] {new Rack("A",1), new Rack("A",2,false)}, new[] {new Rack(null,1)},
    new[] {new Rack("",1)}, new[] {new Rack(" ",1)} })
    Require(Pick(Feature.Pallets,0,bad).Operation.Status == Outcome.InvalidData);
Require(Pick(Feature.Pallets,-1,Array.Empty<Rack>()).Operation.Status == Outcome.InvalidData);
foreach (int? flag in new int?[] { null, 8, 0, 2 })
{
    var gate = Pick((Feature?)flag,-1,null);
    Require(gate.Verdict == (flag == 0 || flag == 2 ? Verdict.Incompatible : Verdict.Unknown));
    Require(gate.Operation == null);
}
Console.WriteLine($"PASS scenarios={scenarios} assertions={assertions}");
