using Game.Gameplay;
using NUnit.Framework;
using JerseyLot = Game.Gameplay.HandballJerseyMatch.JerseyLot;
using SocksLot = Game.Gameplay.HandballJerseyMatch.SocksLot;
using Status = Game.Gameplay.HandballJerseyMatch.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament data (WORKING_VALUE).
    public sealed class B10101Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static JerseyLot[] TypicalJerseys() => new[]
        {
            new JerseyLot("J-blu-M-a", "M", "blue", 3L),
            new JerseyLot("J-red-L", "L", "red", 4L),
            new JerseyLot("J-grn-S", "S", "green", 2L),
            new JerseyLot("J-blu-L", "L", "blue", 1L),
            new JerseyLot("J-blu-M-b", "M", "blue", 2L)
        };

        private static SocksLot[] TypicalSocks() => new[]
        {
            new SocksLot("G-red-M", "M", "red", 3L),
            new SocksLot("G-blu-M", "M", "blue", 4L),
            new SocksLot("G-grn-S", "S", "green", 5L),
            new SocksLot("G-red-L-a", "L", "red", 1L),
            new SocksLot("G-red-L-b", "L", "red", 3L)
        };

        [Test]
        public void TypicalScenarioMatchesBySizeAndColorAndReportsLeftovers()
        {
            var result = HandballJerseyMatch.Evaluate(Pallets, TypicalJerseys(), TypicalSocks());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(12L, result.TotalJerseys);
            Assert.AreEqual(16L, result.TotalSocks);
            Assert.AreEqual(10L, result.TotalCompleteSets);
            Assert.AreEqual(2L, result.TotalLeftoverJerseys);
            Assert.AreEqual(6L, result.TotalLeftoverSocks);
            Assert.AreEqual(5, result.ByKind.Count);

            var blueL = result.ByKind[0];
            Assert.AreEqual("L", blueL.SizeId);
            Assert.AreEqual("blue", blueL.ColorId);
            Assert.AreEqual(1L, blueL.JerseyCount);
            Assert.AreEqual(0L, blueL.SocksCount);
            Assert.AreEqual(0L, blueL.CompleteSets);
            Assert.AreEqual(1L, blueL.LeftoverJerseys);
            Assert.AreEqual(0L, blueL.LeftoverSocks);

            var redL = result.ByKind[1];
            Assert.AreEqual("L", redL.SizeId);
            Assert.AreEqual("red", redL.ColorId);
            Assert.AreEqual(4L, redL.JerseyCount);
            Assert.AreEqual(4L, redL.SocksCount);
            Assert.AreEqual(4L, redL.CompleteSets);
            Assert.AreEqual(0L, redL.LeftoverJerseys);
            Assert.AreEqual(0L, redL.LeftoverSocks);

            var blueM = result.ByKind[2];
            Assert.AreEqual("M", blueM.SizeId);
            Assert.AreEqual("blue", blueM.ColorId);
            Assert.AreEqual(5L, blueM.JerseyCount);
            Assert.AreEqual(4L, blueM.SocksCount);
            Assert.AreEqual(4L, blueM.CompleteSets);
            Assert.AreEqual(1L, blueM.LeftoverJerseys);
            Assert.AreEqual(0L, blueM.LeftoverSocks);

            var redM = result.ByKind[3];
            Assert.AreEqual("M", redM.SizeId);
            Assert.AreEqual("red", redM.ColorId);
            Assert.AreEqual(0L, redM.JerseyCount);
            Assert.AreEqual(3L, redM.SocksCount);
            Assert.AreEqual(0L, redM.CompleteSets);
            Assert.AreEqual(0L, redM.LeftoverJerseys);
            Assert.AreEqual(3L, redM.LeftoverSocks);

            var greenS = result.ByKind[4];
            Assert.AreEqual("S", greenS.SizeId);
            Assert.AreEqual("green", greenS.ColorId);
            Assert.AreEqual(2L, greenS.JerseyCount);
            Assert.AreEqual(5L, greenS.SocksCount);
            Assert.AreEqual(2L, greenS.CompleteSets);
            Assert.AreEqual(0L, greenS.LeftoverJerseys);
            Assert.AreEqual(3L, greenS.LeftoverSocks);

            Assert.AreEqual(2, result.LeftoverJerseyLots.Count);
            Assert.AreEqual("J-blu-L", result.LeftoverJerseyLots[0].LotId);
            Assert.AreEqual("L", result.LeftoverJerseyLots[0].SizeId);
            Assert.AreEqual("blue", result.LeftoverJerseyLots[0].ColorId);
            Assert.AreEqual(1L, result.LeftoverJerseyLots[0].Quantity);
            Assert.AreEqual("J-blu-M-b", result.LeftoverJerseyLots[1].LotId);
            Assert.AreEqual("M", result.LeftoverJerseyLots[1].SizeId);
            Assert.AreEqual("blue", result.LeftoverJerseyLots[1].ColorId);
            Assert.AreEqual(1L, result.LeftoverJerseyLots[1].Quantity);

            Assert.AreEqual(2, result.LeftoverSocksLots.Count);
            Assert.AreEqual("G-red-M", result.LeftoverSocksLots[0].LotId);
            Assert.AreEqual(3L, result.LeftoverSocksLots[0].Quantity);
            Assert.AreEqual("G-grn-S", result.LeftoverSocksLots[1].LotId);
            Assert.AreEqual(3L, result.LeftoverSocksLots[1].Quantity);
        }

        [Test]
        public void OddJerseysWithEvenSocksLeaveOneJerseyOfSameKind()
        {
            var result = HandballJerseyMatch.Evaluate(
                Pallets,
                new[] { new JerseyLot("J-odd", "M", "blue", 5L) },
                new[] { new SocksLot("G-even", "M", "blue", 4L) });

            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(5L, result.TotalJerseys);
            Assert.AreEqual(4L, result.TotalSocks);
            Assert.AreEqual(4L, result.TotalCompleteSets);
            Assert.AreEqual(1L, result.TotalLeftoverJerseys);
            Assert.AreEqual(0L, result.TotalLeftoverSocks);
            Assert.AreEqual(1, result.ByKind.Count);
            Assert.AreEqual(4L, result.ByKind[0].CompleteSets);
            Assert.AreEqual(1L, result.ByKind[0].LeftoverJerseys);
            Assert.AreEqual(0L, result.ByKind[0].LeftoverSocks);
            Assert.AreEqual(1, result.LeftoverJerseyLots.Count);
            Assert.AreEqual("J-odd", result.LeftoverJerseyLots[0].LotId);
            Assert.AreEqual(1L, result.LeftoverJerseyLots[0].Quantity);
            Assert.AreEqual(0, result.LeftoverSocksLots.Count);

            var splitLots = HandballJerseyMatch.Evaluate(
                Pallets,
                new[]
                {
                    new JerseyLot("J-a", "L", "red", 2L),
                    new JerseyLot("J-b", "L", "red", 3L)
                },
                new[] { new SocksLot("G-even-L", "L", "red", 4L) });
            Assert.AreEqual(Status.Shortage, splitLots.State);
            Assert.AreEqual(4L, splitLots.TotalCompleteSets);
            Assert.AreEqual(1L, splitLots.TotalLeftoverJerseys);
            Assert.AreEqual(0L, splitLots.TotalLeftoverSocks);
            Assert.AreEqual(1, splitLots.LeftoverJerseyLots.Count);
            Assert.AreEqual("J-b", splitLots.LeftoverJerseyLots[0].LotId);
            Assert.AreEqual(1L, splitLots.LeftoverJerseyLots[0].Quantity);
        }

        [Test]
        public void DoesNotMixDifferentSizesOrColorsEvenWhenOnePieceIsMissing()
        {
            var mixedSize = HandballJerseyMatch.Evaluate(
                Pallets,
                new[] { new JerseyLot("J-M", "M", "blue", 1L) },
                new[] { new SocksLot("G-L", "L", "blue", 1L) });
            Assert.AreEqual(Status.Shortage, mixedSize.State);
            Assert.AreEqual(0L, mixedSize.TotalCompleteSets);
            Assert.AreEqual(1L, mixedSize.TotalLeftoverJerseys);
            Assert.AreEqual(1L, mixedSize.TotalLeftoverSocks);
            Assert.AreEqual(2, mixedSize.ByKind.Count);
            Assert.AreEqual("L", mixedSize.ByKind[0].SizeId);
            Assert.AreEqual("blue", mixedSize.ByKind[0].ColorId);
            Assert.AreEqual(0L, mixedSize.ByKind[0].CompleteSets);
            Assert.AreEqual("M", mixedSize.ByKind[1].SizeId);
            Assert.AreEqual(0L, mixedSize.ByKind[1].CompleteSets);

            var mixedColor = HandballJerseyMatch.Evaluate(
                Pallets,
                new[] { new JerseyLot("J-blue", "M", "blue", 3L) },
                new[] { new SocksLot("G-red", "M", "red", 3L) });
            Assert.AreEqual(Status.Shortage, mixedColor.State);
            Assert.AreEqual(0L, mixedColor.TotalCompleteSets);
            Assert.AreEqual(3L, mixedColor.TotalLeftoverJerseys);
            Assert.AreEqual(3L, mixedColor.TotalLeftoverSocks);
            Assert.AreEqual(2, mixedColor.ByKind.Count);
            Assert.AreEqual("blue", mixedColor.ByKind[0].ColorId);
            Assert.AreEqual("red", mixedColor.ByKind[1].ColorId);

            var caseSensitive = HandballJerseyMatch.Evaluate(
                Pallets,
                new[] { new JerseyLot("J-M", "M", "Blue", 2L) },
                new[] { new SocksLot("G-m", "m", "Blue", 2L) });
            Assert.AreEqual(0L, caseSensitive.TotalCompleteSets);
            Assert.AreEqual(2L, caseSensitive.TotalLeftoverJerseys);
            Assert.AreEqual(2L, caseSensitive.TotalLeftoverSocks);
        }

        [Test]
        public void CompleteWhenEveryPieceFormsAKitIncludingEmptyInput()
        {
            var exact = HandballJerseyMatch.Evaluate(
                Pallets,
                new[]
                {
                    new JerseyLot("J-1", "S", "green", 2L),
                    new JerseyLot("J-0", "S", "green", 0L)
                },
                new[] { new SocksLot("G-1", "S", "green", 2L) });
            Assert.AreEqual(Status.Complete, exact.State);
            Assert.IsTrue(exact.HasResult);
            Assert.AreEqual(2L, exact.TotalCompleteSets);
            Assert.AreEqual(0L, exact.TotalLeftoverJerseys);
            Assert.AreEqual(0L, exact.TotalLeftoverSocks);
            Assert.AreEqual(0, exact.LeftoverJerseyLots.Count);
            Assert.AreEqual(0, exact.LeftoverSocksLots.Count);

            var empty = HandballJerseyMatch.Evaluate(
                Pallets, new JerseyLot[0], new SocksLot[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasResult);
            Assert.AreEqual(0L, empty.TotalJerseys);
            Assert.AreEqual(0L, empty.TotalSocks);
            Assert.AreEqual(0L, empty.TotalCompleteSets);
            Assert.AreEqual(0, empty.ByKind.Count);
        }

        [Test]
        public void CargoFitVerdictsReturnWithoutResultBeforeValidation()
        {
            var unknownNull = HandballJerseyMatch.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.ByKind.Count);
            Assert.AreEqual(0, unknownNull.LeftoverJerseyLots.Count);
            Assert.AreEqual(0, unknownNull.LeftoverSocksLots.Count);
            Assert.AreEqual(0L, unknownNull.TotalCompleteSets);

            var unknownBits = HandballJerseyMatch.Evaluate(
                (CargoFit.Feature)8, TypicalJerseys(), TypicalSocks());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatible = HandballJerseyMatch.Evaluate(
                CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasResult);
            CollectionAssert.AreEqual(
                new[] { CargoFit.Feature.Pallets },
                incompatible.MissingFeatures);

            var compatibleExtra = HandballJerseyMatch.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                TypicalJerseys(),
                TypicalSocks());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Shortage, compatibleExtra.State);
            Assert.IsTrue(compatibleExtra.HasResult);
            Assert.AreEqual(10L, compatibleExtra.TotalCompleteSets);
        }

        [Test]
        public void RejectsInvalidIdentifiersDuplicatesAndRanges()
        {
            var jerseys = TypicalJerseys();
            var socks = TypicalSocks();

            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets, null, socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets, jerseys, null).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[] { new JerseyLot(" ", "M", "blue", 1L) }, socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[] { new JerseyLot(" J-1", "M", "blue", 1L) }, socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[] { new JerseyLot("J-1", "M ", "blue", 1L) }, socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[] { new JerseyLot("J-1", "M", "blue ", 1L) }, socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[] { new JerseyLot("J-1", "M", "blue", -1L) }, socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[]
                    {
                        new JerseyLot("J-dup", "M", "blue", 1L),
                        new JerseyLot("J-dup", "L", "red", 1L)
                    },
                    socks).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets, jerseys,
                    new[] { new SocksLot("", "M", "blue", 1L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets, jerseys,
                    new[] { new SocksLot("G-1", " M", "blue", 1L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets, jerseys,
                    new[] { new SocksLot("G-1", "M", "blue", -2L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets, jerseys,
                    new[]
                    {
                        new SocksLot("G-dup", "M", "blue", 1L),
                        new SocksLot("G-dup", "L", "red", 1L)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballJerseyMatch.Evaluate(Pallets,
                    new[] { new JerseyLot("SHARED", "M", "blue", 1L) },
                    new[] { new SocksLot("SHARED", "M", "blue", 1L) }).State);
            Assert.IsFalse(
                HandballJerseyMatch.Evaluate(Pallets, null, socks).HasResult);
        }

        [Test]
        public void DetectsArithmeticOverflowAsInvalidData()
        {
            var jerseyOverflow = HandballJerseyMatch.Evaluate(
                Pallets,
                new[]
                {
                    new JerseyLot("J-1", "M", "blue", long.MaxValue),
                    new JerseyLot("J-2", "M", "blue", 1L)
                },
                new[] { new SocksLot("G-1", "M", "blue", 1L) });
            Assert.AreEqual(Status.InvalidData, jerseyOverflow.State);
            Assert.IsFalse(jerseyOverflow.HasResult);

            var socksOverflow = HandballJerseyMatch.Evaluate(
                Pallets,
                new[] { new JerseyLot("J-1", "M", "blue", 1L) },
                new[]
                {
                    new SocksLot("G-1", "M", "blue", long.MaxValue),
                    new SocksLot("G-2", "L", "red", 1L)
                });
            Assert.AreEqual(Status.InvalidData, socksOverflow.State);
            Assert.IsFalse(socksOverflow.HasResult);

            var totalAcrossKinds = HandballJerseyMatch.Evaluate(
                Pallets,
                new[]
                {
                    new JerseyLot("J-1", "M", "blue", long.MaxValue),
                    new JerseyLot("J-2", "L", "red", 1L)
                },
                new SocksLot[0]);
            Assert.AreEqual(Status.InvalidData, totalAcrossKinds.State);
            Assert.IsFalse(totalAcrossKinds.HasResult);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var jerseys = TypicalJerseys();
            var socks = TypicalSocks();
            var jerseysBefore = (JerseyLot[])jerseys.Clone();
            var socksBefore = (SocksLot[])socks.Clone();

            var first = HandballJerseyMatch.Evaluate(Pallets, jerseys, socks);
            var second = HandballJerseyMatch.Evaluate(Pallets, jerseys, socks);

            var reversedJerseys = new JerseyLot[jerseys.Length];
            for (int i = 0; i < jerseys.Length; i++)
                reversedJerseys[i] = jerseys[jerseys.Length - 1 - i];
            var reversedSocks = new SocksLot[socks.Length];
            for (int i = 0; i < socks.Length; i++)
                reversedSocks[i] = socks[socks.Length - 1 - i];
            var third = HandballJerseyMatch.Evaluate(Pallets, reversedJerseys, reversedSocks);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, third.State);
            Assert.AreEqual(first.TotalCompleteSets, second.TotalCompleteSets);
            Assert.AreEqual(first.TotalCompleteSets, third.TotalCompleteSets);
            Assert.AreEqual(first.TotalLeftoverJerseys, third.TotalLeftoverJerseys);
            Assert.AreEqual(first.TotalLeftoverSocks, third.TotalLeftoverSocks);
            Assert.AreEqual(first.ByKind.Count, third.ByKind.Count);
            for (int i = 0; i < first.ByKind.Count; i++)
            {
                Assert.AreEqual(first.ByKind[i].SizeId, second.ByKind[i].SizeId);
                Assert.AreEqual(first.ByKind[i].ColorId, second.ByKind[i].ColorId);
                Assert.AreEqual(first.ByKind[i].SizeId, third.ByKind[i].SizeId);
                Assert.AreEqual(first.ByKind[i].ColorId, third.ByKind[i].ColorId);
                Assert.AreEqual(first.ByKind[i].CompleteSets, third.ByKind[i].CompleteSets);
                Assert.AreEqual(first.ByKind[i].LeftoverJerseys, third.ByKind[i].LeftoverJerseys);
                Assert.AreEqual(first.ByKind[i].LeftoverSocks, third.ByKind[i].LeftoverSocks);
            }

            Assert.AreEqual(first.LeftoverJerseyLots.Count, second.LeftoverJerseyLots.Count);
            for (int i = 0; i < first.LeftoverJerseyLots.Count; i++)
            {
                Assert.AreEqual(first.LeftoverJerseyLots[i].LotId, second.LeftoverJerseyLots[i].LotId);
                Assert.AreEqual(first.LeftoverJerseyLots[i].Quantity, second.LeftoverJerseyLots[i].Quantity);
            }

            CollectionAssert.AreEqual(jerseysBefore, jerseys);
            CollectionAssert.AreEqual(socksBefore, socks);
        }
    }
}
