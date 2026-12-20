using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryTimerCustody;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament journal.
    public class B10213Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly string[] places = { "auto", "tor1", "tor2", "baza" };
        readonly (string, string)[] start = { ("a", "auto"), ("Z", "baza") };

        [Test]
        public void SameMinuteAndRepeat()
        {
            var moves = new[] {
                (1439L, "a", "auto", "tor2"), (1439L, "a", "tor2", "tor1"),
                (long.MaxValue, "Z", "baza", "auto")
            };
            var first = Replay(Pallets, places, start, moves);
            var second = Replay(Pallets, places, start, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Completed, first.Status);
            Assert.IsNull(first.ErrorIndex);
            Assert.AreEqual("Z,a", string.Join(",", first.Locations.Keys));
            Assert.AreEqual("auto,tor1", string.Join(",", first.Locations.Values));
            Assert.AreEqual(first.Status, second.Status);
            Assert.IsTrue(first.Locations.SequenceEqual(second.Locations));
            Assert.AreEqual(("a", "auto"), start[0]);
            Assert.AreEqual((1439L, "a", "auto", "tor2"), moves[0]);
        }

        [Test]
        public void WrongLaneStopsBeforeLaterMoves()
        {
            var result = Replay(Pallets, places, start, new[] {
                (1L, "a", "auto", "tor1"), (1L, "a", "tor2", "baza"),
                (2L, "Z", "baza", "auto")
            });
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual("tor1", result.Locations["a"]);
            Assert.AreEqual("baza", result.Locations["Z"]);
        }

        [Test]
        public void InvalidInput()
        {
            var empty = System.Array.Empty<(long, string, string, string)>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { start[0], start[0] }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { (" ", "auto") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start, new[] { (-1L, "a", "auto", "tor1") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start, new[] { (0L, "A", "auto", "tor1") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start, new[] { (0L, "a", "auto", "tor3") }).Status);
            var result = Replay(Pallets, places, start, new[] {
                (2L, "a", "auto", "tor1"), (1L, "a", "tor1", "auto")
            });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.IsNull(result.Locations);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Replay(null, null, null, null);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(unknown.Locations);
            Assert.IsNull(incompatible.Locations);
        }
    }
}
