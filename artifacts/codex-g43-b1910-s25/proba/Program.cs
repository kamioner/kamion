using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE: issued A=1+1+1, returned A=1,a=1, empty/full A=1/2 or missing");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, f);
    Console.WriteLine($"CargoFit {f?.ToString() ?? "null"} => {fit.Status}");
}

var issued = new[] { ("A",1), ("A",1), ("A",1) };
var returned = new[] { ("a",1), ("A",1) };
var rates = new[] { ("A",1,2) };
var none = Array.Empty<(string,int,int)>();
var empty = Array.Empty<(string,int)>();
void Expect(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
foreach (var (feature, expected) in new (F?, CrateSwapSlip.Status)[] {
    (null, CrateSwapSlip.Status.Unknown), (F.None, CrateSwapSlip.Status.Incompatible),
    ((F)16, CrateSwapSlip.Status.Unknown) })
{
    var gate = CrateSwapSlip.Check(feature, null, null, null);
    Expect(gate.State == expected && gate.Lines.Count == 0, $"gate {feature} => {expected}");
}
var result = CrateSwapSlip.Check(F.Pallets, issued, returned, rates);
Expect(result.State == CrateSwapSlip.Status.Mismatch && result.Lines.Count == 2, "Mismatch");
var x = result.Lines[0];
var y = result.Lines[1];
Expect(x.TypeId == "A" && x.Required == 2 && x.Returned == 1 && x.Shortage == 1 && x.Surplus == 0, "A required 2 returned 1 short 1");
Expect(y.TypeId == "a" && y.Required == 0 && y.Returned == 1 && y.Surplus == 1 && y.Shortage == 0, "a required 0 returned 1 surplus 1");
Expect(returned[0].Item1 == "a", "input order");
void Check((string,int)[] full, (string,int)[] back, (string,int,int)[] ratio, CrateSwapSlip.Status expected)
{
    var r = CrateSwapSlip.Check(F.Pallets, full, back, ratio);
    Expect(r.State == expected && (expected == CrateSwapSlip.Status.Complete || r.Lines.Count == 0), expected.ToString());
}
Check(issued, returned, none, CrateSwapSlip.Status.MissingRatio);
Check(issued, new[]{("A",1),("A",1)}, rates, CrateSwapSlip.Status.Complete);
Check(null, empty, rates, CrateSwapSlip.Status.InvalidInput);
Check(issued, empty, new[]{("A",0,1)}, CrateSwapSlip.Status.InvalidInput);
Check(issued, empty, new[]{("A",1,0)}, CrateSwapSlip.Status.InvalidInput);
Check(issued, empty, new[]{("A",1,2),("A",1,2)}, CrateSwapSlip.Status.InvalidInput);
Check(issued, new[]{(" ",1)}, rates, CrateSwapSlip.Status.InvalidInput);
Check(new[]{("A",-1)}, empty, rates, CrateSwapSlip.Status.InvalidInput);
const int m = int.MaxValue;
var max = new[]{("A",m)};
var over = new[]{("A",m),("A",1)};
Check(max,max,new[]{("A",m,m)}, CrateSwapSlip.Status.Complete);
Check(over,empty,rates,CrateSwapSlip.Status.Overflow);
Check(issued,over,rates,CrateSwapSlip.Status.Overflow);
Check(max,empty,new[]{("A",2,1)},CrateSwapSlip.Status.Overflow);
