using System;
using Game.Gameplay;
using static Game.Gameplay.CrateDepositLots;
using static Game.Gameplay.CargoFit.Feature;

void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("OK " + name);
}

Console.WriteLine("WORKING_VALUE");
var lots = new[] { new Lot("B","F","K",20,5,150), new Lot("A","F","K",10,3,100) };
foreach (int n in new[] {5,10})
{
    var r = Calculate(Pallets,"F","K",30,n,lots);
    long baseline = Math.Min(n,8)*150;
    Check(r.Status == CargoFit.Verdict.Compatible && r.TotalGrosze == (n==5 ? 600 : 1050)
        && r.Lines.Count==2 && r.Lines[0].Grosze==300 && r.Lines[0].Remaining==0
        && r.Lines[1].Remaining==(n==5 ? 3 : 0) && r.Uncovered==Math.Max(0,n-8)
        && lots[0].Id=="B" && lots[0].OpenUnits==5,
        $"{n} szt. {baseline} -> {r.TotalGrosze} gr, reszta B {r.Lines[1].Remaining}, ponad saldo {r.Uncovered}");
}
Check(Calculate(null,"F","K",30,5,null).Status==CargoFit.Verdict.Unknown,"null Unknown");
Check(Calculate(None,"F","K",30,5,null).Status==CargoFit.Verdict.Incompatible,"None Incompatible");
var scoped = new[] { new Lot("a","F","K",30,1,7), new Lot("Z","F","K",30,1,5),
    new Lot("x","f","K",0,1,1), new Lot("y","F","k",0,1,1), new Lot("z","F","K",31,1,1) };
var tie = Calculate(Pallets,"F","K",30,1,scoped);
Check(tie.Lines.Count==2 && tie.TotalGrosze==5 && tie.Lines[1].Remaining==1,"Ordinal, czas, firma, typ");
void Reject<T>(params Lot[] input) where T:Exception
{
    try { Calculate(Pallets,"F","K",30,2,input); }
    catch (T) { Console.WriteLine("OK "+typeof(T).Name); return; }
    throw new Exception("accepted invalid input");
}
Reject<ArgumentException>(lots[0],lots[0]);
Reject<ArgumentException>(new Lot("A","F","K",0,1,-1));
Reject<OverflowException>(new Lot("A","F","K",0,2,long.MaxValue));
Reject<OverflowException>(new Lot("A","F","K",0,1,long.MaxValue),lots[0]);
