using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1411Tests
    {
        // WORKING_VALUE. Availability comes from the caller on a continuous simulation clock.
        [Test]
        public void UsesAvailabilitySnapshotAcrossMidnight()
        {
            foreach (var now in new[] { 86399L, 86401L })
            {
                var index = new BackhaulIndex(new[] {
                    ("ab","A","B",true), ("bc","B","C",true),
                    ("ad","A","D",true), ("dc","D","C",now >= 86400L)
                });
                var rows = ViaDepotBackhaul.Find(index, "A", "C", new[] { "D", "B" });
                if (now < 86400L)
                    Assert.IsTrue(rows.SequenceEqual(new[] { ("B","ab","bc") }));
                else
                    Assert.IsTrue(rows.SequenceEqual(new[] { ("D","ad","dc"), ("B","ab","bc") }));
            }
        }

        [Test]
        public void PreservesOrderAndInputsAndSkipsEndpoints()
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
            Assert.IsTrue(rows.SequenceEqual(new[] { ("b","y","x"), ("B","z","Z") }));
            Assert.IsTrue(via.SequenceEqual(before));
            Assert.IsTrue(index.Find("A","b").SequenceEqual(new[] { "x","x","y" }));
            Assert.IsTrue(index.Find("B","C").SequenceEqual(new[] { "z","Z","b" }));
        }

        [Test]
        public void RejectsEmptyMissingAndSameOfferLegs()
        {
            var index = new BackhaulIndex(new[] {
                ("id","A","B",true), ("id","B","C",true), ("ec","E","C",true), ("af","A","F",true)
            });
            Assert.IsTrue(ViaDepotBackhaul.Find(index, "A", "C", Array.Empty<string>()).Count == 0);
            Assert.IsTrue(ViaDepotBackhaul.Find(index, "A", "C", new[] { "B","E","F","" }).Count == 0);
        }
    }
}
