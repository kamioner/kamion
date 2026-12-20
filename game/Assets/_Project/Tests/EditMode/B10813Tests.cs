using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishAugerCustody;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional manifest and continuous simulation minutes.
    public class B10813Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly string[] places = { "auto", "S1", "S2", "baza" };
        readonly (string, string)[] manifest = { ("a", "baza"), ("Z", "auto") };

        [Test]
        public void SameMinuteUsesInputOrderAndOrdinalOutput()
        {
            var moves = new[] { (1440L, "Z", "auto", "S2"), (1440L, "Z", "S2", "S1"),
                (long.MaxValue, "a", "baza", "auto") };
            var result = Replay(Pallets, places, manifest, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNull(result.ErrorIndex);
            Assert.AreEqual("Z,a", string.Join(",", result.Locations.Keys));
            Assert.AreEqual("S1", result.Locations["Z"]);
            Assert.AreEqual("auto", result.Locations["a"]);
        }

        [Test]
        public void WrongStandStopsBeforeAnyFurtherTransfer()
        {
            var result = Replay(Pallets, places, manifest, new[] {
                (0L, "Z", "auto", "S1"), (0L, "Z", "S2", "baza"), (1L, "a", "baza", "S2") });
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual(2, result.Locations.Count);
            Assert.AreEqual("S1", result.Locations["Z"]);
            Assert.AreEqual("baza", result.Locations["a"]);
        }

        [Test]
        public void MissingDeclarationBlocksBeforeInputValidation()
        {
            var result = Replay(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, result.Status);
            Assert.IsNull(result.Locations);
            Assert.IsNull(result.ErrorIndex);
        }

        [Test]
        public void MissingPalletsBlocksReplay()
        {
            var result = Replay(CargoFit.Feature.Refrigeration, places, manifest, new[] {
                (0L, "Z", "auto", "S1") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, result.Status);
            Assert.IsNull(result.Locations);
        }

        [Test]
        public void InvalidManifestOrPlaces()
        {
            var empty = System.Array.Empty<(long, string, string, string)>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places,
                new[] { ("Z", "auto"), ("Z", "S1") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { (" ", "S1") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, places, new[] { ("Z", "S3") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets,
                new[] { "auto", "baza", "auto" }, manifest, empty).Status);
        }

        [Test]
        public void InvalidReferencesAndTimeAreDataErrors()
        {
            foreach (var bad in new[] { (-1L, "Z", "auto", "S1"), (0L, "z", "auto", "S1"),
                (0L, "Z", "S3", "auto"), (0L, "Z", "auto", "S3"), (0L, "Z", "auto", "auto") })
            {
                var result = Replay(Pallets, places, manifest, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.ErrorIndex);
                Assert.IsNull(result.Locations);
            }
            var reversed = Replay(Pallets, places, manifest, new[] {
                (long.MaxValue, "Z", "auto", "S1"), (0L, "Z", "S1", "auto") });
            Assert.AreEqual(Outcome.InvalidData, reversed.Status);
            Assert.AreEqual(1, reversed.ErrorIndex);
        }

        [Test]
        public void RepeatedReplayLeavesInputsUntouched()
        {
            var moves = new[] { (1L, "Z", "auto", "S1"), (2L, "Z", "S1", "baza") };
            var original = moves.ToArray();
            var first = Replay(Pallets, places, manifest, moves);
            var second = Replay(Pallets, places, manifest, moves);
            Assert.AreEqual(Outcome.Complete, second.Status);
            Assert.AreEqual("baza", second.Locations["Z"]);
            Assert.IsTrue(first.Locations.SequenceEqual(second.Locations));
            Assert.IsTrue(original.SequenceEqual(moves));
            Assert.IsTrue(manifest.SequenceEqual(new[] { ("a", "baza"), ("Z", "auto") }));
            Assert.AreEqual("auto,S1,S2,baza", string.Join(",", places));
        }
    }
}
