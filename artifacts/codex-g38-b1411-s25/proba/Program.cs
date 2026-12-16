using System;
using Game.Gameplay;

var offers = new[] {
    ("ab", "A", "B", true), ("bc", "B", "C", true),
    ("ad", "A", "D", true), ("dc", "D", "C", false)
};
var via = new[] { "A", "D", "B", "B", "C" };
var index = new BackhaulIndex(offers);
Console.WriteLine("WORKING_VALUE A -> C via " + string.Join(",", via));
foreach (var offer in offers) Console.WriteLine(offer);
foreach (var route in new[] { ("A","C"), ("A","B"), ("B","C"), ("A","D"), ("D","C") })
    Console.WriteLine($"{route} = [{string.Join(",", index.Find(route.Item1, route.Item2))}]");
if (index.Find("A","C").Count != 0) throw new Exception("direct");
var pairs = ViaDepotBackhaul.Find(index, "A", "C", via);
if (pairs.Count != 1 || pairs[0] != ("B","ab","bc")) throw new Exception("via");
Console.WriteLine("Via = " + pairs[0]);
Checks.Run();
Console.WriteLine("PASS order, ordinal, collisions, endpoints, empty, missing, immutable inputs, midnight snapshots");
