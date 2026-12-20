using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassMetronomeCustody;

namespace Game.Tests.EditMode
{
    public sealed class B10913Tests
    {
        // WORKING_VALUE — fictional festival manifest and simulation minutes.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly string[] places = { "auto", "A", "B", "baza" };
        private readonly (string, Instrument, string)[] manifest =
        {
            ("m", Instrument.Metronome, "auto"),
            ("K", Instrument.ReferenceFork, "baza"),
            ("M", Instrument.Metronome, "B")
        };

        [Test]
        public void ReplayKeepsSameMinuteOrderAndReturnsOrdinalSnapshot()
        {
            var moves = new[]
            {
                (1439L, "m", "auto", "B"),
                (1439L, "m", "B", "A"),
                (1440L, "K", "baza", "auto"),
                (long.MaxValue, "K", "auto", "B")
            };
            var original = moves.ToArray();
            var items = manifest.ToArray();
            var ids = places.ToArray();
            var first = Replay(Pallets, places, manifest, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Verdict);
            Assert.AreEqual(Outcome.Completed, first.Result.Status);
            Assert.IsNull(first.Result.ErrorIndex);
            Assert.AreEqual(new[] { "K", "M", "m" }, first.Result.Locations.Keys.ToArray());
            Assert.AreEqual(new[] { "B", "B", "A" }, first.Result.Locations.Values.ToArray());
            var again = Replay(Pallets, places, manifest, moves);
            Assert.AreEqual(first.Result.Locations.ToArray(), again.Result.Locations.ToArray());
            Assert.AreEqual(original, moves);
            Assert.AreEqual(items, manifest);
            Assert.AreEqual(ids, places);
        }

        [Test]
        public void StageWithoutMetronomeStopsReplayBeforeAnyFurtherChanges()
        {
            var result = Replay(Pallets, places, manifest, new[]
            {
                (0L, "m", "auto", "A"),
                (0L, "m", "B", "baza"),
                (1L, "K", "baza", "auto"),
                (2L, "m", "B", "auto")
            }).Result;
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual(new[] { "baza", "B", "A" }, result.Locations.Values.ToArray());
        }

        [Test]
        public void CargoFitGatesBeforeValidation()
        {
            var unknown = Replay(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var missing = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void RejectsInvalidManifestAndRegistry()
        {
            var empty = Array.Empty<(long, string, string, string)>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, null, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { manifest[0], manifest[0] }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { (" ", Instrument.Metronome, "A") }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { ("x", (Instrument)99, "A") }, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "auto", "B" }, manifest, empty).Result.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places.Concat(places).ToArray(), manifest, empty).Result.Status);
        }

        [Test]
        public void RejectsInvalidTimesReferencesAndSelfTransfers()
        {
            foreach (var move in new[]
            {
                (long.MinValue, "m", "A", "B"), (4L, "m", "A", "B"),
                (5L, "x", "A", "B"), (5L, null, "A", "B"),
                (5L, "m", "a", "B"), (5L, "m", "A", "x"), (5L, "m", "A", "A")
            })
            {
                var result = Replay(Pallets, places, manifest, new[] { (5L, "m", "auto", "A"), move }).Result;
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.ErrorIndex);
                Assert.IsNull(result.Locations);
            }
        }
    }
}
