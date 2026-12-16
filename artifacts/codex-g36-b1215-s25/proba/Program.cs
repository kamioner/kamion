using Status = Game.Gameplay.ReturnChoiceFallback.Status;
using System;
using System.Linq;
using Game.Gameplay;

static DepartureOffers Snapshot(string from, string to, params string[] ids) =>
    new DepartureOffers(new BackhaulIndex(ids.Select(id => (id, from, to, true))), from, to);

var saved = Snapshot("X", "Y", "A", "B", "C");
var prefs = new[] { "C", "B", "A" };
foreach (var current in new[] { Snapshot("X","Y","A","B"), Snapshot("Y","X","A","B"), Snapshot("X","Y","D") })
{
    bool same = saved.DeliveryCompanyId == current.DeliveryCompanyId && saved.BaseCompanyId == current.BaseCompanyId;
    var baseline = same && current.OfferIds.Contains(prefs[0]) ? prefs[0] : "-";
    Console.WriteLine($"saved=X>Y[A,B,C] prefs=C,B,A current={current.DeliveryCompanyId}>{current.BaseCompanyId}[{string.Join(",",current.OfferIds)}] baseline={baseline}");
    var expected = !same ? Status.DifferentPair : current.OfferIds.Contains("B") ? Status.Suggested : Status.NoMatch;
    Check(current, prefs, expected, expected == Status.Suggested ? "B" : null);
}
Check(Snapshot("X","Y","D","A"), new[]{"D","a","A"}, Status.Suggested, "A");
Check(saved, Array.Empty<string>(), Status.NoMatch, null);
Check(saved, new[]{"C","C","A"}, Status.Suggested, "C");

void Check(DepartureOffers current, string[] order, Status status, string id)
{
    var result = ReturnChoiceFallback.Suggest(saved, current, order);
    if (result != (status, id)) throw new Exception($"Expected {status} {id}, got {result}");
    Console.WriteLine($"PASS prefs=[{string.Join(",",order)}] current=[{string.Join(",",current.OfferIds)}] {result.Status} {result.OfferId ?? "-"}");
}
