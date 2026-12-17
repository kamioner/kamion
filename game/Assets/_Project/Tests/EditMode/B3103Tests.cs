using System.Linq;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.IceCreamFreezerRoom;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3103Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        static void Check(Feature? declared, string flavor, int units, Drawer[] drawers,
            Status expected, int? remainder, params (string, int)[] allocations)
        {
            var result = Allocate(declared, flavor, units, drawers);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(remainder, result.Remaining);
            CollectionAssert.AreEqual(allocations, result.Allocations);
        }

        [Test]
        public void AllocateChecksDeclarationAndFillsSmallestMatchingSpacesFirst()
        {
            var room = new[]
            {
                new Drawer("D", "mak", 10, 5),
                new Drawer("a", "mak", 2, 0),
                new Drawer("Z", "mak", 9, 7),
                new Drawer("X", "kawa", 1, 0),
                new Drawer("F", "mak", 3, 3)
            };
            var snapshot = (Drawer[])room.Clone();
            Check(null, "mak", 5, room, Status.Unknown, null);
            Check(Feature.None, "mak", 5, room, Status.Incompatible, null);
            Check(Feature.Pallets, "mak", 5, room, Status.Incompatible, null);
            Check(Feature.Refrigeration, "mak", 5, room, Status.Incompatible, null);
            Check(Both, "mak", 5, room, Status.Success, 0, ("Z", 2), ("a", 2), ("D", 1));
            Check(Both, "mak", 12, room, Status.Success, 3, ("Z", 2), ("a", 2), ("D", 5));
            Check(Both, "mak", 1, new[] { room[3] }, Status.NoSolution, 1);
            Check(Both, "mak", 0, room, Status.Success, 0);
            Check(null, "", -1, null, Status.Unknown, null);
            Check(Feature.None, "", -1, null, Status.Incompatible, null);
            Check(Both, "", 1, room, Status.InvalidInput, null);
            Check(Both, "mak", -1, room, Status.InvalidInput, null);
            Check(Both, "mak", 1, null, Status.InvalidInput, null);
            foreach (var bad in new[]
            {
                room[0], new Drawer(" ", "mak", 1, 0), new Drawer("B", "", 1, 0),
                new Drawer("B", "mak", 1, -1), new Drawer("B", "mak", -1, 0),
                new Drawer("B", "kawa", 1, 2)
            })
                Check(Both, "mak", 1, new[] { room[0], bad }, Status.InvalidInput, null);

            Check(Both, "mak", int.MaxValue, new[]
            {
                new Drawer("B", "mak", int.MaxValue, 0), room[1]
            }, Status.Success, 0, ("a", 2), ("B", int.MaxValue - 2));
            Assert.IsTrue(snapshot.SequenceEqual(room));
        }
    }
}
