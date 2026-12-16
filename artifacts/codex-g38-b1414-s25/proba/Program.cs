using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;

var offers = new[] {
    ("P", "D", "B", true), ("p", "D", "B", true), ("?", "D", "B", true),
    ("X", "D", "B", false), ("P", "D", "B", true), ("R", "B", "D", true)
};
var cargo = new Dictionary<string, Feature?> {
    ["p"] = Feature.LooseBulk, ["P"] = Feature.Pallets, ["X"] = Feature.Pallets
};
var index = new BackhaulIndex(offers);
Console.WriteLine("WORKING_VALUE D->B Pallets: " + string.Join(" ", offers));
Console.WriteLine("Cargo: " + string.Join(" ", cargo));
void Check(string name, IEnumerable<string> actual, params string[] expected)
{
    Console.WriteLine(name + "=[" + string.Join(",", actual) + "]");
    if (!actual.SequenceEqual(expected)) throw new Exception(name);
}
Check("Find", index.Find("D","B"), "P","p","?","P");
Check("Empty", index.Find("D","C"));
