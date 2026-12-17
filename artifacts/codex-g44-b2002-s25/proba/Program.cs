using V = Game.Gameplay.ReceiptLotVariance;
using Line = Game.Gameplay.ReceiptLotVariance.Line;
using F = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using System;
using System.Linq;
using Game.Gameplay;

var spec = new[] { ("P","A",3), ("P","A",5), ("P","B",2) };
var receipt = new[] { ("P","B",4), ("P","A",2), ("P","B",4) };
Console.WriteLine($"WORKING_VALUE spec {string.Join(", ",spec)} receipt {string.Join(", ",receipt)}");
var fit = CargoFit.Check(CargoFit.Feature.Pallets, CargoFit.Feature.Pallets);
int before = spec.Sum(x => x.Item3), after = receipt.Sum(x => x.Item3);
Check(fit.Status == CargoFit.Verdict.Compatible && before == 10 && after == 10);
Console.WriteLine($"Baseline {fit.Status} {before}/{after} delta {after-before}");

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}


Line[] Lines((string p,string lot,int n)[] rows) =>
    rows.Select(x => new Line(x.p,x.lot,x.n)).ToArray();
var s = Lines(spec);
var r = Lines(receipt);
var result = V.Compare(F.Pallets,s,r);
Check(result.Status == Verdict.Compatible);
Check(result.Shortages.Single().Equals(new Line("P","A",6)));
Check(result.Surpluses.Single().Equals(new Line("P","B",6)));
Check(s.SequenceEqual(Lines(spec)) && r.SequenceEqual(Lines(receipt)));
Console.WriteLine($"Pallets {result.Status} P/A shortage {result.Shortages.Single().Cartons}, P/B surplus {result.Surpluses.Single().Cartons}");
foreach (var (flag, expected) in new (F?, Verdict)[] {
    (null,Verdict.Unknown), (F.None,Verdict.Incompatible), ((F)8,Verdict.Unknown) })
{
    var blocked = V.Compare(flag,null,null);
    Check(blocked.Status == expected && !blocked.Shortages.Any() && !blocked.Surpluses.Any());
    Console.WriteLine($"{flag?.ToString() ?? "null"} {blocked.Status}");
}
var sorted = new[] { new Line("P","A",1), new Line("P","a",2), new Line("p","A",3) };
var empty = Array.Empty<Line>();
Check(V.Compare(F.Pallets, sorted.Reverse().ToArray(),empty).Shortages.SequenceEqual(sorted));
Check(V.Compare(F.Pallets, empty,sorted.Reverse().ToArray()).Surpluses.SequenceEqual(sorted));
var match = V.Compare(F.Pallets,s,new[] { new Line("P","A",8), new Line("P","B",2) });
Check(!match.Shortages.Any() && !match.Surpluses.Any());
void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
Throws<ArgumentNullException>(() => V.Compare(F.Pallets,null,r));
Throws<ArgumentException>(() => V.Compare(F.Pallets,new[] { default(Line) },r));
Throws<ArgumentException>(() => V.Compare(F.Pallets,s,new[] { new Line("P"," ",1) }));
foreach (int n in new[] {0,-1})
    Throws<ArgumentOutOfRangeException>(() => V.Compare(F.Pallets,s,new[] { new Line("P","A",n) }));
var overflow = new[] { new Line("P","A",long.MaxValue), new Line("P","A",1) };
Throws<OverflowException>(() => V.Compare(F.Pallets,overflow,r));
Throws<OverflowException>(() => V.Compare(F.Pallets,s,overflow));
Console.WriteLine("PASS ordinal, unchanged inputs, match, validation, overflow on both sides");
