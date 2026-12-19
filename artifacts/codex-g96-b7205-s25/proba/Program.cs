using System;
using Game.Gameplay;
using Stock = Game.Gameplay.VeloPartsChains.Stock;
using static Game.Gameplay.VeloPartsChains;

int checks = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failure at {checks + 1}");
    checks++;
}
void Invalid<T>(Action run) where T : Exception
{
    try { run(); }
    catch (Exception e) { Check(e.GetType() == typeof(T)); return; }
    throw new Exception("Expected " + typeof(T));
}
const CargoFit.Feature p = CargoFit.Feature.Pallets;
// WORKING_VALUE
foreach (var (a,b,c,n) in new[] {(20,10,8,3),(20,10,2,2),(9,9,5,0),(19,19,5,2),(10,0,0,0),(10,0,1,1)})
{
    Stock[] r = {new("z","X",a),new("a","X",b),new("b","x",100)};
    Stock[] l = {new("c","X",c),new("d","x",100)};
    var v = Calculate(p,"X",11,r,l);
    Console.WriteLine($"{a}+{b}, clips={c}, kits={v.Kits}");
    Check(v.Status == CargoFit.Verdict.Compatible);
    Check(v.Kits == n);
    Check(v == Calculate(p,"X",11,r,l));
    Check(r[0].Id == "z");
    Check(l[0].Count == c);
}
var e = Array.Empty<Stock>();
Stock[] max = {new("A","X",int.MaxValue),new("a","X",int.MaxValue)};
Check(Calculate(p,"X",2,e,e).Kits == 0);
Check(Calculate(p,"X",2,max,max).Kits == 4294967294L);
var u = Calculate(null,null,0,null,null);
var i = Calculate(CargoFit.Feature.None,null,0,null,null);
Check(u.Status == CargoFit.Verdict.Unknown);
Check(u.Kits == null);
Check(i.Status == CargoFit.Verdict.Incompatible);
Check(i.Kits == null);
Stock[] d = {new("a","X",1),new("a","Y",2)};
Invalid<ArgumentNullException>(()=>Calculate(p,"X",2,null,e));
Invalid<ArgumentNullException>(()=>Calculate(p,"X",2,e,null));
Invalid<ArgumentException>(()=>Calculate(p," ",2,e,e));
Invalid<ArgumentOutOfRangeException>(()=>Calculate(p,"X",1,e,e));
Invalid<ArgumentException>(()=>Calculate(p,"X",2,d,e));
Invalid<ArgumentException>(()=>Calculate(p,"X",2,e,d));
Invalid<ArgumentException>(()=>Calculate(p,"X",2,new Stock[1],e));
Invalid<ArgumentException>(()=>Calculate(p,"X",2,e,new[]{new Stock("a"," X",0)}));
Invalid<ArgumentOutOfRangeException>(()=>Calculate(p,"X",2,new[]{new Stock("a","Y",-1)},e));
Invalid<ArgumentOutOfRangeException>(()=>Calculate(p,"X",2,e,new[]{new Stock("a","X",-1)}));
Console.WriteLine($"PASS {checks} assertions");
