using System;
using static Game.Gameplay.ChillCompartmentMatch;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE A=(20,5kg) B=(60,5kg) lots=(5kg,[20,60]),(5kg,[20,20])");
foreach (F? declared in new F?[] { null, F.None, F.Refrigeration })
    Console.WriteLine($"{declared?.ToString() ?? "null"} => {CargoFit.Check(F.Refrigeration, declared).Status}");

var a = new Compartment(20, 5);
var b = new Compartment(60, 5);
var lots = new[] { new Lot(5, 20, 60), new Lot(5, 20, 20) };
void Check(Result r, Status expected, long nodes, string assignment = "")
{
    var actual = string.Join(",", r.Assignment);
    Console.WriteLine($"{r.Outcome} nodes={r.NodesVisited} [{actual}]");
    if (r.Outcome != expected || r.NodesVisited != nodes || actual != assignment)
        throw new Exception($"Expected {expected} {nodes} {assignment}");
}
const F cold = F.Refrigeration;
Check(Match(null,a,b,lots,4), Status.Unknown,0);
Check(Match(F.None,a,b,lots,4), Status.Incompatible,0);
Check(Match(cold,a,b,lots,4), Status.Matched,4,"B,A");
Check(Match(cold,a,b,lots,3), Status.LimitReached,3);
Check(Match(cold,a,b,lots,0), Status.LimitReached,0);
Check(Match(cold,a,b,new[]{lots[1],lots[1]},2), Status.NoSolution,2);
Check(Match(cold,a,b,null,4), Status.InvalidInput,0);
Check(Match(cold,a,b,lots,-1), Status.InvalidInput,0);
Check(Match(cold,a,b,new[]{new Lot(0,20,20)},4), Status.InvalidInput,0);
Check(Match(cold,a,b,new[]{new Lot(1,21,20)},4), Status.InvalidInput,0);
Check(Match(cold,a,b,new[]{new Lot(6,20,60)},4), Status.NoSolution,1);
var huge = new Compartment(0,int.MaxValue);
var max = new Lot(int.MaxValue,int.MinValue,int.MaxValue);
Check(Match(cold,huge,huge,new[]{max,max},long.MaxValue), Status.Matched,3,"A,B");
Check(Match(cold,huge,huge,new[]{max,max,max},5), Status.NoSolution,5);
Check(Match((F)8,a,b,null,-1), Status.Unknown,0);
Check(Match(cold,new Compartment(20,-1),b,lots,4), Status.InvalidInput,0);
if (lots[0].MaxTenthsC != 60 || lots[1].MaxTenthsC != 20) throw new Exception("Manifest changed");
Console.WriteLine("PASS");
