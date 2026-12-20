using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsScoreLedCustody;

namespace Game.Tests.EditMode
{
    public class B11113Tests
    {
        // WORKING_VALUE: fictional tournament manifest and handovers.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly string[] places = { "auto", "baza", "S1", "S2" };
        readonly (string, string)[] boards = { ("a", "auto"), ("Z", "baza") };

        [Test]
        public void SameMinuteAndMidnightPreserveInputOrder()
        {
            var moves = new[] { (1439L, "a", "auto", "S1"), (1439L, "a", "S1", "S2"),
                (1440L, "Z", "baza", "auto"), (long.MaxValue, "a", "S2", "baza") };
            var (fit, result) = Replay(Pallets, places, boards, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNull(result.ErrorIndex);
            Assert.AreEqual("Z,a", string.Join(",", result.Locations.Keys));
            Assert.AreEqual("auto", result.Locations["Z"]);
            Assert.AreEqual("baza", result.Locations["a"]);
        }

        [Test]
        public void StationNeverHeldBoardStopsBeforeLaterMoves()
        {
            var moves = new[] { (0L, "a", "auto", "S1"), (0L, "a", "S2", "baza"),
                (1L, "Z", "baza", "auto"), (2L, "a", "auto", "S2") };
            var result = Replay(Pallets, places, boards, moves).Result;
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual(2, result.Locations.Count);
            Assert.AreEqual("S1", result.Locations["a"]);
            Assert.AreEqual("baza", result.Locations["Z"]);
        }

        [Test]
        public void InvalidSetup()
        {
            var empty = new (long, string, string, string)[0];
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, boards, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "auto", "baza", "auto" }, boards, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { (" ", "auto") }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { ("a", "X") }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { ("a", "auto"), ("a", "S1") }, empty).Result.Status);
        }

        [Test]
        public void InvalidTransfers()
        {
            foreach (var bad in new[] { (-1L, "a", "S1", "auto"), (4L, "a", "S1", "auto"),
                (5L, "A", "S1", "auto"), (5L, "a", "X", "auto"),
                (5L, "a", "S1", null), (5L, "a", "S1", "S1") })
            {
                var result = Replay(Pallets, places, boards, new[] { (5L, "a", "auto", "S1"), bad }).Result;
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.ErrorIndex);
                Assert.IsNull(result.Locations);
            }
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Replay(null, null, null, null);
            var blocked = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var moves = new[] { (7L, "a", "auto", "S2"), (7L, "a", "S2", "S1") };
            var first = Replay(Pallets, places, boards, moves).Result;
            var second = Replay(Pallets, places, boards, moves).Result;
            Assert.AreEqual(Outcome.Complete, second.Status);
            Assert.IsTrue(first.Locations.SequenceEqual(second.Locations));
            Assert.IsTrue(boards.SequenceEqual(new[] { ("a", "auto"), ("Z", "baza") }));
            Assert.IsTrue(moves.SequenceEqual(new[] { (7L, "a", "auto", "S2"), (7L, "a", "S2", "S1") }));
            Assert.AreEqual("auto,baza,S1,S2", string.Join(",", places));
        }
    }
}
