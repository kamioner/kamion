using System;
using NUnit.Framework;
using Game.Gameplay;
using Door = Game.Gameplay.LaneDoorRoute.Passage;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate and opening dimensions in mm.
    public class B5710Tests
    {
        private static void Expect(Feature? declared, Verdict status, int? turns, string blocked,
            params Door[] doors)
        {
            var result = LaneDoorRoute.Check(declared, 1200, 800, 1500, doors);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(turns, result.QuarterTurns);
            Assert.AreEqual(blocked, result.FirstBlockedId);
        }

        [Test]
        public void TurnBeforeFirstDoorCoversLaterNarrowDoorWithoutBay()
        {
            var doors = new[] { new Door("Z", 1200, 1500), new Door("A", 800, 1500) };
            var original = (Door[])doors.Clone();
            Expect(Feature.Pallets, Verdict.Compatible, 1, null, doors);
            Expect(Feature.Pallets, Verdict.Compatible, 1, null, doors);
            Assert.AreEqual(original, doors);
        }

        [Test]
        public void BayCannotReduceRequiredStartTurnOrForceAnother()
        {
            Expect(Feature.Pallets, Verdict.Compatible, 1, null,
                new Door("a", 800, 1500), new Door("A", 1200, 1600, true));
        }

        [Test]
        public void ExactInitialFit()
        {
            Expect(Feature.Pallets | Feature.Refrigeration, Verdict.Compatible, 0, null,
                new Door("a", 1200, 1500));
        }

        [Test]
        public void FirstWidthBlockInInputOrder()
        {
            Expect(Feature.Pallets, Verdict.Compatible, null, "Z",
                new Door("b", 900, 1500), new Door("Z", 799, 1500, true), new Door("A", 700, 1400));
        }

        [Test]
        public void CannotTipEvenInBay()
        {
            Expect(Feature.Pallets, Verdict.Compatible, null, "low",
                new Door("entry", 1200, 1500), new Door("low", 2000, 1499, true));
        }

        [Test]
        public void MaximumSquareFitsWithoutOverflow()
        {
            const int m = int.MaxValue;
            var result = LaneDoorRoute.Check(Feature.Pallets, m, m, m, new[] { new Door("x", m, m) });
            Assert.AreEqual(0, result.QuarterTurns);
        }

        [Test]
        public void UnavailableOrUnsupportedDeclarationSkipsRoute()
        {
            Expect(null, Verdict.Unknown, null, null, null);
            Expect((Feature)8, Verdict.Unknown, null, null, null);
            Expect(Feature.None, Verdict.Incompatible, null, null, null);
            Expect(Feature.LooseBulk, Verdict.Incompatible, null, null, null);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterBlock()
        {
            var d = new Door("x", 1, 1);
            Assert.Throws<ArgumentNullException>(() => LaneDoorRoute.Check(Feature.Pallets, 1, 1, 1, null));
            Assert.Throws<ArgumentException>(() => LaneDoorRoute.Check(Feature.Pallets, 1, 1, 1, Array.Empty<Door>()));
            foreach (var bad in new[] { d, new Door(null, 1, 1), new Door(" ", 1, 1) })
                Assert.Throws<ArgumentException>(() => LaneDoorRoute.Check(Feature.Pallets, 2, 2, 2, new[] { d, bad }));
        }

        [Test]
        public void InvalidDimensions()
        {
            var doors = new[] { new Door("x", 1, 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => LaneDoorRoute.Check(Feature.Pallets, 0, 1, 1, doors));
            Assert.Throws<ArgumentOutOfRangeException>(() => LaneDoorRoute.Check(Feature.Pallets, 1, -1, 1, doors));
            Assert.Throws<ArgumentOutOfRangeException>(() => LaneDoorRoute.Check(Feature.Pallets, 1, 1, int.MinValue, doors));
            foreach (var bad in new[] { new Door("x", 0, 1), new Door("x", 1, -1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => LaneDoorRoute.Check(Feature.Pallets, 1, 1, 1, new[] { bad }));
        }
    }
}
