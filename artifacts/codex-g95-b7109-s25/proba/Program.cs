using Game.Gameplay;
using static Game.Gameplay.KilnTileDoor;
using D = Game.Gameplay.KilnTileDoor.Dimensions;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using O = Game.Gameplay.KilnTileDoor.Orientation;

int count = 0;
void Verify(bool ok) {
    if (!ok) throw new Exception($"Failure #{count+1}");
    count++;
}
void Reject<T>(Action action) where T:Exception {
    try { action(); }
    catch (T e) when (e.GetType()==typeof(T)) { Verify(true); return; }
    throw new Exception(typeof(T).Name);
}
// WORKING_VALUE
const F p = F.Pallets;
D box = new("box",800,600,900), a = new("a",800,600,900), b = new("b",600,800,900), w = new("A",800,800,900);
D[] route = {w,a};
var first = Check(p|F.LooseBulk,box,route);
Verify(first.Status==V.Compatible);
Verify(first.Allowed==O.Original);
Verify(first==Check(p|F.LooseBulk,box,route));
Verify(route[0].Equals(w));
Verify(route[1].Equals(a));
void Fit(O expected, params D[] doors) {
    var result = Check(p,box,doors);
    Console.WriteLine(string.Join(",",doors.Select(d=>d.Id))+" => "+result);
    Verify(result.Allowed==expected);
}
Fit(O.Original|O.Rotated90,w);
Fit(O.Original,a);
Fit(O.Rotated90,b);
Fit(O.None,a,b);
Fit(O.None,b,a);
Fit(O.None,new D("h",900,900,899));
Fit(O.None,new D("x",799,600,900));
Fit(O.None,new D("y",800,599,900));
const int m = int.MaxValue;
Verify(Check(p,new D("max",m,1,m),new[]{new D("min",1,m,m)}).Allowed==O.Rotated90);
foreach (F? f in new F?[]{null,(F)m,F.None}) {
    var r = Check(f,default,null);
    Verify(r.Status==(f==F.None ? V.Incompatible : V.Unknown));
    Verify(r.Allowed==null);
}
Reject<ArgumentNullException>(()=>Check(p,box,null));
Reject<ArgumentException>(()=>Check(p,box,Array.Empty<D>()));
Reject<ArgumentException>(()=>Check(p,box,new[]{a,b,new D("a",1,1,1)}));
Reject<ArgumentException>(()=>Check(p,default,new[]{a}));
foreach (string id in new[]{" "," a"}) Reject<ArgumentException>(()=>Check(p,box,new[]{new D(id,1,1,1)}));
Reject<ArgumentOutOfRangeException>(()=>Check(p,new D("x",0,1,1),route));
Reject<ArgumentOutOfRangeException>(()=>Check(p,box,new[]{new D("y",1,int.MinValue,1)}));
Reject<ArgumentOutOfRangeException>(()=>Check(p,box,new[]{a,b,new D("h",1,1,0)}));
Console.WriteLine($"PASS {count} assertions");
