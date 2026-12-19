using System;
using System.Collections.Generic;
using System.Linq;
using static Game.Gameplay.BowlingLanePairs;
using static Game.Gameplay.CargoFit;
int n = 0;
void Check(bool ok) { if (!ok) throw new Exception($"Failure {n+1}"); n++; }
void Reject<T>(Action action) where T:Exception {
    try { action(); } catch(Exception e) { Check(e.GetType()==typeof(T)); return; }
    throw new Exception(typeof(T).Name);
}
Part[] Recipe() => new[]{new Part("tor",0,1),new Part("Sterownik",1,0),new Part("uchwyt",1,2)};
var parts = Recipe();
void Case(long lanes,long controllers,long mounts,long pairs,string ids,bool missing=false) {
    var stock = new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase) {
        ["tor"]=lanes,[missing?"sterownik":"Sterownik"]=controllers,["uchwyt"]=mounts };
    var copy=stock.ToArray();
    for(int i=0;i<2;i++){
        var r=Calculate(Feature.Pallets|Feature.Refrigeration,parts,stock);
        Check(r.Status==Verdict.Compatible);
        Check(r.Operation.FullPairs==pairs);
        Check(string.Join(",",r.Operation.LimitingIds)==ids);
        Check(parts.SequenceEqual(Recipe()));
        Check(stock.SequenceEqual(copy));
    }
    Console.WriteLine($"{lanes}/{(missing?0:controllers)}/{mounts} -> {pairs} [{ids}] x2");
}
Case(5,4,20,2,"tor");
Case(6,3,15,0,"Sterownik",true);
Case(10,5,14,2,"uchwyt");
Case(5,2,10,2,"Sterownik,tor,uchwyt");
Case(0,0,0,0,"Sterownik,tor,uchwyt");
foreach(var f in new Feature?[]{null,(Feature)9,Feature.None}){
    var r=Calculate(f,null,null);
    Check(r.Status==(f==Feature.None?Verdict.Incompatible:Verdict.Unknown));
    Check(r.Operation==null);
}
var s=new Dictionary<string,long>{{"a",long.MaxValue}};
void Run(params Part[] p)=>Calculate(Feature.Pallets,p,s);
var max=Calculate(Feature.Pallets,new[]{new Part("a",1,0)},s).Operation;
Check(max.FullPairs==long.MaxValue);
Check(max.LimitingIds.SequenceEqual(new[]{"a"}));
Reject<ArgumentNullException>(()=>Run(null));
Reject<ArgumentNullException>(()=>Calculate(Feature.Pallets,parts,null));
Reject<ArgumentException>(()=>Run());
Reject<ArgumentException>(()=>Run(new Part(" ",1,0)));
Reject<ArgumentException>(()=>Run(new Part("a",1,0),new Part("a",0,1)));
Reject<ArgumentOutOfRangeException>(()=>Run(new Part("a",0,0)));
Reject<ArgumentOutOfRangeException>(()=>Run(new Part("a",-1,1)));
Reject<ArgumentOutOfRangeException>(()=>Run(new Part("a",3,-1)));
Reject<OverflowException>(()=>Run(new Part("a",0,long.MaxValue)));
Reject<OverflowException>(()=>Run(new Part("a",long.MaxValue,1)));
s["tor"]=-1;
Reject<ArgumentOutOfRangeException>(()=>Run(parts));
Console.WriteLine($"PASS {n} assertions");
