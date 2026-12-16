using System;
using System.Linq;
using Game.Gameplay;

static DepartureOffers Snapshot(string ids, string delivery = "R", string home = "H") =>
    new DepartureOffers(new BackhaulIndex(ids.Select(id => (id.ToString(), delivery, home, true))), delivery, home);

var before = Snapshot("ABC");
var now = Snapshot("CDA");
Console.WriteLine("WORKING_VALUE | baza R->H | przed=" + string.Join(",", before.OfferIds)
    + " | teraz=" + string.Join(",", now.OfferIds));
