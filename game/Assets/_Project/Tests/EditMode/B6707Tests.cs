using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingDoorPassage;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B6707Tests
    {
        // WORKING_VALUE: synthetic dimensions and clearances in mm.
        private static readonly Crate Box = new Crate(900, 600, 1500);
        private static readonly Door Entry = new Door("Z", 940, 1510);

        [Test]
        public void ExactFitKeepsInitialOrientation()
        {
            var trip = Check(Feature.Pallets | Feature.Refrigeration, Box, new[] { Entry }, 20, 10);
            Assert.AreEqual(Verdict.Compatible, trip.Status);
            Assert.AreEqual(Outcome.Straight, trip.Result.Value.Outcome);
            Assert.IsNull(trip.Result.Value.BlockingDoorId);
            Assert.AreEqual(Outcome.Straight, Check(Feature.Pallets, Box,
                new[] { new Door("a", 900, 1500) }, 0, 0).Result.Value.Outcome);
        }

        [Test]
        public void LastDoorRequiresRotationBeforeEntry()
        {
            var route = new[] { Entry, new Door("z", 640, 1510) };
            for (int i = 0; i < 2; i++)
            {
                var result = Check(Feature.Pallets, Box, route, 20, 10).Result.Value;
                Assert.AreEqual(Outcome.RotateBeforeEntry, result.Outcome);
                Assert.IsNull(result.BlockingDoorId);
            }
            CollectionAssert.AreEqual(new[] { Entry, new Door("z", 640, 1510) }, route);
        }

        [Test]
        public void OneMillimetreShortAtTopCannotBeFixedByTurning()
        {
            var route = new[] { Entry, new Door("B", 640, 1509) };
            var result = Check(Feature.Pallets, Box, route, 20, 10).Result.Value;
            Assert.AreEqual(Outcome.TooLow, result.Outcome);
            Assert.AreEqual("B", result.BlockingDoorId);
        }

        [Test]
        public void BothSidesCountAndFirstBlockerFollowsRouteOrder()
        {
            var route = new[] { new Door("Z", 639, 1510), new Door("A", 940, 1509) };
            var result = Check(Feature.Pallets, Box, route, 20, 10).Result.Value;
            Assert.AreEqual(Outcome.TooNarrow, result.Outcome);
            Assert.AreEqual("Z", result.BlockingDoorId);
        }

        [Test]
        public void CargoVerdictPrecedesGeometry()
        {
            void Skip(Feature? declared, Verdict expected)
            {
                var trip = Check(declared, default, null, -1, -1);
                Assert.AreEqual(expected, trip.Status);
                Assert.IsNull(trip.Result);
            }
            Skip(null, Verdict.Unknown);
            Skip((Feature)8, Verdict.Unknown);
            Skip(Feature.None, Verdict.Incompatible);
            Skip(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void InvalidRouteEvenAfterObstruction()
        {
            void Validate(params Door[] doors) => Check(Feature.Pallets, Box, doors, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Validate(null));
            Assert.Throws<ArgumentException>(() => Validate());
            Assert.Throws<ArgumentException>(() => Validate(new Door(" ", 1, 1)));
            Assert.Throws<ArgumentException>(() => Validate(new Door("Z", 1, 1), Entry));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Door("A", 0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Door("A", 1, -1)));
        }

        [Test]
        public void InvalidCrateOrClearances()
        {
            var route = new[] { Entry };
            void Validate(Crate box, int side, int top) => Check(Feature.Pallets, box, route, side, top);
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Crate(0, 1, 1), 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Crate(1, -1, 1), 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Crate(1, 1, 0), 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(Box, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(Box, 0, -1));
        }

        [Test]
        public void RequiredDimensionsDoNotWrap()
        {
            const int max = int.MaxValue;
            var route = new[] { new Door("A", max, max) };
            Assert.AreEqual(Outcome.TooNarrow, Check(Feature.Pallets, Box, route, max, 0).Result.Value.Outcome);
            Assert.AreEqual(Outcome.TooLow, Check(Feature.Pallets, Box, route, 0, max).Result.Value.Outcome);
        }
    }
}
