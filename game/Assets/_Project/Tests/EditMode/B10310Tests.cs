using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using CategoryShortage = Game.Gameplay.MarketStallRelease.CategoryShortage;
using Outcome = Game.Gameplay.MarketStallRelease.Outcome;
using Receipt = Game.Gameplay.MarketStallRelease.Receipt;
using ReceiptLine = Game.Gameplay.MarketStallRelease.ReceiptLine;
using Requirement = Game.Gameplay.MarketStallRelease.Requirement;
using Stall = Game.Gameplay.MarketStallRelease.Stall;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie Christmas-market stall equipment counts and simulation minutes (WORKING_VALUE).
    public sealed class B10310Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Stall StallRynek() => new Stall("STOISKO-RYNEK", new[]
        {
            new Requirement("choinki", 2L),
            new Requirement("girlandy", 8L),
            new Requirement("choragiewki", 12L),
            new Requirement("grzalki", 1L)
        });

        private static Stall StallPark() => new Stall("STOISKO-PARK", new[]
        {
            new Requirement("girlandy", 6L),
            new Requirement("grzalki", 2L),
            new Requirement("stojaki", 2L)
        });

        private static Stall StallMost() => new Stall("STOISKO-MOST", new[]
        {
            new Requirement("choragiewki", 10L),
            new Requirement("kubki", 24L)
        });

        [Test]
        public void TypicalPartialReceiptsReleaseReadyStallsAndListShortages()
        {
            var stalls = new[] { StallPark(), StallMost(), StallRynek() };
            var receipts = new[]
            {
                new Receipt("d-late", "STOISKO-RYNEK", 40L, new[] { new ReceiptLine("girlandy", 2L) }),
                new Receipt("d-p2", "STOISKO-PARK", 25L, new[] { new ReceiptLine("girlandy", 4L) }),
                new Receipt("d-r2", "STOISKO-RYNEK", 20L, new[]
                {
                    new ReceiptLine("girlandy", 8L),
                    new ReceiptLine("choragiewki", 4L),
                    new ReceiptLine("grzalki", 1L)
                }),
                new Receipt("d-r1", "STOISKO-RYNEK", 10L, new[]
                {
                    new ReceiptLine("choinki", 2L),
                    new ReceiptLine("choragiewki", 8L)
                }),
                new Receipt("d-p1", "STOISKO-PARK", 12L, new[]
                {
                    new ReceiptLine("stojaki", 2L),
                    new ReceiptLine("grzalki", 1L)
                })
            };

            var result = MarketStallRelease.Evaluate(Pallets, stalls, receipts);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);
            Assert.IsFalse(result.Output.AllReady);

            Assert.AreEqual(1, result.Output.Ready.Count);
            var readyRynek = result.Output.Ready[0];
            Assert.AreEqual("STOISKO-RYNEK", readyRynek.StallId);
            Assert.AreEqual(20L, readyRynek.ReadyMinute);
            Assert.AreEqual("d-r2", readyRynek.ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "choragiewki", "girlandy", "grzalki" }, readyRynek.ClosedCategories);

            Assert.AreEqual(2, result.Output.Pending.Count);
            Assert.AreEqual("STOISKO-MOST", result.Output.Pending[0].StallId);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("choragiewki", 10L), new CategoryShortage("kubki", 24L) },
                result.Output.Pending[0].Categories);

            Assert.AreEqual("STOISKO-PARK", result.Output.Pending[1].StallId);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("girlandy", 2L), new CategoryShortage("grzalki", 1L) },
                result.Output.Pending[1].Categories);
        }

        [Test]
        public void LastDeliveryClosesTwoCategoriesAtOnce()
        {
            var stalls = new[]
            {
                new Stall("STOISKO-FINAL", new[]
                {
                    new Requirement("choinki", 2L),
                    new Requirement("girlandy", 8L),
                    new Requirement("choragiewki", 12L),
                    new Requirement("grzalki", 1L)
                })
            };
            var receipts = new[]
            {
                new Receipt("d-open", "STOISKO-FINAL", 10L, new[]
                {
                    new ReceiptLine("choinki", 2L),
                    new ReceiptLine("girlandy", 8L),
                    new ReceiptLine("choragiewki", 3L)
                }),
                new Receipt("d-close", "STOISKO-FINAL", 28L, new[]
                {
                    new ReceiptLine("choragiewki", 9L),
                    new ReceiptLine("grzalki", 1L),
                    new ReceiptLine("choinki", 1L)
                })
            };

            var result = MarketStallRelease.Evaluate(Pallets, stalls, receipts);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsTrue(result.Output.AllReady);
            Assert.AreEqual(0, result.Output.Pending.Count);
            Assert.AreEqual(1, result.Output.Ready.Count);

            var ready = result.Output.Ready[0];
            Assert.AreEqual("STOISKO-FINAL", ready.StallId);
            Assert.AreEqual(28L, ready.ReadyMinute);
            Assert.AreEqual("d-close", ready.ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "choragiewki", "grzalki" }, ready.ClosedCategories);
        }

        [Test]
        public void SameMinutePreservesEventOrderAndBreaksOutputTiesOrdinal()
        {
            var stalls = new[]
            {
                new Stall("a-stall", new[] { new Requirement("choinki", 2L) }),
                new Stall("Z-stall", new[] { new Requirement("choinki", 1L) }),
                new Stall("B-stall", new[]
                {
                    new Requirement("girlandy", 1L),
                    new Requirement("grzalki", 1L)
                })
            };
            var receipts = new[]
            {
                new Receipt("r-z", "a-stall", 15L, new[] { new ReceiptLine("choinki", 2L) }),
                new Receipt("r-a", "a-stall", 15L, new[] { new ReceiptLine("choinki", 5L) }),
                new Receipt("r-m", "Z-stall", 15L, new[] { new ReceiptLine("choinki", 1L) }),
                new Receipt("r-b", "B-stall", 15L, new[] { new ReceiptLine("girlandy", 1L) }),
                new Receipt("r-c", "B-stall", 15L, new[] { new ReceiptLine("grzalki", 1L) })
            };

            var result = MarketStallRelease.Evaluate(Pallets, stalls, receipts);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsTrue(result.Output.AllReady);
            Assert.AreEqual(3, result.Output.Ready.Count);

            Assert.AreEqual("B-stall", result.Output.Ready[0].StallId);
            Assert.AreEqual(15L, result.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("r-c", result.Output.Ready[0].ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "grzalki" }, result.Output.Ready[0].ClosedCategories);

            Assert.AreEqual("Z-stall", result.Output.Ready[1].StallId);
            Assert.AreEqual(15L, result.Output.Ready[1].ReadyMinute);
            Assert.AreEqual("r-m", result.Output.Ready[1].ClosingReceiptId);

            Assert.AreEqual("a-stall", result.Output.Ready[2].StallId);
            Assert.AreEqual(15L, result.Output.Ready[2].ReadyMinute);
            Assert.AreEqual("r-z", result.Output.Ready[2].ClosingReceiptId);
        }

        [Test]
        public void SurplusLargeDemandAndMaxMinuteDoNotOverflow()
        {
            var surplusStalls = new[] { new Stall("S", new[] { new Requirement("kubki", 1L) }) };
            var surplusResult = MarketStallRelease.Evaluate(Pallets, surplusStalls, new[]
            {
                new Receipt("big-1", "S", 0L, new[] { new ReceiptLine("kubki", long.MaxValue) }),
                new Receipt("big-2", "S", 1L, new[] { new ReceiptLine("kubki", long.MaxValue) })
            });
            Assert.AreEqual(Outcome.Evaluated, surplusResult.Status);
            Assert.IsTrue(surplusResult.Output.AllReady);
            Assert.AreEqual(0L, surplusResult.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("big-1", surplusResult.Output.Ready[0].ClosingReceiptId);

            var hugeStalls = new[] { new Stall("H", new[] { new Requirement("kubki", long.MaxValue) }) };
            var partialHuge = MarketStallRelease.Evaluate(Pallets, hugeStalls, new[]
            {
                new Receipt("h1", "H", 12L, new[] { new ReceiptLine("kubki", long.MaxValue - 5L) })
            });
            Assert.AreEqual(Outcome.Evaluated, partialHuge.Status);
            Assert.IsFalse(partialHuge.Output.AllReady);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("kubki", 5L) },
                partialHuge.Output.Pending[0].Categories);

            var closedHuge = MarketStallRelease.Evaluate(Pallets, hugeStalls, new[]
            {
                new Receipt("h1", "H", 12L, new[] { new ReceiptLine("kubki", long.MaxValue - 5L) }),
                new Receipt("h2", "H", long.MaxValue, new[] { new ReceiptLine("kubki", 5L) })
            });
            Assert.AreEqual(Outcome.Evaluated, closedHuge.Status);
            Assert.IsTrue(closedHuge.Output.AllReady);
            Assert.AreEqual(long.MaxValue, closedHuge.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("h2", closedHuge.Output.Ready[0].ClosingReceiptId);

            var empty = MarketStallRelease.Evaluate(Pallets, Array.Empty<Stall>(), Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Evaluated, empty.Status);
            Assert.IsTrue(empty.Output.AllReady);
            Assert.AreEqual(0, empty.Output.Ready.Count);
            Assert.AreEqual(0, empty.Output.Pending.Count);

            var noReceipts = MarketStallRelease.Evaluate(Pallets, surplusStalls, Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Evaluated, noReceipts.Status);
            Assert.IsFalse(noReceipts.Output.AllReady);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("kubki", 1L) },
                noReceipts.Output.Pending[0].Categories);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = MarketStallRelease.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = MarketStallRelease.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = MarketStallRelease.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = MarketStallRelease.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatibleExtra = MarketStallRelease.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Stall>(),
                Array.Empty<Receipt>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.IsTrue(compatibleExtra.Output.AllReady);
        }

        [Test]
        public void RejectsInvalidIdsReferencesAndRanges()
        {
            var stallRynek = StallRynek();
            var stallPark = StallPark();
            var emptyStalls = Array.Empty<Stall>();
            var emptyReceipts = Array.Empty<Receipt>();
            var okReceipt = new Receipt("r1", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine("choinki", 1L) });

            var invalidCases = new List<MarketStallRelease.Result>
            {
                MarketStallRelease.Evaluate(Pallets, null, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, emptyStalls, null),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall(null, new[] { new Requirement("kubki", 1L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall(" ", new[] { new Requirement("kubki", 1L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall(" STOISKO-RYNEK", new[] { new Requirement("kubki", 1L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek, stallRynek }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-RYNEK", null) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-RYNEK", Array.Empty<Requirement>()) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-RYNEK", new[] { new Requirement("kubki ", 1L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-RYNEK", new[] { new Requirement("kubki", 1L), new Requirement("kubki", 2L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-RYNEK", new[] { new Requirement("kubki", 0L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-RYNEK", new[] { new Requirement("kubki", -3L) }) }, emptyReceipts),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine("choinki", 1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1 ", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine("choinki", 1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { okReceipt, okReceipt }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "UNKNOWN", 1L, new[] { new ReceiptLine("choinki", 1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", -1L, new[] { new ReceiptLine("choinki", 1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", 1L, null) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", 1L, Array.Empty<ReceiptLine>()) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine(" choinki", 1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine("choinki", 1L), new ReceiptLine("choinki", 2L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek, stallPark }, new[] { new Receipt("r1", "STOISKO-PARK", 1L, new[] { new ReceiptLine("choinki", 1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine("choinki", 0L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { stallRynek }, new[] { new Receipt("r1", "STOISKO-RYNEK", 1L, new[] { new ReceiptLine("choinki", -1L) }) }),
                MarketStallRelease.Evaluate(Pallets, new[] { new Stall("STOISKO-X", new[] { new Requirement("kubki", 1L) }) }, new[]
                {
                    new Receipt("close", "STOISKO-X", 5L, new[] { new ReceiptLine("kubki", 1L) }),
                    new Receipt("bad-after-ready", "STOISKO-X", 10L, new[] { new ReceiptLine("kubki", 0L) })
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
            var stalls = new[] { StallPark(), StallRynek() };
            var receipts = new[]
            {
                new Receipt("d2", "STOISKO-PARK", 12L, new[] { new ReceiptLine("stojaki", 2L), new ReceiptLine("grzalki", 2L) }),
                new Receipt("d1", "STOISKO-RYNEK", 10L, new[] { new ReceiptLine("choinki", 2L), new ReceiptLine("girlandy", 8L) }),
                new Receipt("d3", "STOISKO-RYNEK", 20L, new[] { new ReceiptLine("choragiewki", 12L), new ReceiptLine("grzalki", 1L) })
            };
            var originalStalls = (Stall[])stalls.Clone();
            var originalReceipts = (Receipt[])receipts.Clone();

            var first = MarketStallRelease.Evaluate(Pallets, stalls, receipts);
            var second = MarketStallRelease.Evaluate(Pallets, stalls, receipts);

            Assert.AreEqual(Outcome.Evaluated, first.Status);
            Assert.AreEqual(Outcome.Evaluated, second.Status);
            Assert.AreEqual(first.Output.Ready.Count, second.Output.Ready.Count);
            Assert.AreEqual(first.Output.Ready[0].StallId, second.Output.Ready[0].StallId);
            Assert.AreEqual(first.Output.Ready[0].ReadyMinute, second.Output.Ready[0].ReadyMinute);
            Assert.AreEqual(first.Output.Ready[0].ClosingReceiptId, second.Output.Ready[0].ClosingReceiptId);
            CollectionAssert.AreEqual(first.Output.Ready[0].ClosedCategories, second.Output.Ready[0].ClosedCategories);
            Assert.AreEqual(first.Output.Pending[0].StallId, second.Output.Pending[0].StallId);
            CollectionAssert.AreEqual(first.Output.Pending[0].Categories, second.Output.Pending[0].Categories);
            CollectionAssert.AreEqual(originalStalls, stalls);
            CollectionAssert.AreEqual(originalReceipts, receipts);
        }
    }
}
