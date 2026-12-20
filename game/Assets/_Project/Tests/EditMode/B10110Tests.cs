using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using CategoryShortage = Game.Gameplay.HandballCourtRelease.CategoryShortage;
using Court = Game.Gameplay.HandballCourtRelease.Court;
using Outcome = Game.Gameplay.HandballCourtRelease.Outcome;
using Receipt = Game.Gameplay.HandballCourtRelease.Receipt;
using ReceiptLine = Game.Gameplay.HandballCourtRelease.ReceiptLine;
using Requirement = Game.Gameplay.HandballCourtRelease.Requirement;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament quantities and simulation minutes (WORKING_VALUE).
    public sealed class B10110Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Court CourtA() => new Court("BOISKO-BIALYSTOK", new[]
        {
            new Requirement("jerseys", 14L),
            new Requirement("balls", 6L),
            new Requirement("guards", 4L),
            new Requirement("tape", 2L)
        });

        private static Court CourtB() => new Court("BOISKO-SUWALKI", new[]
        {
            new Requirement("jerseys", 12L),
            new Requirement("balls", 4L),
            new Requirement("bibs", 8L)
        });

        private static Court CourtC() => new Court("BOISKO-LOMZA", new[]
        {
            new Requirement("resin", 3L),
            new Requirement("boards", 2L)
        });

        [Test]
        public void TypicalPartialReceiptsReleaseReadyCourtsAndListShortages()
        {
            var courts = new[] { CourtB(), CourtC(), CourtA() };
            var receipts = new[]
            {
                new Receipt("r-late", "BOISKO-BIALYSTOK", 40L, new[] { new ReceiptLine("balls", 2L) }),
                new Receipt("r-s2", "BOISKO-SUWALKI", 25L, new[] { new ReceiptLine("balls", 2L) }),
                new Receipt("r-b2", "BOISKO-BIALYSTOK", 20L, new[]
                {
                    new ReceiptLine("balls", 6L),
                    new ReceiptLine("tape", 1L),
                    new ReceiptLine("guards", 2L)
                }),
                new Receipt("r-b1", "BOISKO-BIALYSTOK", 10L, new[]
                {
                    new ReceiptLine("jerseys", 14L),
                    new ReceiptLine("guards", 2L),
                    new ReceiptLine("tape", 1L)
                }),
                new Receipt("r-s1", "BOISKO-SUWALKI", 12L, new[]
                {
                    new ReceiptLine("jerseys", 12L),
                    new ReceiptLine("bibs", 5L)
                })
            };

            var result = HandballCourtRelease.Evaluate(Pallets, courts, receipts);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);
            Assert.IsFalse(result.Output.AllReady);

            Assert.AreEqual(1, result.Output.Ready.Count);
            var readyA = result.Output.Ready[0];
            Assert.AreEqual("BOISKO-BIALYSTOK", readyA.CourtId);
            Assert.AreEqual(20L, readyA.ReadyMinute);
            Assert.AreEqual("r-b2", readyA.ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "balls", "guards", "tape" }, readyA.ClosedCategories);

            Assert.AreEqual(2, result.Output.Pending.Count);
            Assert.AreEqual("BOISKO-LOMZA", result.Output.Pending[0].CourtId);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("boards", 2L), new CategoryShortage("resin", 3L) },
                result.Output.Pending[0].Categories);

            Assert.AreEqual("BOISKO-SUWALKI", result.Output.Pending[1].CourtId);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 2L), new CategoryShortage("bibs", 3L) },
                result.Output.Pending[1].Categories);
        }

        [Test]
        public void LastDeliveryClosesTwoCategoriesAtOnce()
        {
            var courts = new[]
            {
                new Court("BOISKO-FINAL", new[]
                {
                    new Requirement("jerseys", 14L),
                    new Requirement("balls", 6L),
                    new Requirement("guards", 2L),
                    new Requirement("tape", 4L)
                })
            };
            var receipts = new[]
            {
                new Receipt("r-open", "BOISKO-FINAL", 10L, new[]
                {
                    new ReceiptLine("jerseys", 14L),
                    new ReceiptLine("balls", 6L),
                    new ReceiptLine("tape", 1L)
                }),
                new Receipt("r-close", "BOISKO-FINAL", 28L, new[]
                {
                    new ReceiptLine("guards", 2L),
                    new ReceiptLine("tape", 3L),
                    new ReceiptLine("jerseys", 2L)
                })
            };

            var result = HandballCourtRelease.Evaluate(Pallets, courts, receipts);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsTrue(result.Output.AllReady);
            Assert.AreEqual(0, result.Output.Pending.Count);
            Assert.AreEqual(1, result.Output.Ready.Count);

            var ready = result.Output.Ready[0];
            Assert.AreEqual("BOISKO-FINAL", ready.CourtId);
            Assert.AreEqual(28L, ready.ReadyMinute);
            Assert.AreEqual("r-close", ready.ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "guards", "tape" }, ready.ClosedCategories);
        }

        [Test]
        public void SameMinutePreservesEventOrderAndBreaksOutputTiesOrdinal()
        {
            var courts = new[]
            {
                new Court("a-court", new[] { new Requirement("jerseys", 2L) }),
                new Court("Z-court", new[] { new Requirement("jerseys", 1L) }),
                new Court("B-court", new[]
                {
                    new Requirement("balls", 1L),
                    new Requirement("guards", 1L)
                })
            };
            var receipts = new[]
            {
                new Receipt("r-z", "a-court", 15L, new[] { new ReceiptLine("jerseys", 2L) }),
                new Receipt("r-a", "a-court", 15L, new[] { new ReceiptLine("jerseys", 5L) }),
                new Receipt("r-m", "Z-court", 15L, new[] { new ReceiptLine("jerseys", 1L) }),
                new Receipt("r-b", "B-court", 15L, new[] { new ReceiptLine("balls", 1L) }),
                new Receipt("r-c", "B-court", 15L, new[] { new ReceiptLine("guards", 1L) })
            };

            var result = HandballCourtRelease.Evaluate(Pallets, courts, receipts);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsTrue(result.Output.AllReady);
            Assert.AreEqual(3, result.Output.Ready.Count);

            Assert.AreEqual("B-court", result.Output.Ready[0].CourtId);
            Assert.AreEqual(15L, result.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("r-c", result.Output.Ready[0].ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "guards" }, result.Output.Ready[0].ClosedCategories);

            Assert.AreEqual("Z-court", result.Output.Ready[1].CourtId);
            Assert.AreEqual(15L, result.Output.Ready[1].ReadyMinute);
            Assert.AreEqual("r-m", result.Output.Ready[1].ClosingReceiptId);

            Assert.AreEqual("a-court", result.Output.Ready[2].CourtId);
            Assert.AreEqual(15L, result.Output.Ready[2].ReadyMinute);
            Assert.AreEqual("r-z", result.Output.Ready[2].ClosingReceiptId);
        }

        [Test]
        public void SurplusLargeDemandAndMaxMinuteDoNotOverflow()
        {
            var surplusCourts = new[] { new Court("S", new[] { new Requirement("balls", 1L) }) };
            var surplusResult = HandballCourtRelease.Evaluate(Pallets, surplusCourts, new[]
            {
                new Receipt("big-1", "S", 0L, new[] { new ReceiptLine("balls", long.MaxValue) }),
                new Receipt("big-2", "S", 1L, new[] { new ReceiptLine("balls", long.MaxValue) })
            });
            Assert.AreEqual(Outcome.Evaluated, surplusResult.Status);
            Assert.IsTrue(surplusResult.Output.AllReady);
            Assert.AreEqual(0L, surplusResult.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("big-1", surplusResult.Output.Ready[0].ClosingReceiptId);

            var hugeCourts = new[] { new Court("H", new[] { new Requirement("balls", long.MaxValue) }) };
            var partialHuge = HandballCourtRelease.Evaluate(Pallets, hugeCourts, new[]
            {
                new Receipt("h1", "H", 12L, new[] { new ReceiptLine("balls", long.MaxValue - 5L) })
            });
            Assert.AreEqual(Outcome.Evaluated, partialHuge.Status);
            Assert.IsFalse(partialHuge.Output.AllReady);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 5L) },
                partialHuge.Output.Pending[0].Categories);

            var closedHuge = HandballCourtRelease.Evaluate(Pallets, hugeCourts, new[]
            {
                new Receipt("h1", "H", 12L, new[] { new ReceiptLine("balls", long.MaxValue - 5L) }),
                new Receipt("h2", "H", long.MaxValue, new[] { new ReceiptLine("balls", 5L) })
            });
            Assert.AreEqual(Outcome.Evaluated, closedHuge.Status);
            Assert.IsTrue(closedHuge.Output.AllReady);
            Assert.AreEqual(long.MaxValue, closedHuge.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("h2", closedHuge.Output.Ready[0].ClosingReceiptId);

            var empty = HandballCourtRelease.Evaluate(Pallets, Array.Empty<Court>(), Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Evaluated, empty.Status);
            Assert.IsTrue(empty.Output.AllReady);
            Assert.AreEqual(0, empty.Output.Ready.Count);
            Assert.AreEqual(0, empty.Output.Pending.Count);

            var noReceipts = HandballCourtRelease.Evaluate(Pallets, surplusCourts, Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Evaluated, noReceipts.Status);
            Assert.IsFalse(noReceipts.Output.AllReady);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 1L) },
                noReceipts.Output.Pending[0].Categories);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = HandballCourtRelease.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = HandballCourtRelease.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = HandballCourtRelease.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = HandballCourtRelease.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatibleExtra = HandballCourtRelease.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Court>(),
                Array.Empty<Receipt>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.IsTrue(compatibleExtra.Output.AllReady);
        }

        [Test]
        public void RejectsInvalidIdsReferencesAndRanges()
        {
            var courtA = CourtA();
            var courtB = CourtB();
            var emptyCourts = Array.Empty<Court>();
            var emptyReceipts = Array.Empty<Receipt>();
            var okReceipt = new Receipt("r1", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine("jerseys", 1L) });

            var invalidCases = new List<HandballCourtRelease.Result>
            {
                HandballCourtRelease.Evaluate(Pallets, null, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, emptyCourts, null),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court(null, new[] { new Requirement("balls", 1L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court(" ", new[] { new Requirement("balls", 1L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court(" BOISKO-A", new[] { new Requirement("balls", 1L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA, courtA }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-A", null) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-A", Array.Empty<Requirement>()) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-A", new[] { new Requirement("balls ", 1L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-A", new[] { new Requirement("balls", 1L), new Requirement("balls", 2L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-A", new[] { new Requirement("balls", 0L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-A", new[] { new Requirement("balls", -3L) }) }, emptyReceipts),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine("jerseys", 1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1 ", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine("jerseys", 1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { okReceipt, okReceipt }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "UNKNOWN", 1L, new[] { new ReceiptLine("jerseys", 1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", -1L, new[] { new ReceiptLine("jerseys", 1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", 1L, null) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", 1L, Array.Empty<ReceiptLine>()) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine(" jerseys", 1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine("jerseys", 1L), new ReceiptLine("jerseys", 2L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA, courtB }, new[] { new Receipt("r1", "BOISKO-SUWALKI", 1L, new[] { new ReceiptLine("tape", 1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine("jerseys", 0L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { courtA }, new[] { new Receipt("r1", "BOISKO-BIALYSTOK", 1L, new[] { new ReceiptLine("jerseys", -1L) }) }),
                HandballCourtRelease.Evaluate(Pallets, new[] { new Court("BOISKO-X", new[] { new Requirement("balls", 1L) }) }, new[]
                {
                    new Receipt("close", "BOISKO-X", 5L, new[] { new ReceiptLine("balls", 1L) }),
                    new Receipt("bad-after-ready", "BOISKO-X", 10L, new[] { new ReceiptLine("balls", 0L) })
                })
            };

            foreach (var invalid in invalidCases)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.FitStatus);
                Assert.AreEqual(Outcome.InvalidData, invalid.Status);
                Assert.IsFalse(string.IsNullOrEmpty(invalid.Error));
                Assert.IsNull(invalid.Output);
            }
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var courts = new[] { CourtB(), CourtA() };
            var receipts = new[]
            {
                new Receipt("r2", "BOISKO-SUWALKI", 12L, new[] { new ReceiptLine("jerseys", 4L), new ReceiptLine("bibs", 8L) }),
                new Receipt("r1", "BOISKO-BIALYSTOK", 10L, new[] { new ReceiptLine("jerseys", 14L), new ReceiptLine("balls", 6L) }),
                new Receipt("r3", "BOISKO-BIALYSTOK", 20L, new[] { new ReceiptLine("guards", 4L), new ReceiptLine("tape", 2L) })
            };
            var originalCourts = (Court[])courts.Clone();
            var originalReceipts = (Receipt[])receipts.Clone();

            var first = HandballCourtRelease.Evaluate(Pallets, courts, receipts);
            var second = HandballCourtRelease.Evaluate(Pallets, courts, receipts);

            Assert.AreEqual(Outcome.Evaluated, first.Status);
            Assert.AreEqual(Outcome.Evaluated, second.Status);
            Assert.AreEqual(first.Output.Ready.Count, second.Output.Ready.Count);
            Assert.AreEqual(first.Output.Ready[0].CourtId, second.Output.Ready[0].CourtId);
            Assert.AreEqual(first.Output.Ready[0].ReadyMinute, second.Output.Ready[0].ReadyMinute);
            Assert.AreEqual(first.Output.Ready[0].ClosingReceiptId, second.Output.Ready[0].ClosingReceiptId);
            CollectionAssert.AreEqual(first.Output.Ready[0].ClosedCategories, second.Output.Ready[0].ClosedCategories);
            Assert.AreEqual(first.Output.Pending[0].CourtId, second.Output.Pending[0].CourtId);
            CollectionAssert.AreEqual(first.Output.Pending[0].Categories, second.Output.Pending[0].Categories);
            CollectionAssert.AreEqual(originalCourts, courts);
            CollectionAssert.AreEqual(originalReceipts, receipts);
        }
    }
}
