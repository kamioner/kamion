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
