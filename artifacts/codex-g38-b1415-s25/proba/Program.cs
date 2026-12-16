using System;
using System.Linq;
using Game.Gameplay;

var index = new BackhaulIndex(new[] {
    ("A","D","B",true), ("B","D","B",true), ("C","D","B",true),
    ("X","D","B",false)
});
var times = new[] { ("A",114d,15d), ("B",115d,15d), ("C",130d,15d) };
double now = 100;
Console.WriteLine($"WORKING_VALUE now={now} (ID, deadline, travel)={string.Join(", ", times)}");
var ids = index.Find("D","B");
Console.WriteLine("Find D->B: " + string.Join(", ", ids));
if (!ids.SequenceEqual(new[]{"A","B","C"})) throw new Exception("Find");
