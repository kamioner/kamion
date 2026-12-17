using System;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CrateReturnWindow;

static void Require(bool ok)
{
    if (!ok) throw new Exception("B1908 assertion failed");
}

Console.WriteLine("WORKING_VALUE: arrival=10 setup=2 count=4 limit=4 seconds/unit=2 grosze=150");
var pauses = new Interval[] { new(14,20), new(12,16) };
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
foreach (int close in new[] { 30, 29 })
{
    var hours = new Interval[] { new(15,close), new(5,15) };
    var r = Find(declared,10,4,4,2,2,150,hours,pauses);
    Console.WriteLine($"{declared?.ToString() ?? "null"} [15,{close}),[5,15) breaks [14,20),[12,16) => {r.Status} start={r.Start} wait={r.WaitSeconds} end={r.End} gr={r.AmountGrosze}");
    Require(r.Status == (declared == null ? Outcome.Unknown : declared == F.None ?
        Outcome.Incompatible : close == 30 ? Outcome.Scheduled : Outcome.NoSlot));
    if (r.Status == Outcome.Scheduled)
        Require(r.Start == 20 && r.WaitSeconds == 10 && r.End == 30 && r.AmountGrosze == 150);
    else Require(r.Start == null && r.End == null && r.WaitSeconds == null && r.AmountGrosze == null);
    Require(hours[0].Start == 15 && pauses[0].Start == 14);
}

var empty = Array.Empty<Interval>();
var joined = new Interval[] { new(15,20), new(5,15) };
Require(Find(F.Pallets,10,4,4,2,2,0,joined,empty).End == 20);
Require(Find(F.Pallets,10,4,3,2,2,0,joined,empty).Status == Outcome.Invalid);
Require(Find(F.Pallets,10,4,4,2,long.MaxValue,0,joined,empty).Status == Outcome.Overflow);
Require(Find(F.Pallets,10,4,4,long.MaxValue,1,0,joined,empty).Status == Outcome.Overflow);
Require(Find(F.Pallets,10,4,4,2,2,0,joined,new Interval[]{new(9,9)}).Status == Outcome.Invalid);
Require(Find(F.Pallets,long.MaxValue-1,1,1,0,2,0,new Interval[]{new(0,long.MaxValue)},empty).Status == Outcome.NoSlot);

// Compare against a per-second search over small random schedules.
var rng = new Random(1908);
Interval[] Sample()
{
    var items = new Interval[rng.Next(6)];
    for (int i=0; i<items.Length; i++)
    {
        int start = rng.Next(24);
        items[i] = new Interval(start,rng.Next(start+1,25));
    }
    return items;
}
for (int n=0; n<10000; n++)
{
    var hours = Sample();
    var breaks = Sample();
    int arrival = rng.Next(25), duration = rng.Next(1,10);
    int? expected = null;
    for (int s=arrival; s+duration<=24; s++)
    {
        int t=s;
        while (t<s+duration && Array.Exists(hours,x=>x.Start<=t && t<x.End)
            && !Array.Exists(breaks,x=>x.Start<=t && t<x.End)) t++;
        if (t==s+duration) { expected=s; break; }
    }
    var r = Find(F.Pallets,arrival,1,1,0,duration,0,hours,breaks);
    Require(r.Start == expected && r.End == expected+duration && r.WaitSeconds == expected-arrival);
}
Console.WriteLine("PASS: scenarios, limits, overflow, per-second reference (WORKING_VALUE 10000, seed 1908)");
