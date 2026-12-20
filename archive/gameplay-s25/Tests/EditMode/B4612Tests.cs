using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackExchange;
using Kind = Game.Gameplay.WindowRackExchange.Action;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and simulation minutes.
    public class B4612Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReturnsOnlyEmptyRacksStillPresentInOrdinalOrder()
        {
            var ids = new[] { "y", "x" };
            var moves = new[] {
                new Move(0, Kind.Deliver, "a", ids),
                new Move(0, Kind.Unload, "a", "x"),
                new Move(0, Kind.Deliver, "Z"),
                new Move(1439, Kind.Deliver, "B", "b"),
                new Move(1440, Kind.Unload, "B", "b"),
                new Move(1440, Kind.Collect, "B"),
                new Move(1440, Kind.Deliver, "C", "c"),
                new Move(long.MaxValue, Kind.Unload, "a", "y")
            };
            var result = Replay(Pallets | CargoFit.Feature.Refrigeration, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(null, result.FailedIndex);
            Assert.AreEqual(new[] { "Z", "a" }, result.EmptyRacks);
            Assert.AreEqual(3, result.Yard.Count);
            Assert.AreEqual(new[] { "c" }, result.Yard["C"]);
            Assert.AreEqual(new[] { "y", "x" }, ids);
            Assert.AreEqual(ids, moves[0].Windows);
        }

        [Test]
        public void WrongRackStopsBeforeLaterErrors()
        {
            var wrong = new Move(2, Kind.Unload, "A", "b");
            var result = Replay(Pallets, new[] {
                new Move(1, Kind.Deliver, "A", "a"), new Move(1, Kind.Deliver, "B", "b"),
                wrong, new Move(2, Kind.Unload, "B", "b"), null
            });
            Assert.AreEqual(Outcome.WindowAbsent, result.Status);
            Assert.AreEqual(2, result.FailedIndex);
            Assert.AreEqual(wrong, result.FailedMove);
            Assert.AreEqual(new[] { "a" }, result.Yard["A"]);
            Assert.AreEqual(new[] { "b" }, result.Yard["B"]);
        }

        [Test]
        public void PrematureCollectionKeepsRemainingWindow()
        {
            var result = Replay(Pallets, new[] {
                new Move(0, Kind.Deliver, "A", "x", "y"), new Move(0, Kind.Unload, "A", "x"),
                new Move(0, Kind.Collect, "A"), new Move(0, Kind.Unload, "A", "y")
            });
            Assert.AreEqual(Outcome.RackNotEmpty, result.Status);
            Assert.AreEqual(2, result.FailedIndex);
            Assert.AreEqual(new[] { "y" }, result.Yard["A"]);
        }

        [Test]
        public void CannotCollectTwice()
        {
            var collect = new Move(0, Kind.Collect, "A");
            var result = Replay(Pallets, new[] { new Move(0, Kind.Deliver, "A"), collect, collect });
            Assert.AreEqual(Outcome.RackAbsent, result.Status);
            Assert.AreEqual(2, result.FailedIndex);
            Assert.AreEqual(0, result.Yard.Count);
        }

        [Test]
        public void CannotUnloadTwice()
        {
            var unload = new Move(0, Kind.Unload, "A", "x");
            var result = Replay(Pallets, new[] { new Move(0, Kind.Deliver, "A", "x"), unload, unload });
            Assert.AreEqual(Outcome.WindowAbsent, result.Status);
            Assert.AreEqual(0, result.Yard["A"].Length);
        }

        [Test]
        public void EmptyHistoryIsValid()
        {
            var result = Replay(Pallets, new Move[0]);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(0, result.EmptyRacks.Count);
        }

        [Test]
        public void RejectsMalformedEventsAndDuplicateDefinitions()
        {
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null).Status);
            var first = new Move(1, Kind.Deliver, "A", "x");
            foreach (var bad in new Move[] {
                null, new Move(-1, Kind.Collect, "B"), new Move(0, Kind.Deliver, "B"),
                new Move(1, (Kind)99, "B"), new Move(1, Kind.Deliver, " "),
                new Move(1, Kind.Deliver, "B", ""), new Move(1, Kind.Deliver, "B", null),
                new Move(1, Kind.Deliver, "A"), new Move(1, Kind.Deliver, "B", "x"),
                new Move(1, Kind.Deliver, "B", "b", "b"), new Move(1, Kind.Unload, "A"),
                new Move(1, Kind.Unload, "A", "x", "y"), new Move(1, Kind.Collect, "A", "x")
            })
            {
                var result = Replay(Pallets, new[] { first, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.FailedIndex);
                Assert.AreEqual(null, result.Yard);
            }
        }

        [Test]
        public void MissingOrUnknownDeclarationSkipsReplay()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)8 })
            {
                var result = Replay(declared, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
                Assert.AreEqual(Outcome.NoPlan, result.Status);
                Assert.AreEqual(null, result.Yard);
                Assert.AreEqual(null, result.EmptyRacks);
            }
        }

        [Test]
        public void MissingPalletsSkipsReplay()
        {
            var result = Replay(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NoPlan, result.Status);
            Assert.AreEqual(null, result.Yard);
            Assert.AreEqual(null, result.EmptyRacks);
        }
    }
}
