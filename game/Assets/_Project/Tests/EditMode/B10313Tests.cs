using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketHeaterCustody;

namespace Game.Tests.EditMode
{
    // B-10313: fikcyjny dziennik jarmarku, minuty i ID WORKING_VALUE.
    public sealed class B10313Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly string[] places = { "auto", "stoisko-A", "stoisko-B", "baza" };
        readonly ManifestEntry[] start =
        {
            new ManifestEntry("G1", "auto"),
            new ManifestEntry("G2", "baza"),
            new ManifestEntry("g3", "stoisko-B")
        };

        [Test]
        public void TypicalExactResultAfterSameMinuteHandovers()
        {
            var moves = new[]
            {
                new Transfer(1439L, "G1", "auto", "stoisko-A"),
                new Transfer(1439L, "G1", "stoisko-A", "stoisko-B"),
                new Transfer(long.MaxValue, "G2", "baza", "auto")
            };
            var result = Replay(Pallets, places, start, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.IsNull(result.ErrorIndex);
            Assert.AreEqual("G1,G2,g3", string.Join(",", result.Locations.Keys));
            Assert.AreEqual("stoisko-B,auto,stoisko-B", string.Join(",", result.Locations.Values));
            Assert.AreEqual("G1", start[0].HeaterId);
            Assert.AreEqual("auto", start[0].LocationId);
            Assert.AreEqual(1439L, moves[0].Minute);
            Assert.AreEqual("stoisko-A", moves[0].ToId);
        }

        [Test]
        public void TransferFromStallWithoutHeaterStopsReplay()
        {
            var result = Replay(Pallets, places, start, new[]
            {
                new Transfer(1L, "G1", "auto", "stoisko-A"),
                new Transfer(1L, "G1", "stoisko-B", "baza"),
                new Transfer(2L, "G2", "baza", "auto")
            });
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual("stoisko-A", result.Locations["G1"]);
            Assert.AreEqual("baza", result.Locations["G2"]);
            Assert.AreEqual("stoisko-B", result.Locations["g3"]);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndTimeReversal()
        {
            var empty = System.Array.Empty<Transfer>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places,
                new[] { start[0], start[0] }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places,
                new[] { new ManifestEntry(" ", "auto") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places,
                new[] { new ManifestEntry(" G1", "auto") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places,
                new[] { new ManifestEntry("G1", "brak") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "auto", "auto" },
                start, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, start, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start, null).Status);

            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start,
                new[] { new Transfer(-1L, "G1", "auto", "stoisko-A") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start,
                new[] { new Transfer(0L, "GX", "auto", "stoisko-A") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start,
                new[] { new Transfer(0L, "G1", "auto", "stoisko-C") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, start,
                new[] { new Transfer(0L, "G1", "auto", "auto") }).Status);

            var back = Replay(Pallets, places, start, new[]
            {
                new Transfer(2L, "G1", "auto", "stoisko-A"),
                new Transfer(1L, "G1", "stoisko-A", "auto")
            });
            Assert.AreEqual(Outcome.InvalidData, back.Status);
            Assert.AreEqual(1, back.ErrorIndex);
            Assert.IsNull(back.Locations);
        }

        [Test]
        public void CargoFitThreeVerdictsPrecedeValidation()
        {
            var unknown = Replay(null, null, null, null);
            var unknownBit = Replay((CargoFit.Feature)8, null, null, null);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null);
            var refrigeration = Replay(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(unknown.Locations);
            Assert.IsNull(incompatible.Locations);

            var compatible = Replay(Pallets, places, start, System.Array.Empty<Transfer>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Completed, compatible.Status);
            Assert.AreEqual("auto", compatible.Locations["G1"]);
        }

        [Test]
        public void ReplayIsRepeatableAndDoesNotMutateInput()
        {
            var moves = new[]
            {
                new Transfer(0L, "G1", "auto", "stoisko-A"),
                new Transfer(0L, "G1", "stoisko-A", "baza"),
                new Transfer(long.MaxValue, "G2", "baza", "stoisko-B")
            };
            var originalMoves = moves.ToArray();
            var originalStart = start.ToArray();
            Result first = null;
            for (int i = 0; i < 2; i++)
            {
                var result = Replay(Pallets, places, start, moves);
                Assert.AreEqual(Outcome.Completed, result.Status);
                Assert.AreEqual("baza,stoisko-B,stoisko-B", string.Join(",", result.Locations.Values));
                if (first == null) first = result;
                else
                {
                    Assert.AreEqual(first.Status, result.Status);
                    Assert.IsTrue(first.Locations.SequenceEqual(result.Locations));
                }
            }
            Assert.IsTrue(originalMoves.SequenceEqual(moves));
            Assert.AreEqual(originalStart[0].HeaterId, start[0].HeaterId);
            Assert.AreEqual(originalStart[1].LocationId, start[1].LocationId);
            Assert.AreEqual("auto,stoisko-A,stoisko-B,baza", string.Join(",", places));
        }

        [Test]
        public void EmptyManifestCompletesWithoutTransfers()
        {
            var result = Replay(Pallets, places, System.Array.Empty<ManifestEntry>(),
                System.Array.Empty<Transfer>());
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(0, result.Locations.Count);
        }
    }
}
