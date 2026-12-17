using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.BulkDropShares;

void Check(bool ok) { if (!ok) throw new Exception("Assertion failed"); }
void Reject(Action action)
{
    try { action(); } catch (ArgumentException) { return; }
    throw new Exception("Expected argument error");
}

// WORKING_VALUE
foreach (F? declared in new F?[] { null, F.None, F.LooseBulk })
foreach (var (kg, b, a, shareA, shareB, surplus) in new[] {
    (1,1,1,1,0,0), (7,0,0,0,0,7), (5,4,3,2,3,0), (9,4,3,3,4,2) })
{
    var orders = new[] { ("b", b), ("A", a) };
    var r = Calculate(declared, kg, orders);
    Console.WriteLine($"{declared?.ToString() ?? "null"} kg={kg} b={b} A={a}: {r.Status} [{string.Join(", ", r.Shares)}] surplus={r.SurplusKg?.ToString() ?? "-"}");
    Check(r.Status == (declared == null ? V.Unknown : declared == F.None ? V.Incompatible : V.Compatible));
    Check(orders[0] == ("b", b) && orders[1] == ("A", a));
    if (r.Status != V.Compatible) Check(r.Shares.Count == 0 && r.SurplusKg == null);
    else Check(r.Shares.SequenceEqual(new[] { ("A", shareA), ("b", shareB) }) && r.SurplusKg == surplus);
}
const F bulk = F.LooseBulk;
const int m = int.MaxValue;
Check(Calculate(bulk, m, new[] { ("a",m), ("Z",m) }).Shares[0] == ("Z",1073741824));
Check(Calculate(bulk, 3, Array.Empty<(string,int)>()).SurplusKg == 3);
Reject(() => Calculate(bulk, 1, null));
Reject(() => Calculate(bulk, -1, new[] { ("A",1) }));
Reject(() => Calculate(bulk, 1, new[] { ("A",-1) }));
Reject(() => Calculate(bulk, 1, new[] { (" ",1) }));
Reject(() => Calculate(bulk, 1, new[] { ("A",1), ("A",2) }));
int count = 0;
for (int a=0; a<=8; a++)
for (int b=0; b<=8; b++)
for (int c=0; c<=8; c++)
for (int kg=0; kg<=25; kg++)
{
    var r = Calculate(bulk, kg, new[] { ("C",c), ("A",a), ("B",b) });
    Check(r.SurplusKg == Math.Max(0,kg-a-b-c) && r.Shares.Sum(x=>x.Kg) + r.SurplusKg == kg);
    var limits = new[] { a,b,c };
    for (int i=0; i<3; i++) Check(r.Shares[i].Kg >= 0 && r.Shares[i].Kg <= limits[i]);
    count++;
}
Console.WriteLine($"PASS including {count} mass balances");
