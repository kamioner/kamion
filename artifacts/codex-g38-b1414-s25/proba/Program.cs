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
var original = cargo.ToArray();
var result = BackhaulCargoFilter.Find(index,"D","B",cargo,Feature.Pallets);
Check("Compatible",result.Compatible,"P");
Check("Incompatible",result.Incompatible,"p");
Check("Unknown",result.Unknown,"?");
var empty = BackhaulCargoFilter.Find(index,"D","C",cargo,Feature.Pallets);
Check("Empty groups",empty.Compatible.Concat(empty.Incompatible).Concat(empty.Unknown));
Check("No trailer data",BackhaulCargoFilter.Find(index,"D","B",cargo,null).Unknown,"P","p","?");
Check("Unchanged",index.Find("D","B"),"P","p","?","P");
if (!cargo.SequenceEqual(original)) throw new Exception("Cargo changed");
var mixed = new Dictionary<string,Feature?>(StringComparer.OrdinalIgnoreCase) {
    ["P"]=Feature.Pallets, ["Z"]=Feature.None
};
foreach (int seconds in new[] {86399, 86401})
{
    var snapshot = new BackhaulIndex(new[] {
        ("Z","D","B",true), ("p","D","B",true), ("P","D","B",seconds >= 86400), ("Z","D","B",true)
    });
    var groups = BackhaulCargoFilter.Find(snapshot,"D","B",mixed,Feature.Pallets);
    Check(seconds+" compatible",groups.Compatible,seconds < 86400 ? new[]{"Z"} : new[]{"Z","P"});
    Check(seconds+" unknown",groups.Unknown,"p");
    Check(seconds+" incompatible",groups.Incompatible);
}
Console.WriteLine("PASS");
