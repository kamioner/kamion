using System.Collections.Generic;
using Game.Gameplay;
using static Game.Gameplay.BikeRackWeight;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // All sample manifests are WORKING_VALUE.
    public class B3006Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Equal<T>(T expected, T actual)
        {
            Assert.That(actual, Is.EqualTo(expected));
        }

        private static void Empty(Status expected, (Status Outcome, IReadOnlyList<Overload> Overloaded) result)
        {
            Equal(expected, result.Outcome);
            Equal(0, result.Overloaded.Count);
        }

        [Test]
        public void TareAndRanking()
        {
            var racks = new[] { ("a", 2000L, 11000L), ("Z", 3000L, 10000L),
                ("B", 4000L, 15000L), ("C", 1000L, 9000L) };
            var bikes = new[] { ("1", "B", 7000L), ("2", "a", 10000L),
                ("3", "Z", 8000L), ("4", "B", 6000L), ("5", "C", 8000L) };
            var result = Check(Pallets, racks, bikes);
            Equal(Status.Success, result.Outcome);
            Equal(3, result.Overloaded.Count);
            var expected = new[] { ("B", 17000L, 2000L), ("Z", 11000L, 1000L), ("a", 12000L, 1000L) };
            for (int i = 0; i < expected.Length; i++)
            {
                var row = result.Overloaded[i];
                Equal(expected[i], (row.RackId, row.GrossGrams, row.ExcessGrams));
            }
        }

        [Test]
        public void DeclarationFirst()
        {
            Empty(Status.Unknown, Check(null, null, null));
            Empty(Status.Incompatible, Check(CargoFit.Feature.None, null, null));
            Empty(Status.InvalidInput, Check(Pallets, null, null));
        }

        [Test]
        public void Limits()
        {
            var racks = new[] { ("R", 1L, long.MaxValue) };
            Empty(Status.NoSolution, Check(Pallets, racks, new[] { ("x", "R", long.MaxValue - 1) }));
            Empty(Status.InvalidInput, Check(Pallets, racks, new[] { ("x", "R", long.MaxValue) }));
        }

        [Test]
        public void InvalidManifest()
        {
            var racks = new[] { ("R", 1L, 0L), ("S", 0L, 0L) };
            var bikes = new[] { ("x", "R", 1L) };
            Empty(Status.InvalidInput, Check(Pallets, racks, new[] { bikes[0], ("x", "S", 2L) }));
            Empty(Status.InvalidInput, Check(Pallets, racks, new[] { (" ", "R", 0L) }));
            Empty(Status.InvalidInput, Check(Pallets, racks, new[] { ("x", "Q", 0L) }));
            Empty(Status.InvalidInput, Check(Pallets, racks, new[] { ("x", "R", -1L) }));
            Empty(Status.InvalidInput, Check(Pallets, new[] { racks[0], racks[0] }, bikes));
            Empty(Status.InvalidInput, Check(Pallets, new[] { ("R", -1L, 0L) }, bikes));
            Empty(Status.InvalidInput, Check(Pallets, new[] { ("R", 0L, -1L) }, bikes));
        }
    }
}
