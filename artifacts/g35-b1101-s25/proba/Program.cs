using System;
using System.Linq;
using Game.Gameplay;

static DepartureOffers Snapshot(string ids, string delivery = "R", string home = "H") =>
    new DepartureOffers(new BackhaulIndex(ids.Select(id => (id.ToString(), delivery, home, true))), delivery, home);

var before = Snapshot("ABC");
var now = Snapshot("CDA");
Console.WriteLine("WORKING_VALUE | baza R->H | przed=" + string.Join(",", before.OfferIds)
    + " | teraz=" + string.Join(",", now.OfferIds));

static void Check(DepartureOffers first, DepartureOffers second, bool valid, string expected)
{
    var a = string.Concat(first.OfferIds);
    var b = string.Concat(second.OfferIds);
    var ok = DepartureRetention.TryFind(first, second, out var ids);
    if (ok != valid || !ids.SequenceEqual(expected.Select(id => id.ToString())) ||
        string.Concat(first.OfferIds) != a || string.Concat(second.OfferIds) != b)
        throw new Exception($"Mismatch for {a} / {b}");
    Console.WriteLine($"PASS R->H [{a}] / {second.DeliveryCompanyId}->{second.BaseCompanyId} [{b}] valid={ok} [{string.Join(",", ids)}]");
}

Check(before, now, true, "AC");
Check(Snapshot("AAaBCB"), Snapshot("CCAA"), true, "AC");
Check(before, Snapshot("D"), true, "");
Check(Snapshot(""), Snapshot("A"), true, "");
Check(Snapshot("A"), Snapshot(""), true, "");
Check(before, Snapshot("CDA", "H", "R"), false, "");
Check(before, Snapshot("CDA", "R", "X"), false, "");
Check(before, Snapshot("CDA", "X", "H"), false, "");
