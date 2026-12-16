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
}
