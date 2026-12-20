using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VolleyballWhistleCustody;

namespace Game.Tests.EditMode
{
    public class B9812Tests
    {
        // WORKING_VALUE: fictional tournament.
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private readonly string[] places = { "car", "base", "hall1", "hall2" };
        private readonly (string, string)[] start = { ("b", "base"), ("A", "car"), ("Z", "hall2") };

        [Test]
        public void ReplayIsRepeatableAndPreservesInputs()
        {
            var moves = new[] { (0L, "A", "car", "hall1"), (0L, "A", "hall1", "base"),
                (long.MaxValue, "b", "base", "hall2") };
            var original = moves.ToArray();
            for (int i = 0; i < 2; i++)
            {
                var r = Replay(Load, places, start, moves);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
                Assert.AreEqual(Outcome.Completed, r.Status);
                Assert.AreEqual(null, r.ErrorIndex);
                Assert.AreEqual("A,Z,b", string.Join(",", r.Locations.Keys));
                Assert.AreEqual("base,hall2,hall2", string.Join(",", r.Locations.Values));
            }
            Assert.IsTrue(original.SequenceEqual(moves));
            Assert.IsTrue(start.SequenceEqual(new[] { ("b", "base"), ("A", "car"), ("Z", "hall2") }));
            Assert.AreEqual("car,base,hall1,hall2", string.Join(",", places));
        }

        [Test]
        public void SecondSenderInSameMinuteIsWrong()
        {
            var r = Replay(Load, places, start, new[] {
                (17L, "A", "car", "hall1"), (17L, "A", "car", "base") });
            Assert.AreEqual(Outcome.SenderMismatch, r.Status);
            Assert.AreEqual(1, r.ErrorIndex);
            Assert.AreEqual("hall1", r.Locations["A"]);
            Assert.AreEqual("base", r.Locations["b"]);
            Assert.AreEqual("hall2", r.Locations["Z"]);
        }

        [Test]
        public void FirstMismatchStopsReplay()
        {
            var r = Replay(Load, places, start, new[] {
                (1L, "b", "car", "hall1"), (2L, "A", "car", "base") });
            Assert.AreEqual(0, r.ErrorIndex);
            Assert.AreEqual("car", r.Locations["A"]);
            Assert.AreEqual("base", r.Locations["b"]);
        }

        [Test]
        public void InvalidRegistryAndManifest()
        {
            var empty = System.Array.Empty<(long, string, string, string)>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Load, null, start, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Load, new[] { "car", "car" },
                new[] { ("A", "car") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Load, places,
                new[] { ("A", "car"), ("A", "base") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Load, places, new[] { (" ", "car") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Load, places, new[] { ("A", "missing") }, empty).Status);
        }

        [Test]
        public void InvalidTimeOrReference()
        {
            foreach (var bad in new[] { (-1L, "A", "car", "base"), (1L, "a", "car", "base"),
                (1L, "A", "X", "base"), (1L, "A", "car", "X"), (1L, "A", "car", "car") })
            {
                var r = Replay(Load, places, start, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.AreEqual(0, r.ErrorIndex);
                Assert.AreEqual(null, r.Locations);
            }
            var back = Replay(Load, places, start, new[] {
                (2L, "A", "car", "base"), (1L, "A", "base", "car") });
            Assert.AreEqual(Outcome.InvalidData, back.Status);
            Assert.AreEqual(1, back.ErrorIndex);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Replay(null, null, null, null);
            var missing = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, missing.Status);
            Assert.AreEqual(null, unknown.Locations);
            Assert.AreEqual(null, missing.Locations);
        }
    }
}
