using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.KilnTileCracks;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

// WORKING_VALUE
int checks = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failed assertion {checks + 1}");
    checks++;
}
void Invalid<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T ex) { Check(ex.GetType() == typeof(T)); return; }
    throw new Exception("Expected " + typeof(T));
}
foreach (var (feature, expected) in new (F?, V)[] {
    (null,V.Unknown), ((F)int.MaxValue,V.Unknown), (F.None,V.Incompatible), (F.Refrigeration,V.Incompatible) })
{
    var gate = Compare(feature,null,null,null);
    Check(gate.Verdict == expected);
    Check(gate.Result == null);
}
var manifest = new[] { "z","a","Z","A","B","b","unused" };
string[] Set(int mask) => manifest.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
for (int s = 0; s < 64; s++)
for (int r = 0; r < 64; r++)
{
    var sent = Set(s);
    var received = Set(r);
    foreach (var feature in new[] { F.Pallets, F.Pallets | F.LooseBulk, F.Pallets })
    {
        var (verdict, result) = Compare(feature,manifest,sent,received);
        Check(verdict == V.Compatible);
        Check(result.NewCracks.SequenceEqual(Set(r & ~s).OrderBy(x => x,StringComparer.Ordinal)));
        Check(result.ExistingCracks.SequenceEqual(Set(s & r).OrderBy(x => x,StringComparer.Ordinal)));
        Check(result.MissingReports.SequenceEqual(Set(s & ~r).OrderBy(x => x,StringComparer.Ordinal)));
        Check(sent.SequenceEqual(Set(s)));
        Check(received.SequenceEqual(Set(r)));
        Check(string.Join(",",manifest) == "z,a,Z,A,B,b,unused");
    }
}
Console.WriteLine($"4096 protocol pairs x 3 + gates PASS ({checks})");
var one = new[] { "A" };
var empty = Array.Empty<string>();
foreach (var bad in new[] { new[]{"A","A"}, new string[]{null}, new[]{""}, new[]{" "}, new[]{" A"}, new[]{"A "} })
{
    Invalid<ArgumentException>(() => Compare(F.Pallets,bad,empty,empty));
    Invalid<ArgumentException>(() => Compare(F.Pallets,one,bad,empty));
    Invalid<ArgumentException>(() => Compare(F.Pallets,one,empty,bad));
}
Invalid<ArgumentNullException>(() => Compare(F.Pallets,null,empty,empty));
Invalid<ArgumentNullException>(() => Compare(F.Pallets,one,null,empty));
Invalid<ArgumentNullException>(() => Compare(F.Pallets,one,empty,null));
Invalid<ArgumentException>(() => Compare(F.Pallets,empty,empty,empty));
Invalid<ArgumentException>(() => Compare(F.Pallets,one,new[]{"a"},empty));
Invalid<ArgumentException>(() => Compare(F.Pallets,one,empty,new[]{"a"}));
Console.WriteLine($"PASS total assertions: {checks}");
