using System.Linq;
using System;
using Game.Gameplay;

var offers = new[] {
    ("locked", "P3", "B", false), ("far", "P9", "B", true),
    ("z", "P8", "B", true), ("Z", "P8", "B", true),
    ("other", "P3", "b", true), ("tie", "T", "B", true)
};
var points = new (string Id, double Km)[] { ("P3",3), ("P9",9), ("P8",8) };
const double limit = 8;
var index = new BackhaulIndex(offers);
Console.WriteLine($"WORKING_VALUE base=B limit={limit} km");
foreach (var offer in offers) Console.WriteLine(offer);
foreach (var p in points)
    Console.WriteLine($"Find({p.Id},B) {p.Km} km [{string.Join(",", index.Find(p.Id,"B"))}]");
static void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
var original = points.ToArray();
var result = BackhaulPickupRadius.Find(index, "B", points, limit).Value;
Check(result.CompanyId == "P8" && result.DistanceKm == 8 && result.OfferIds.SequenceEqual(new[]{"z","Z"}),
    $"winner={result.CompanyId} {result.DistanceKm} km [{string.Join(",",result.OfferIds)}]");
Check(points.SequenceEqual(original) && index.Find("P8","B").SequenceEqual(new[]{"z","Z"}), "unchanged");
Check(BackhaulPickupRadius.Find(index,"B",points,7) == null, "locked, ordinal base and radius");
Check(BackhaulPickupRadius.Find(index,"B",new[]{("p8",1d),("empty",0d)},8) == null, "ordinal source and empty route");
Check(BackhaulPickupRadius.Find(index,"B",Array.Empty<(string,double)>(),8) == null, "empty input");
Check(BackhaulPickupRadius.Find(index,"B",new[]{("T",8d),("P8",8d)},8).Value.CompanyId == "T", "tie");
Check(BackhaulPickupRadius.Find(index,"B",new[]{("P9",9d),("P8",8d)},9).Value.CompanyId == "P8", "nearer later");
Check(BackhaulPickupRadius.Find(index,"B",new[]{("T",double.NaN),("T",-1d),("P8",0d)},0).Value.CompanyId == "P8", "invalid distances and zero");
foreach (int seconds in new[]{86399,86401})
{
    var snapshot = new BackhaulIndex(new[]{("night","P3","B",seconds >= 86400)});
    Check(BackhaulPickupRadius.Find(snapshot,"B",points,limit).HasValue == (seconds == 86401), $"snapshot {seconds}s");
}
