using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using ManifestEntry = Game.Gameplay.HandballTimerCustody.ManifestEntry;
using Outcome = Game.Gameplay.HandballTimerCustody.Outcome;
using Transfer = Game.Gameplay.HandballTimerCustody.Transfer;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament stopwatch custody (WORKING_VALUE).
    // Times are continuous whole simulation minutes.
    public sealed class B10113Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static readonly string[] Places =
        {
            "auto", "baza", "hala-Bialystok", "hala-Lomza", "hala-Suwalki"
        };

        private static ManifestEntry[] TypicalManifest() => new[]
        {
            new ManifestEntry("ST-B", "baza"),
            new ManifestEntry("ST-A", "auto"),
            new ManifestEntry("st-c", "hala-Bialystok")
        };

        private static Transfer[] TypicalTransfers() => new[]
        {
            new Transfer(30L, "ST-A", "auto", "hala-Suwalki"),
            new Transfer(30L, "ST-B", "baza", "auto"),
            new Transfer(75L, "ST-A", "hala-Suwalki", "hala-Lomza"),
            new Transfer(120L, "st-c", "hala-Bialystok", "baza"),
            new Transfer(180L, "ST-B", "auto", "hala-Bialystok"),
            new Transfer(long.MaxValue, "ST-A", "hala-Lomza", "baza")
        };

        private static void AssertLocations(
            HandballTimerCustody.Result result,
            string a, string b, string c)
        {
            Assert.IsNotNull(result.Locations);
            Assert.AreEqual(3, result.Locations.Count);
            CollectionAssert.AreEqual(new[] { "ST-A", "ST-B", "st-c" }, Keys(result.Locations));
            Assert.AreEqual(a, result.Locations["ST-A"]);
            Assert.AreEqual(b, result.Locations["ST-B"]);
            Assert.AreEqual(c, result.Locations["st-c"]);
        }

        private static string[] Keys(IReadOnlyDictionary<string, string> locations)
        {
            var keys = new string[locations.Count];
            int i = 0;
            foreach (var pair in locations)
                keys[i++] = pair.Key;
            return keys;
        }

        [Test]
        public void TypicalReplayTracksTimersAcrossVehicleHallsAndBase()
        {
            var result = HandballTimerCustody.Replay(
                Pallets, Places, TypicalManifest(), TypicalTransfers());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.IsNull(result.ErrorIndex);
            Assert.IsTrue(result.HasResult);
            AssertLocations(result, "baza", "hala-Bialystok", "baza");
        }

        [Test]
        public void EdgeHallWithoutTimerStopsAtFirstMismatch()
        {
            // Próba graniczna: przekazanie od hali, która nie posiada stopera.
            var manifest = new[]
            {
                new ManifestEntry("ST-A", "auto"),
                new ManifestEntry("ST-B", "hala-Lomza")
            };
            var transfers = new[]
            {
                new Transfer(12L, "ST-A", "hala-Lomza", "baza"),
                new Transfer(20L, "ST-B", "hala-Lomza", "auto")
            };

            var result = HandballTimerCustody.Replay(Pallets, Places, manifest, transfers);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(0, result.ErrorIndex);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(2, result.Locations.Count);
            CollectionAssert.AreEqual(new[] { "ST-A", "ST-B" }, Keys(result.Locations));
            Assert.AreEqual("auto", result.Locations["ST-A"]);
            Assert.AreEqual("hala-Lomza", result.Locations["ST-B"]);
        }

        [Test]
        public void SameMinuteKeepsInputOrderAndUnknownIdReturnsLastState()
        {
            var sameMinute = HandballTimerCustody.Replay(Pallets, Places, TypicalManifest(), new[]
            {
                new Transfer(17L, "ST-A", "auto", "hala-Suwalki"),
                new Transfer(17L, "ST-A", "auto", "baza")
            });
            Assert.AreEqual(Outcome.SenderMismatch, sameMinute.Status);
            Assert.AreEqual(1, sameMinute.ErrorIndex);
            AssertLocations(sameMinute, "hala-Suwalki", "baza", "hala-Bialystok");

            var unknown = HandballTimerCustody.Replay(Pallets, Places, TypicalManifest(), new[]
            {
                new Transfer(8L, "ST-A", "auto", "hala-Lomza"),
                new Transfer(9L, "ST-X", "hala-Lomza", "baza"),
                new Transfer(10L, "ST-B", "baza", "auto")
            });
            Assert.AreEqual(Outcome.UnknownId, unknown.Status);
            Assert.AreEqual(1, unknown.ErrorIndex);
            AssertLocations(unknown, "hala-Lomza", "baza", "hala-Bialystok");

            var unknownPlace = HandballTimerCustody.Replay(Pallets, Places, TypicalManifest(), new[]
            {
                new Transfer(8L, "ST-B", "baza", "auto"),
                new Transfer(9L, "ST-A", "auto", "hala-Grajewo")
            });
            Assert.AreEqual(Outcome.UnknownId, unknownPlace.Status);
            Assert.AreEqual(1, unknownPlace.ErrorIndex);
            AssertLocations(unknownPlace, "auto", "auto", "hala-Bialystok");
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = HandballTimerCustody.Replay(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownNull.Status);
            Assert.IsNull(unknownNull.ErrorIndex);
            Assert.IsNull(unknownNull.Locations);
            Assert.IsFalse(unknownNull.HasResult);

            var unknownFlag = HandballTimerCustody.Replay((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownFlag.Status);
            Assert.IsFalse(unknownFlag.HasResult);

            var none = HandballTimerCustody.Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Fit);
            Assert.AreEqual(Outcome.Blocked, none.Status);
            Assert.IsNull(none.Locations);
            Assert.IsFalse(none.HasResult);

            var refrigeration = HandballTimerCustody.Replay(
                CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.Fit);
            Assert.AreEqual(Outcome.Blocked, refrigeration.Status);
            Assert.IsFalse(refrigeration.HasResult);

            var compatible = HandballTimerCustody.Replay(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<string>(),
                Array.Empty<ManifestEntry>(),
                Array.Empty<Transfer>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Completed, compatible.Status);
            Assert.IsTrue(compatible.HasResult);
            Assert.AreEqual(0, compatible.Locations.Count);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndTimeGoingBackwards()
        {
            var empty = Array.Empty<Transfer>();
            var manifest = TypicalManifest();

            AssertInvalid(HandballTimerCustody.Replay(Pallets, null, manifest, empty));
            AssertInvalid(HandballTimerCustody.Replay(Pallets, Places, null, empty));
            AssertInvalid(HandballTimerCustody.Replay(Pallets, Places, manifest, null));
            AssertInvalid(HandballTimerCustody.Replay(
                Pallets, new[] { "auto", "auto" }, manifest, empty));
            AssertInvalid(HandballTimerCustody.Replay(
                Pallets, new[] { "auto", " " }, manifest, empty));
            AssertInvalid(HandballTimerCustody.Replay(
                Pallets, Places,
                new[] { new ManifestEntry("ST-A", "auto"), new ManifestEntry("ST-A", "baza") },
                empty));
            AssertInvalid(HandballTimerCustody.Replay(
                Pallets, Places, new[] { new ManifestEntry(" ST-A", "auto") }, empty));
            AssertInvalid(HandballTimerCustody.Replay(
                Pallets, Places, new[] { new ManifestEntry("ST-A", "hala-Grajewo") }, empty));

            var negative = HandballTimerCustody.Replay(Pallets, Places, manifest, new[]
            {
                new Transfer(-1L, "ST-A", "auto", "baza")
            });
            AssertInvalid(negative, 0);

            var backwards = HandballTimerCustody.Replay(Pallets, Places, manifest, new[]
            {
                new Transfer(4L, "ST-A", "auto", "hala-Lomza"),
                new Transfer(3L, "ST-A", "hala-Lomza", "baza")
            });
            AssertInvalid(backwards, 1);
            Assert.AreEqual("hala-Lomza", backwards.Locations["ST-A"]);

            var samePlace = HandballTimerCustody.Replay(Pallets, Places, manifest, new[]
            {
                new Transfer(1L, "ST-A", "auto", "auto")
            });
            AssertInvalid(samePlace, 0);

            var blankTimer = HandballTimerCustody.Replay(Pallets, Places, manifest, new[]
            {
                new Transfer(1L, " ", "auto", "baza")
            });
            AssertInvalid(blankTimer, 0);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var places = (string[])Places.Clone();
            var manifest = TypicalManifest();
            var transfers = TypicalTransfers();
            var placesBefore = (string[])places.Clone();
            var manifestBefore = (ManifestEntry[])manifest.Clone();
            var transfersBefore = (Transfer[])transfers.Clone();

            var first = HandballTimerCustody.Replay(Pallets, places, manifest, transfers);
            var second = HandballTimerCustody.Replay(Pallets, places, manifest, transfers);

            Assert.AreEqual(Outcome.Completed, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.IsNull(first.ErrorIndex);
            Assert.IsNull(second.ErrorIndex);
            CollectionAssert.AreEqual(Keys(first.Locations), Keys(second.Locations));
            Assert.AreEqual(first.Locations["ST-A"], second.Locations["ST-A"]);
            Assert.AreEqual(first.Locations["ST-B"], second.Locations["ST-B"]);
            Assert.AreEqual(first.Locations["st-c"], second.Locations["st-c"]);
            CollectionAssert.AreEqual(placesBefore, places);
            CollectionAssert.AreEqual(manifestBefore, manifest);
            CollectionAssert.AreEqual(transfersBefore, transfers);
        }

        private static void AssertInvalid(HandballTimerCustody.Result result, int? index = null)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            if (index.HasValue)
                Assert.AreEqual(index.Value, result.ErrorIndex);
            else
                Assert.IsNull(result.ErrorIndex);
        }
    }
}
