using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Cages = Game.Gameplay.ShuttleReturnCages;
using Line = Game.Gameplay.ShuttleReturnCages.CargoLine;
using Stop = Game.Gameplay.ShuttleReturnCages.Stop;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public sealed class B9614Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalRouteUnloadsFullBeforePickingUpReturns()
        {
            var initial = new[] { new Line("A", 2), new Line("B", 1) };
            var stops = new[]
            {
                new Stop("s1", new[] { new Line("A", 1) }, new[] { new Line("A", 4) }),
                new Stop("s2", new[] { new Line("A", 1), new Line("B", 1) }, new[] { new Line("B", 3), new Line("A", 2) })
            };
            var result = Cages.Calculate(Pallets, 5, 3, initial, stops);

            Assert.AreEqual(Cages.Outcome.Clear, result.Status);
            Assert.IsNotNull(result.Output);
            var output = result.Output;
            Assert.IsNull(output.BlockedStopId);
            Assert.AreEqual(0L, output.MissingCages);
            Assert.AreEqual(2, output.Stops.Count);

            Assert.AreEqual("s1", output.Stops[0].Id);
            Assert.AreEqual(new[] { new Line("A", 1) }, output.Stops[0].Unloaded.ToArray());
            Assert.AreEqual(new[] { new Line("A", 4) }, output.Stops[0].PickedUp.ToArray());
            Assert.AreEqual(2L, output.Stops[0].StacksAfter);
            Assert.AreEqual(4L, output.Stops[0].PlacesUsedAfter);

            Assert.AreEqual("s2", output.Stops[1].Id);
            Assert.AreEqual(new[] { new Line("A", 1), new Line("B", 1) }, output.Stops[1].Unloaded.ToArray());
            Assert.AreEqual(new[] { new Line("B", 3), new Line("A", 2) }, output.Stops[1].PickedUp.ToArray());
            Assert.AreEqual(4L, output.Stops[1].StacksAfter);
            Assert.AreEqual(4L, output.Stops[1].PlacesUsedAfter);

            Assert.AreEqual(0L, output.FullOnBoard);
            Assert.AreEqual(2, output.EmptyByType.Count);
            Assert.AreEqual(6L, output.EmptyByType["A"]);
            Assert.AreEqual(3L, output.EmptyByType["B"]);
        }

        [Test]
        public void OneExtraEmptyCageStartsNewStack()
        {
            var stops = new[]
            {
                new Stop("b1", Array.Empty<Line>(), new[] { new Line("X", 3) }),
                new Stop("b2", Array.Empty<Line>(), new[] { new Line("X", 1) })
            };
            var fits = Cages.Calculate(Pallets, 2, 3, Array.Empty<Line>(), stops);
            Assert.AreEqual(Cages.Outcome.Clear, fits.Status);
            Assert.AreEqual(1L, fits.Output.Stops[0].StacksAfter);
            Assert.AreEqual(2L, fits.Output.Stops[1].StacksAfter);
            Assert.AreEqual(4L, fits.Output.EmptyByType["X"]);

            var tight = Cages.Calculate(Pallets, 1, 3, Array.Empty<Line>(), stops);
            Assert.AreEqual(Cages.Outcome.NoSpace, tight.Status);
            Assert.AreEqual("b2", tight.Output.BlockedStopId);
            Assert.AreEqual("X", tight.Output.BlockedCageType);
            Assert.AreEqual(1L, tight.Output.MissingCages);
            Assert.AreEqual(1L, tight.Output.MissingPlaces);
            Assert.AreEqual(2, tight.Output.Stops.Count);
            Assert.AreEqual(1L, tight.Output.Stops[0].StacksAfter);
        }

        [Test]
        public void UnloadFreesPlacesBeforePickupAtSameStop()
        {
            var stops = new[]
            {
                new Stop("u1", new[] { new Line("A", 1) }, new[] { new Line("C", 4) })
            };
            var result = Cages.Calculate(Pallets, 2, 2, new[] { new Line("A", 1) }, stops);
            Assert.AreEqual(Cages.Outcome.Clear, result.Status);
            Assert.AreEqual(2L, result.Output.Stops[0].StacksAfter);
            Assert.AreEqual(4L, result.Output.EmptyByType["C"]);
            Assert.AreEqual(0L, result.Output.FullOnBoard);
        }

        [Test]
        public void FirstLackOfPlacesIsReportedAtEarliestStop()
        {
            var stops = new[]
            {
                new Stop("p1", Array.Empty<Line>(), new[] { new Line("A", 2) }),
                new Stop("p2", Array.Empty<Line>(), new[] { new Line("B", 2), new Line("A", 3) })
            };
            // places=3, stackLimit=2: p1 uses one stack, p2 fits B, then A fills a new stack with 2 and 1 cage is left over.
            var result = Cages.Calculate(Pallets, 3, 2, Array.Empty<Line>(), stops);
            Assert.AreEqual(Cages.Outcome.NoSpace, result.Status);
            Assert.AreEqual("p2", result.Output.BlockedStopId);
            Assert.AreEqual("A", result.Output.BlockedCageType);
            Assert.AreEqual(1L, result.Output.MissingCages);
            Assert.AreEqual(1L, result.Output.MissingPlaces);
            Assert.AreEqual(2, result.Output.Stops.Count);
        }

        [Test]
        public void GateVerdictsReturnNoResult()
        {
            var empty = Array.Empty<Line>();
            var stops = Array.Empty<Stop>();
            var unknown = Cages.Calculate(null, 1, 1, empty, stops);
            Assert.AreEqual(Cages.Outcome.Unknown, unknown.Status);
            Assert.IsNull(unknown.Output);
            var unknownBits = Cages.Calculate((CargoFit.Feature)8, 1, 1, empty, stops);
            Assert.AreEqual(Cages.Outcome.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);
            var rejected = Cages.Calculate(CargoFit.Feature.None, 1, 1, empty, stops);
            Assert.AreEqual(Cages.Outcome.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Output);
            var ok = Cages.Calculate(Pallets, 1, 1, empty, stops);
            Assert.AreEqual(Cages.Outcome.Clear, ok.Status);
            Assert.IsNotNull(ok.Output);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<Line>();
            var stops = Array.Empty<Stop>();
            Assert.Throws<ArgumentNullException>(() => Cages.Calculate(Pallets, 1, 1, null, stops));
            Assert.Throws<ArgumentNullException>(() => Cages.Calculate(Pallets, 1, 1, empty, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cages.Calculate(Pallets, -1, 1, empty, stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cages.Calculate(Pallets, 1, 0, empty, stops));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1,
                new[] { new Line(" ", 1) }, stops));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1,
                new[] { new Line("A", -1) }, stops));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 2, 1,
                new[] { new Line("A", 1), new Line("A", 1) }, stops));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1,
                new[] { new Line("A", 2) }, stops));
            Assert.Throws<ArgumentNullException>(() => Cages.Calculate(Pallets, 1, 1, empty,
                new[] { new Stop("s", null, empty) }));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1, empty,
                new[] { new Stop(" ", empty, empty) }));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1, empty,
                new[] { new Stop("s", empty, empty), new Stop("s", empty, empty) }));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1, empty,
                new[] { new Stop("s", new[] { new Line("A", 0) }, empty) }));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1, empty,
                new[] { new Stop("s", empty, new[] { new Line("A", 1), new Line("A", 1) }) }));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1,
                new[] { new Line("A", 1) },
                new[] { new Stop("s", new[] { new Line("A", 2) }, empty) }));
            Assert.Throws<ArgumentException>(() => Cages.Calculate(Pallets, 1, 1,
                new[] { new Line("A", 1) },
                new[] { new Stop("s", new[] { new Line("B", 1) }, empty) }));
        }

        [Test]
        public void RejectsOverflowOfTotals()
        {
            var empty = Array.Empty<Line>();
            var stops = Array.Empty<Stop>();
            Assert.Throws<OverflowException>(() => Cages.Calculate(Pallets, long.MaxValue, 1,
                new[] { new Line("A", long.MaxValue), new Line("B", 1) }, stops));
            Assert.Throws<OverflowException>(() => Cages.Calculate(Pallets, 2, long.MaxValue, empty,
                new[] { new Stop("s", empty, new[] { new Line("X", 1) }) }));
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var initial = new[] { new Line("A", 2), new Line("B", 1) };
            var stops = new[]
            {
                new Stop("s1", new[] { new Line("A", 1) }, new[] { new Line("A", 4) }),
                new Stop("s2", new[] { new Line("A", 1), new Line("B", 1) }, new[] { new Line("B", 3), new Line("A", 2) })
            };
            var originalInitial = initial.Clone();
            var originalStops = stops.Clone();
            var first = Cages.Calculate(Pallets, 5, 3, initial, stops);
            var second = Cages.Calculate(Pallets, 5, 3, initial, stops);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.Stops.Count, second.Output.Stops.Count);
            for (int i = 0; i < first.Output.Stops.Count; i++)
            {
                Assert.AreEqual(first.Output.Stops[i].Id, second.Output.Stops[i].Id);
                Assert.AreEqual(first.Output.Stops[i].StacksAfter, second.Output.Stops[i].StacksAfter);
                Assert.AreEqual(first.Output.Stops[i].PlacesUsedAfter, second.Output.Stops[i].PlacesUsedAfter);
                Assert.IsTrue(first.Output.Stops[i].Unloaded.SequenceEqual(second.Output.Stops[i].Unloaded));
                Assert.IsTrue(first.Output.Stops[i].PickedUp.SequenceEqual(second.Output.Stops[i].PickedUp));
            }
            Assert.IsTrue(first.Output.EmptyByType.SequenceEqual(second.Output.EmptyByType));
            Assert.AreEqual(first.Output.FullOnBoard, second.Output.FullOnBoard);
            Assert.AreEqual(originalInitial, initial);
            Assert.AreEqual(originalStops, stops);
        }
    }
}
