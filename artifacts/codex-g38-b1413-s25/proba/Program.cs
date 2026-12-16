using System;
using System.Linq;
using Game.Gameplay;

var offers = new[] { ("Z","D","B",true), ("X","D","B",false), ("A","D","B",true), ("z","D","B",true) };
var index = new BackhaulIndex(offers);
foreach (int duration in new[] {20,21})
{
    Console.WriteLine($"WORKING_VALUE D->B Z,A=[100,120], X locked, z missing, arrival=90 duration={duration}");
    var ids = index.Find("D","B");
    Console.WriteLine($"Find={string.Join(",",ids)} empty={index.Find("B","D").Count}");
    Check(ids.SequenceEqual(new[]{"Z","A","z"}) && index.Find("B","D").Count == 0);
}

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
