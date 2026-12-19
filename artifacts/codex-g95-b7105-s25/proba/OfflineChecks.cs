using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.KilnTileRelief;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All sample dimensions are WORKING_VALUE in mm.
    public class OfflineChecks
    {
        private const Feature Pallets = Feature.Pallets;

        
        public void UsesRequiredHeightAndSmallestFreeChamber()
        {
            var tiles = new[] { new Tile("low", 18, 0), new Tile("high", 15, 5) };
            var rooms = new[] { new Chamber("large", 30, true), new Chamber("busy", 20, false),
                new Chamber("small", 19, true), new Chamber("exact", 20, true) };
            var result = Assign(Pallets | Feature.Refrigeration, tiles, rooms);
            Counted.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Counted.AreEqual(Outcome.Assigned, result.Plan.Status);
            Counted.AreEqual(new[] { ("high", "exact"), ("low", "small") }, result.Plan.Assignments);
            Counted.AreEqual("low", tiles[0].Id);
            Counted.AreEqual("large", rooms[0].Id);
            Counted.IsTrue(rooms[3].IsFree);
        }

        
        public void TiesAreOrdinalAndRepeatable()
        {
            var tiles = new[] { new Tile("a", 9, 1), new Tile("Z", 10, 0) };
            var rooms = new[] { new Chamber("b", 12, true), new Chamber("B", 12, true) };
            var first = Assign(Pallets, tiles, rooms).Plan.Assignments;
            Counted.AreEqual(new[] { ("Z", "B"), ("a", "b") }, first);
            Counted.AreEqual(first, Assign(Pallets, tiles, rooms).Plan.Assignments);
            Counted.AreEqual(first, Assign(Pallets, new[] { tiles[1], tiles[0] },
                new[] { rooms[1], rooms[0] }).Plan.Assignments);
        }

        
        public void FailureDiscardsEarlierMatches()
        {
            var rooms = new[] { new Chamber("x", 20, true), new Chamber("y", 18, true) };
            var tiles = new[] { new Tile("A", 20, 0), new Tile("B", 18, 1) };
            var plan = Assign(Pallets, tiles, rooms).Plan;
            Counted.AreEqual(Outcome.NoSpace, plan.Status);
            Counted.IsEmpty(plan.Assignments);
            Counted.IsTrue(rooms[0].IsFree);
            Counted.AreEqual(Outcome.Assigned, Assign(Pallets, new[] { tiles[0] }, rooms).Plan.Status);
            Counted.AreEqual(Outcome.NoSpace, Assign(Pallets, tiles, new Chamber[0]).Plan.Status);
            Counted.AreEqual(Outcome.NoSpace, Assign(Pallets, tiles,
                new[] { rooms[0], new Chamber("z", 20, false) }).Plan.Status);
        }

        
        public void ChecksDeclarationBeforeInputs()
        {
            foreach (var feature in new Feature?[] { null, (Feature)8, Pallets | (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = Assign(feature, null, null);
                var expected = feature == Feature.None || feature == Feature.LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Counted.AreEqual(expected, result.Verdict);
                Counted.IsNull(result.Plan);
            }
        }

        
        public void RejectsMalformedDefinitionsBeforeCapacityCheck()
        {
            var tile = new Tile("A", 5, 0);
            var room = new Chamber("R", 4, true);
            void Invalid(Tile[] tiles, Chamber[] rooms)
            {
                var plan = Assign(Pallets, tiles, rooms).Plan;
                Counted.AreEqual(Outcome.InvalidData, plan.Status);
                Counted.IsEmpty(plan.Assignments);
            }

            Invalid(null, new[] { room });
            Invalid(new Tile[0], new[] { room });
            Invalid(new[] { tile }, null);
            Invalid(new[] { tile, tile }, new[] { room });
            Invalid(new[] { tile }, new[] { room, new Chamber("R", 6, false) });
            foreach (var id in new[] { null, "", " ", " A" })
            {
                Invalid(new[] { new Tile(id, 1, 0) }, new[] { room });
                Invalid(new[] { tile }, new[] { new Chamber(id, 1, true) });
            }
            foreach (var height in new[] { 0, -1 })
            {
                Invalid(new[] { new Tile("A", height, 1) }, new[] { room });
                Invalid(new[] { tile }, new[] { new Chamber("R", height, false) });
            }
            Invalid(new[] { new Tile("A", 1, -1) }, new[] { room });
            Invalid(new[] { new Tile("A", int.MaxValue, 1) }, new[] { room });
        }

        
        public void AcceptsMaximumExactFit()
        {
            var plan = Assign(Pallets, new[] { new Tile("T", int.MaxValue - 1, 1) },
                new[] { new Chamber("R", int.MaxValue, true) }).Plan;
            Counted.AreEqual(Outcome.Assigned, plan.Status);
            Counted.AreEqual(("T", "R"), plan.Assignments[0]);
        }
    }
}

