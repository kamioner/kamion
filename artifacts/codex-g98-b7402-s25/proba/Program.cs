using System;
using System.Linq;
using System.Collections.Generic;
using static Game.Gameplay.BookRelaySerials;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

// WORKING_VALUE. Compile the fixture but run only this independent oracle.
int count = 0;
void Verify(bool ok)
{
    if (!ok) throw new Exception($"Failed assertion {count + 1}");
    count++;
}
void Invalid(Action action)
{
    try { action(); }
    catch (ArgumentException) { Verify(true); return; }
    throw new Exception("Invalid input accepted");
}
var titles = new[] { ("a", new Interval(2,8)), ("Z", new Interval(3,3)) };
var empty = Array.Empty<(string,int)>();
foreach (var f in new F?[] { null, (F)8, F.None, F.Refrigeration })
{
    var blocked = Check(f, null, null);
    Verify(blocked.Verdict == (f == null || f == (F)8 ? V.Unknown : V.Incompatible));
    Verify(blocked.Data == null);
}
Invalid(() => Check(F.Pallets,null,empty));
Invalid(() => Check(F.Pallets,titles,null));
Invalid(() => Check(F.Pallets,Array.Empty<(string,Interval)>(),empty));
Invalid(() => Check(F.Pallets,new[]{ titles[0], titles[0] },empty));
foreach (var (id,l,h) in new[]{ (null,1,2), (" ",1,2), (" a",1,2), ("a",0,2), ("a",3,2) })
    Invalid(() => Check(F.Pallets,new[]{ (id,new Interval(l,h)) },empty));
foreach (var scan in new[]{ (null,3), ("A",3), ("a",1), ("a",9) })
    Invalid(() => Check(F.Pallets,titles,new[]{scan}));
var wide = Check(F.Pallets,new[]{ ("A",new Interval(1,int.MaxValue)) },new[]{ ("A",int.MaxValue), ("A",1) });
Verify(wide.Data.Titles.Single().Gaps.Single().Equals(new Interval(2,int.MaxValue-1)));
var events = new[]{ ("a",6), ("Z",3), ("a",3), ("a",6), ("Z",3), ("a",6) };
var original = events.ToArray();
for (int run = 0; run < 2; run++)
{
    var r = Check(F.Pallets | F.Refrigeration,titles,events);
    Verify(r.Verdict == V.Compatible);
    Verify(r.Data.Titles.Select(x=>x.TitleId).SequenceEqual(new[]{"Z","a"}));
    Verify(!r.Data.Titles[0].Gaps.Any());
    Verify(r.Data.Titles[1].Gaps.SequenceEqual(new[]{new Interval(2,2),new Interval(4,5),new Interval(7,8)}));
    Verify(r.Data.Duplicates.SequenceEqual(original.Skip(3)));
    Verify(events.SequenceEqual(original) && titles[0].Item1 == "a");
}
Console.WriteLine($"PASS manifest, cargo, validation, limits, repeatability: {count}");
for (int mask = 0; mask < 256; mask++)
{
    var scans = Enumerable.Range(2,7).Where(n => (mask & (1 << (n-2))) != 0).Select(n=>("a",n)).ToList();
    if ((mask & 128) != 0) scans.Add(("Z",3));
    var data = Check(F.Pallets,titles,scans).Data;
    Verify(!data.Duplicates.Any());
    foreach (var (id,range) in titles)
    {
        var gaps = data.Titles.Single(t=>t.TitleId==id).Gaps;
        var missing = Enumerable.Range(range.First,range.Last-range.First+1).Where(n=>!scans.Contains((id,n)));
        Verify(gaps.SelectMany(g=>Enumerable.Range(g.First,g.Last-g.First+1)).SequenceEqual(missing));
        Verify(gaps.Zip(gaps.Skip(1),(x,y)=>x.Last+1<y.First).All(b=>b));
    }
}
Console.WriteLine($"PASS 256 scan subsets. Total assertions: {count}");
