using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE mm floor=100x200 (id,x,y,w,d)");
var inputs = new[] { ("A",-3,-7,40,60), ("B",60,140,40,60), ("C",60,140,60,40), ("D",80,190,40,60) };
foreach (var row in inputs) Console.WriteLine(row);
foreach (var f in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var status = Check(Feature.Pallets, f).Status;
    Console.WriteLine($"{f?.ToString() ?? "null"} before={status}");
}

var rows = Array.ConvertAll(inputs, v => new PalletFloorBounds.Placement(v.Item1,v.Item2,v.Item3,v.Item4,v.Item5));
var expected = new[] { (3L,0L,7L,0L), (0L,0L,0L,0L), (0L,20L,0L,0L), (0L,20L,0L,50L) };
foreach (var (f, verdict) in new (Feature?, Verdict)[] {
    (null,Verdict.Unknown), (Feature.None,Verdict.Incompatible), (Feature.Pallets,Verdict.Compatible) })
{
    var (status, map) = PalletFloorBounds.Check(f,100,200,rows);
    Console.WriteLine($"after={status} count={map.Count} (left,right,rear,front)");
    if (status != verdict || map.Count != (verdict == Verdict.Compatible ? rows.Length : 0)) throw new Exception();
    for (int i=0; i<map.Count; i++)
    {
        string id = inputs[i].Item1;
        Console.WriteLine($"{id} {map[id]}");
        if (map[id] != expected[i]) throw new Exception(id);
    }
}
