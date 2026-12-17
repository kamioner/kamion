using System;
using System.Linq;
using static Game.Gameplay.ChillBandIntersection;
using F = Game.Gameplay.CargoFit.Feature;

static void Verify(F? declared, Batch[] batches, Status expected, (int, int)? band = null,
    string lower = "", string upper = "")
{
    var copy = batches?.ToArray();
    var r = Check(declared, batches);
    var lo = string.Join(",", r.HighestMinIds);
    var hi = string.Join(",", r.LowestMaxIds);
    var input = batches == null ? "null" : string.Join(" ", batches.Select(b => $"{b.Id}[{b.MinTenths},{b.MaxTenths}]"));
    Console.WriteLine($"{declared?.ToString() ?? "null"} {input} {r.State} band={r.CommonBand} lower={lo} upper={hi}");
    if (r.State != expected || r.CommonBand != band || lo != lower || hi != upper ||
        (copy != null && !copy.SequenceEqual(batches))) throw new Exception(input);
}

// WORKING_VALUE, temperatury w 0,1 °C
const F cold = F.Refrigeration;
foreach (F? declared in new F?[] { null, F.None, cold })
foreach (var (min, max) in new[] { (20, 40), (21, 40), (40, 21) })
{
    var expected = declared == null ? Status.Unknown : declared == F.None ? Status.Incompatible :
        min > max ? Status.InvalidInput : min > 20 ? Status.Conflict : Status.Compatible;
    Verify(declared, new Batch[] { new("A",-10,20), new("B",min,max) }, expected,
        expected == Status.Compatible ? (20,20) : null,
        expected == Status.Conflict ? "B" : "", expected == Status.Conflict ? "A" : "");
}
Batch[] ties = { new("z",21,30), new("d",0,10), new("A",21,40), new("C",-5,10), new("x",0,30) };
Verify(cold, ties, Status.Conflict, null, "A,z", "C,d");
Verify(cold, ties.Reverse().ToArray(), Status.Conflict, null, "A,z", "C,d");
Verify(cold | F.Pallets, new Batch[] { new("a",int.MinValue,int.MaxValue), new("b",-50,-1) }, Status.Compatible, (-50,-1));
Verify(cold, new Batch[] { new("a",int.MinValue,int.MinValue), new("b",int.MaxValue,int.MaxValue) }, Status.Conflict, null, "b","a");
Verify(cold, null, Status.InvalidInput);
Verify(cold, Array.Empty<Batch>(), Status.InvalidInput);
Verify(cold, new Batch[] { new(" ",0,1) }, Status.InvalidInput);
Verify(cold, new Batch[] { new("a",0,1), new("a",2,3) }, Status.InvalidInput);
Verify((F)128, null, Status.Unknown);
Console.WriteLine("PASS");
