using System.Linq;
using Game.Gameplay;
using System;

static class Checks
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("B1411 assertion failed");
    }

    public static void Run()
    {
        foreach (var now in new[] { 86399L, 86401L })
        {
            var index = new BackhaulIndex(new[] {
                ("ab","A","B",true), ("bc","B","C",true),
                ("ad","A","D",true), ("dc","D","C",now >= 86400L)
            });
            var rows = ViaDepotBackhaul.Find(index, "A", "C", new[] { "D", "B" });
            if (now < 86400L)
            Check(rows.SequenceEqual(new[] { ("B","ab","bc") }));
            else
            Check(rows.SequenceEqual(new[] { ("D","ad","dc"), ("B","ab","bc") }));
        }
        {
            var index = new BackhaulIndex(new[] {
                ("aa","A","A",true), ("ac","A","C",true), ("cc","C","C",true),
                ("z","A","B",true), ("a","A","B",true), ("z","B","C",true),
                ("Z","B","C",true), ("b","B","C",true),
                ("x","A","b",true), ("x","A","b",true), ("y","A","b",true), ("x","b","C",true)
            });
            var via = new[] { "C", "b", "A", "B", "b", "B" };
            var before = via.ToArray();
            var rows = ViaDepotBackhaul.Find(index, "A", "C", via);
            Check(rows.SequenceEqual(new[] { ("b","y","x"), ("B","z","Z") }));
            Check(via.SequenceEqual(before));
            Check(index.Find("A","b").SequenceEqual(new[] { "x","x","y" }));
            Check(index.Find("B","C").SequenceEqual(new[] { "z","Z","b" }));
        }
        {
            var index = new BackhaulIndex(new[] {
                ("id","A","B",true), ("id","B","C",true), ("ec","E","C",true), ("af","A","F",true)
            });
            Check(ViaDepotBackhaul.Find(index, "A", "C", Array.Empty<string>()).Count == 0);
            Check(ViaDepotBackhaul.Find(index, "A", "C", new[] { "B","E","F","" }).Count == 0);
        }
    }
}
