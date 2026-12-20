using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using ManifestEntry = Game.Gameplay.FloorballRemoteCustody.ManifestEntry;
using Outcome = Game.Gameplay.FloorballRemoteCustody.Outcome;
using RemoteLocation = Game.Gameplay.FloorballRemoteCustody.RemoteLocation;
using Transfer = Game.Gameplay.FloorballRemoteCustody.Transfer;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny turniej unihokeja na Podlasiu, ciągłe minuty symulacji.
    public sealed class B9913Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static readonly string[] Places =
        {
            "auto", "hala-sokolka", "hala-hajnowka", "baza"
        };

        private static ManifestEntry[] Manifest() => new[]
        {
            new ManifestEntry("PIL-02", "baza"),
            new ManifestEntry("PIL-01", "auto"),
            new ManifestEntry("PIL-03", "hala-hajnowka")
        };

        private static Transfer Move(long minute, string remoteId, string fromId, string toId) =>
            new Transfer(minute, remoteId, fromId, toId);

        // Dziennik poza kolejnością ID, ale niemalejący w czasie; ta sama minuta = wejście.
        private static Transfer[] TypicalMoves() => new[]
        {
            Move(12L, "PIL-01", "auto", "hala-sokolka"),
            Move(12L, "PIL-01", "hala-sokolka", "auto"),
            Move(45L, "PIL-02", "baza", "auto"),
            Move(45L, "PIL-02", "auto", "hala-hajnowka"),
            Move(80L, "PIL-03", "hala-hajnowka", "baza"),
            Move(long.MaxValue, "PIL-01", "auto", "baza")
        };

        private static void AssertLocations(
            IReadOnlyList<RemoteLocation> actual, params (string RemoteId, string LocationId)[] expected)
        {
            Assert.IsNotNull(actual);
            Assert.AreEqual(expected.Length, actual.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].RemoteId, actual[i].RemoteId);
                Assert.AreEqual(expected[i].LocationId, actual[i].LocationId);
            }
        }

        [Test]
        public void TypicalReplayPlacesEachRemote()
        {
            var result = FloorballRemoteCustody.Replay(Pallets, Places, Manifest(), TypicalMoves());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Reconstructed, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNull(result.ErrorIndex);
            Assert.AreEqual(6L, result.TransfersApplied);
            AssertLocations(result.Locations,
                ("PIL-01", "baza"),
                ("PIL-02", "hala-hajnowka"),
                ("PIL-03", "baza"));
        }

        [Test]
        public void EdgeHallWithoutRemoteStopsAtFirstMismatch()
        {
            // Próba graniczna: przekazanie od hali, która nie miała pilota.
            var moves = new[]
            {
                Move(5L, "PIL-01", "auto", "hala-sokolka"),
                Move(5L, "PIL-01", "hala-hajnowka", "baza"),
                Move(6L, "PIL-02", "baza", "auto")
            };

            var result = FloorballRemoteCustody.Replay(Pallets, Places, Manifest(), moves);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.IsFalse(string.IsNullOrEmpty(result.Error));
            Assert.AreEqual(1L, result.TransfersApplied);
            AssertLocations(result.Locations,
                ("PIL-01", "hala-sokolka"),
                ("PIL-02", "baza"),
                ("PIL-03", "hala-hajnowka"));
        }

        [Test]
        public void SameMinuteKeepsInputOrder()
        {
            var inOrder = FloorballRemoteCustody.Replay(Pallets, Places, Manifest(), new[]
            {
                Move(17L, "PIL-01", "auto", "hala-sokolka"),
                Move(17L, "PIL-01", "hala-sokolka", "baza")
            });
            Assert.AreEqual(Outcome.Reconstructed, inOrder.Status);
            AssertLocations(inOrder.Locations,
                ("PIL-01", "baza"),
                ("PIL-02", "baza"),
                ("PIL-03", "hala-hajnowka"));

            var reversed = FloorballRemoteCustody.Replay(Pallets, Places, Manifest(), new[]
            {
                Move(17L, "PIL-01", "hala-sokolka", "baza"),
                Move(17L, "PIL-01", "auto", "hala-sokolka")
            });
            Assert.AreEqual(Outcome.Infeasible, reversed.Status);
            Assert.AreEqual(0, reversed.ErrorIndex);
            AssertLocations(reversed.Locations,
                ("PIL-01", "auto"),
                ("PIL-02", "baza"),
                ("PIL-03", "hala-hajnowka"));
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = FloorballRemoteCustody.Replay(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Locations);

            var unknownFlag = FloorballRemoteCustody.Replay((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Locations);

            var none = FloorballRemoteCustody.Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Locations);

            var refrigeration = FloorballRemoteCustody.Replay(
                CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Locations);

            var compatible = FloorballRemoteCustody.Replay(
                Pallets | CargoFit.Feature.Refrigeration,
                Places,
                Array.Empty<ManifestEntry>(),
                Array.Empty<Transfer>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.FitStatus);
            Assert.AreEqual(Outcome.Reconstructed, compatible.Status);
            Assert.IsNotNull(compatible.Locations);
            Assert.AreEqual(0, compatible.Locations.Count);
            Assert.AreEqual(0L, compatible.TransfersApplied);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndTimeRegression()
        {
            var manifest = Manifest();
            var okMoves = new[] { Move(10L, "PIL-01", "auto", "hala-sokolka") };

            var invalidCases = new List<FloorballRemoteCustody.Result>
            {
                FloorballRemoteCustody.Replay(Pallets, null, manifest, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, null, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, null),
                FloorballRemoteCustody.Replay(Pallets, new[] { "auto", "auto" }, manifest, okMoves),
                FloorballRemoteCustody.Replay(Pallets, new[] { " auto" }, manifest, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, new[] { new ManifestEntry("PIL-01", "auto"), new ManifestEntry("PIL-01", "baza") }, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, new[] { new ManifestEntry(" ", "auto") }, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, new[] { new ManifestEntry("PIL-01 ", "auto") }, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, new[] { new ManifestEntry("PIL-01", "hala-brak") }, okMoves),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[] { Move(-1L, "PIL-01", "auto", "baza") }),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[] { Move(1L, "PIL-99", "auto", "baza") }),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[] { Move(1L, "PIL-01", "X", "baza") }),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[] { Move(1L, "PIL-01", "auto", "X") }),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[] { Move(1L, "PIL-01", "auto", "auto") }),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[] { Move(1L, null, "auto", "baza") }),
                FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[]
                {
                    Move(2L, "PIL-01", "auto", "hala-sokolka"),
                    Move(1L, "PIL-01", "hala-sokolka", "auto")
                })
            };

            foreach (var invalid in invalidCases)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.FitStatus);
                Assert.AreEqual(Outcome.InvalidData, invalid.Status);
                Assert.IsFalse(string.IsNullOrEmpty(invalid.Error));
                Assert.IsNull(invalid.Locations);
            }

            var backwards = FloorballRemoteCustody.Replay(Pallets, Places, manifest, new[]
            {
                Move(2L, "PIL-01", "auto", "hala-sokolka"),
                Move(1L, "PIL-01", "hala-sokolka", "auto")
            });
            Assert.AreEqual(1, backwards.ErrorIndex);

            var negative = FloorballRemoteCustody.Replay(
                Pallets, Places, manifest, new[] { Move(-1L, "PIL-01", "auto", "baza") });
            Assert.AreEqual(0, negative.ErrorIndex);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var places = (string[])Places.Clone();
            var manifest = Manifest();
            var moves = TypicalMoves();
            var originalPlaces = (string[])places.Clone();
            var originalManifest = (ManifestEntry[])manifest.Clone();
            var originalMoves = (Transfer[])moves.Clone();

            var first = FloorballRemoteCustody.Replay(Pallets, places, manifest, moves);
            var second = FloorballRemoteCustody.Replay(Pallets, places, manifest, moves);

            Assert.AreEqual(Outcome.Reconstructed, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.TransfersApplied, second.TransfersApplied);
            Assert.AreEqual(first.Locations.Count, second.Locations.Count);
            for (int i = 0; i < first.Locations.Count; i++)
            {
                Assert.AreEqual(first.Locations[i].RemoteId, second.Locations[i].RemoteId);
                Assert.AreEqual(first.Locations[i].LocationId, second.Locations[i].LocationId);
            }

            CollectionAssert.AreEqual(originalPlaces, places);
            CollectionAssert.AreEqual(originalManifest, manifest);
            CollectionAssert.AreEqual(originalMoves, moves);
        }
    }
}
