using System;
using Game.Gameplay;
using static Game.Gameplay.PalletDropConflicts;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B1612Tests
    {
        [Test]
        public void DeclarationAndStopOrderControlPartialObstruction()
        {
            foreach (var stops in new[] { (2,1), (1,1), (1,2) })
            foreach (var declaration in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
            {
                var a = new Pallet("A", 0, 0, 10, 10, stops.Item1);
                var b = new Pallet("B", 9, 10, 10, 10, stops.Item2);
                var result = Check(declaration, 20, 20, new[] { a, b });
                var expected = declaration == null ? Status.Unknown :
                    declaration == CargoFit.Feature.None ? Status.Incompatible : Status.Compatible;
                Assert.IsTrue(result.State == expected);
                bool blocked = expected == Status.Compatible && stops.Item1 > stops.Item2;
                Assert.IsTrue(result.Groups.Count == (blocked ? 1 : 0));
                if (blocked)
                {
                    var group = result.Groups[0];
                    Assert.IsTrue(group.Stop == 1 && group.Pairs.Count == 1 && group.Pairs[0] == ("A", "B"));
                }
            }
        }

        [Test]
        public void ValidatesLayoutAndGroupsEveryBlockerWithoutChangingInput()
        {
            const CargoFit.Feature feature = CargoFit.Feature.Pallets;
            Assert.IsTrue(Check(null, 0, 0, null).State == Status.Unknown);
            Assert.IsTrue(Check(CargoFit.Feature.None, 0, 0, null).State == Status.Incompatible);
            Assert.IsTrue(Check(feature, 1, 1, null).State == Status.InvalidInput);
            Assert.IsTrue(Check(feature, 0, 1, Array.Empty<Pallet>()).State == Status.InvalidInput);
            Assert.IsTrue(Check(feature, 1, 1, Array.Empty<Pallet>()).State == Status.Compatible);

            var front = new Pallet("A", 0, 0, 1, 1, 3);
            var middle = new Pallet("a", 0, 1, 1, 1, 2);
            var rear = new Pallet("C", 0, 2, 1, 1, 1);
            var adjacent = new Pallet("D", 1, 0, 1, 1, 4);
            var input = new[] { middle, front, rear, adjacent };
            var groups = Check(feature, 2, 3, input).Groups;
            Assert.IsTrue(groups.Count == 2 && groups[0].Stop == 1 && groups[1].Stop == 2);
            Assert.IsTrue(groups[0].Pairs.Count == 2 && groups[0].Pairs[0] == ("a", "C") &&
                groups[0].Pairs[1] == ("A", "C"));
            Assert.IsTrue(groups[1].Pairs.Count == 1 && groups[1].Pairs[0] == ("A", "a"));
            Assert.IsTrue(input[0].Equals(middle) && input[1].Equals(front) &&
                input[2].Equals(rear) && input[3].Equals(adjacent));

            foreach (var bad in new[]
            {
                new Pallet("A", 1, 0, 1, 1, 1), new Pallet(" ", 1, 0, 1, 1, 1),
                new Pallet("X", 0, 0, 1, 1, 1), new Pallet("X", 1, 0, 1, 1, 0),
                new Pallet("X", -1, 0, 1, 1, 1), new Pallet("X", 1, 0, 0, 1, 1),
                new Pallet("X", int.MaxValue, 0, 1, 1, 1),
                new Pallet("X", 1, int.MaxValue, 1, 1, 1)
            })
            {
                var invalid = Check(feature, int.MaxValue, int.MaxValue, new[] { front, middle, bad });
                Assert.IsTrue(invalid.State == Status.InvalidInput && invalid.Groups.Count == 0);
            }
        }
    }
}
