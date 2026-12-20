using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingLensCustody;

namespace Game.Tests.EditMode
{
    public class B10713Tests
    {
        // WORKING_VALUE: fictional locations, inventory and minutes.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly string[] sites = { "car", "B", "A", "base" };
        private readonly Item[] items =
        {
            new Item("z", Kind.LensCap, "car"),
            new Item("a", Kind.RainFilter, "B"),
            new Item("Z", Kind.LensCap, "base")
        };
        private readonly Transfer[] moves =
        {
            new Transfer(1440, "z", "car", "B"),
            new Transfer(1440, "z", "B", "A"),
            new Transfer(long.MaxValue, "a", "B", "base")
        };

        [Test]
        public void ReplayInInputOrderAcrossMidnight()
        {
            var result = Replay(Pallets, sites, items, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.IsNull(result.ErrorIndex);
            Assert.AreEqual("Z,a,z", string.Join(",", result.State.Keys));
            Assert.AreEqual(items[2], result.State["Z"]);
            Assert.AreEqual(new Item("a", Kind.RainFilter, "base"), result.State["a"]);
            Assert.AreEqual(new Item("z", Kind.LensCap, "A"), result.State["z"]);
        }

        [Test]
        public void StopAtFirstTowerWithoutCap()
        {
            var result = Replay(Pallets, sites, items, new[]
            {
                moves[0], new Transfer(1440, "z", "A", "base"), moves[1], moves[2]
            });
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual(3, result.State.Count);
            Assert.AreEqual("B", result.State["z"].Location);
            Assert.AreEqual(items[1], result.State["a"]);
            Assert.AreEqual(items[2], result.State["Z"]);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Replay(null, null, null, null);
            var blocked = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.State);
            Assert.IsNull(unknown.ErrorIndex);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.State);
            Assert.IsNull(blocked.ErrorIndex);
        }

        [Test]
        public void RejectInvalidManifestAndSites()
        {
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, items, moves).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "A", "A" }, new Item[0], new Transfer[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, sites, new[] { items[0], items[0] }, new Transfer[0]).Status);
            foreach (var item in new[]
            {
                new Item(" ", Kind.LensCap, "A"), new Item("z", (Kind)99, "A"),
                new Item("z", Kind.RainFilter, "missing")
            })
                Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, sites, new[] { item }, new Transfer[0]).Status);
        }

        [Test]
        public void RejectMalformedLog()
        {
            foreach (var move in new[]
            {
                new Transfer(-1, "z", "B", "A"), new Transfer(1439, "z", "B", "A"),
                new Transfer(1440, null, "B", "A"), new Transfer(1440, "x", "B", "A"),
                new Transfer(1440, "z", "X", "A"), new Transfer(1440, "z", "B", "X"),
                new Transfer(1440, "z", "B", "B")
            })
            {
                var result = Replay(Pallets, sites, items, new[] { moves[0], move });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.ErrorIndex);
                Assert.IsNull(result.State);
            }
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, sites, items,
                new[] { new Transfer(-1, "z", "car", "A") }).Status);
        }

        [Test]
        public void RepeatWithoutChangingInputs()
        {
            var originalItems = items.ToArray();
            var originalMoves = moves.ToArray();
            var originalSites = sites.ToArray();
            var first = Replay(Pallets, sites, items, moves);
            var second = Replay(Pallets, sites, items, moves);
            Assert.AreEqual(first.State.ToArray(), second.State.ToArray());
            Assert.AreEqual(originalItems, items);
            Assert.AreEqual(originalMoves, moves);
            Assert.AreEqual(originalSites, sites);
        }
    }
}
