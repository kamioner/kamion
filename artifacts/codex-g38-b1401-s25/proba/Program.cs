using System.Linq;
using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

const Feature outbound = Feature.Pallets;
const Feature inbound = Feature.Pallets | Feature.Refrigeration;
const Feature trailer = Feature.Pallets;
Console.WriteLine($"WORKING_VALUE outbound={outbound}, inbound=({inbound}), trailer={trailer}");
foreach (var load in new[] { outbound, inbound })
{
    var leg = CargoFit.Check(load, trailer);
    Console.WriteLine($"CargoFit ({load}) => {leg.Status} [{string.Join(", ", leg.Missing)}]");
}

var trip = TrailerRoundTrip.Check(outbound, inbound, trailer);
Console.WriteLine($"TrailerRoundTrip => {trip.Status}, outbound={trip.Outbound.Status} [{string.Join(", ", trip.Outbound.Missing)}], inbound={trip.Inbound.Status} [{string.Join(", ", trip.Inbound.Missing)}]");
if (trip.Status != Verdict.Incompatible || trip.Outbound.Status != Verdict.Compatible ||
    trip.Outbound.Missing.Count != 0 || trip.Inbound.Status != Verdict.Incompatible ||
    !trip.Inbound.Missing.SequenceEqual(new[] { Feature.Refrigeration }))
    throw new Exception("Cooling on return");

Feature?[] values = { null, Feature.None, Feature.Pallets, Feature.Refrigeration,
    inbound, Feature.LooseBulk, (Feature)5, (Feature)6, (Feature)7, (Feature)8, (Feature)9 };
var snapshot = values.ToArray();
int count = 0;
foreach (var a in values)
foreach (var b in values)
foreach (var d in values)
{
    var first = CargoFit.Check(a, d);
    var second = CargoFit.Check(b, d);
    var statuses = new[] { first.Status, second.Status };
    var expected = statuses.Contains(Verdict.Incompatible) ? Verdict.Incompatible :
        statuses.Contains(Verdict.Unknown) ? Verdict.Unknown : Verdict.Compatible;
    var result = TrailerRoundTrip.Check(a, b, d);
    if (result.Status != expected || result.Outbound.Status != first.Status ||
        result.Inbound.Status != second.Status || !result.Outbound.Missing.SequenceEqual(first.Missing) ||
        !result.Inbound.Missing.SequenceEqual(second.Missing))
        throw new Exception($"Mismatch ({a}, {b}, {d})");
    count++;
}
if (!snapshot.SequenceEqual(values)) throw new Exception("Input changed");
Console.WriteLine($"WORKING_VALUE PASS {count} combinations, input unchanged");
