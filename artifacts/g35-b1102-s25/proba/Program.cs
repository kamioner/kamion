using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;

var ids = new[] { "A", "B", "C", "D", "E", "F", "G" };
var previous = new BackhaulIndex(ids.Select(id => (id, "D", "B", true)));
var current = new BackhaulIndex(Array.Empty<(string,string,string,bool)>());
var ramps = new Dictionary<string,string> {
    ["A"]="R1", ["B"]="R1", ["C"]="R2", ["D"]="R3", ["E"]="R4", ["F"]="R5"
};
var before = new Dictionary<string,bool> { ["R1"]=true, ["R2"]=true, ["R3"]=true, ["R4"]=true, ["R5"]=false };
var after = new Dictionary<string,bool> { ["R1"]=false, ["R2"]=true, ["R4"]=false, ["R5"]=false };
var rows = RampWithdrawal.ChangesSince(current, previous, "D", "B", ramps, before, after);
var input = rows.Concat(new[] { rows[0], rows[3] }).ToArray();
Console.WriteLine("WORKING_VALUE D->B previously A-G, now empty. Offer Ramp Before After Coincidence");
foreach (var r in input)
    Console.WriteLine($"{r.OfferId} {r.RampId ?? "-"} {r.WasOpen?.ToString() ?? "-"} {r.IsOpen?.ToString() ?? "-"} {r.CoincidesWithClosure?.ToString() ?? "-"}");
var result = new RampLossGroups(input);
var groups = result.OfferIdsByRamp;
foreach (var pair in groups)
    Console.WriteLine($"{pair.Key} ({pair.Value.Count}) {string.Join(",", pair.Value)}");
Console.WriteLine("Incomplete " + string.Join(",", result.IncompleteOfferIds));
if (groups.Count != 2 || !groups["R1"].SequenceEqual(new[] {"A","B"})
    || !groups["R4"].SequenceEqual(new[] {"E"})
    || !result.IncompleteOfferIds.SequenceEqual(new[] {"D","G"}))
    throw new Exception("Unexpected groups or incomplete IDs");
var empty = new RampLossGroups(Array.Empty<RampWithdrawal>());
if (empty.OfferIdsByRamp.Count != 0 || empty.IncompleteOfferIds.Count != 0)
    throw new Exception("Expected empty result");
Console.WriteLine("PASS");
