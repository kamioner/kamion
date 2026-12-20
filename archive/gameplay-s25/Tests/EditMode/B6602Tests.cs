using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DomeHall;

namespace Game.Tests.EditMode
{
    public class B6602Tests
    {
        // WORKING_VALUE: synthetic dimensions in mm and local hall IDs.
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        private static Hall Room(string id, int w = 6000, int l = 6000, int h = 3000, bool free = true)
            => new Hall(id, w, l, h, free);

        private static Selection Find(params Hall[] rooms)
            => Choose(P, 5000, 500, 3000, rooms).Result;

        [Test]
        public void SmallestFreeAreaWinsAtExactClearance()
        {
            var result = Choose(P | CargoFit.Feature.LooseBulk, 5000, 500, 3000,
                new[] { Room("A", 6001), Room("B", free: false), Room("C") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual("C", result.Result.Winner.Value.Id);
            Assert.AreEqual(36000000L, result.Result.Winner.Value.AreaMm2);
            Assert.AreEqual(1, result.Result.Rejected.Count);
            Assert.AreEqual(("B", Reason.Occupied), result.Result.Rejected[0]);
        }

        [Test]
        public void MillimetreShortfallsAndCombinedReasonsFollowInputOrder()
        {
            var r = Find(Room("Z", 5999), Room("C", l: 5999), Room("A", h: 2999),
                Room("B", 5999, 5999, 2999, false));
            Assert.IsNull(r.Winner);
            Assert.AreEqual(4, r.Rejected.Count);
            Assert.AreEqual(("Z", Reason.TooNarrow), r.Rejected[0]);
            Assert.AreEqual(("C", Reason.TooShort), r.Rejected[1]);
            Assert.AreEqual(("A", Reason.LowCeiling), r.Rejected[2]);
            Assert.AreEqual(("B", Reason.Occupied | Reason.TooNarrow |
                Reason.TooShort | Reason.LowCeiling), r.Rejected[3]);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutSortingInput()
        {
            var rooms = new[] { Room("a", 7000), Room("Z", l: 7000) };
            Assert.AreEqual("Z", Find(rooms).Winner.Value.Id);
            Assert.AreEqual("Z", Find(rooms).Winner.Value.Id);
            Assert.AreEqual("a", rooms[0].Id);
            Assert.AreEqual("Z", Find(rooms[1], rooms[0]).Winner.Value.Id);
        }

        [Test]
        public void EmptyInventoryIsFeasibleToEvaluate()
        {
            var r = Find();
            Assert.IsNull(r.Winner);
            Assert.AreEqual(0, r.Rejected.Count);
        }

        [Test]
        public void SpanAndAreaUseWideArithmetic()
        {
            const int max = int.MaxValue;
            var huge = Room("huge", max, max);
            Assert.AreEqual(4611686014132420609L, huge.AreaMm2);
            Assert.AreEqual("small", Find(huge, Room("small")).Winner.Value.Id);
            Assert.IsNull(Choose(P, max, max, 1, new[] { huge }).Result.Winner);
            Assert.AreEqual("huge", Choose(P, max, 0, 1, new[] { huge }).Result.Winner.Value.Id);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var unknown = Choose(null, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var bad = Choose((CargoFit.Feature)128, 1, 0, 1, new[] { Room("A") });
            Assert.AreEqual(CargoFit.Verdict.Unknown, bad.Status);
            Assert.IsNull(bad.Result);
            var missing = Choose(CargoFit.Feature.Refrigeration, 1, 0, 1, new[] { Room("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void InvalidDefinitionsFailEvenAfterMatch()
        {
            Assert.Throws<ArgumentNullException>(() => Find(null));
            Assert.Throws<ArgumentException>(() => Find(default(Hall)));
            Assert.Throws<ArgumentException>(() => Find(Room(" ")));
            Assert.Throws<ArgumentException>(() => Find(Room(" A")));
            Assert.Throws<ArgumentException>(() => Find(Room("A"), Room("A", free: false)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Room("A", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Room("A", l: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Room("A", h: 0)));
        }

        [Test]
        public void InvalidDomeParametersFail()
        {
            var rooms = new[] { Room("A") };
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(P, 0, 0, 1, rooms));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(P, 1, -1, 1, rooms));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(P, 1, 0, 0, rooms));
        }
    }
}
