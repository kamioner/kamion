using System;
using Game.Gameplay;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

static GateWaypoint[] Sample(params Gate[] gates)
{
    var directory = new CompanyDirectory(CompanyDirectory.Schema, gates);
    return Array.ConvertAll(gates, g =>
    {
        if (!GateWaypoint.TryCreate(directory, g.RegionId, g.CompanyId, g.GateId, out var point))
            throw new Exception("Missing sample");
        return point;
    });
}

Console.WriteLine("WORKING_VALUE (East, North, Height) m");
var before = Sample(new Gate("r","c","A","",10,20,7), new Gate("r","c","B","",1,2,3), new Gate("r","c","C","",0,0,0));
var after = Sample(new Gate("r","c","c","",0,0,0), new Gate("r","c","B","",1,2,5), new Gate("r","c","A","",7,24,6));
foreach (var list in new[]{before,after})
{
    Console.WriteLine(list == before ? "before" : "after");
    foreach (var w in list)
        Console.WriteLine($"{w.RegionId}/{w.CompanyId}/{w.GateId} {w.GlobalPosition}");
}
