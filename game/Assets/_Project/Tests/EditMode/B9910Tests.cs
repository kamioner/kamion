using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using CategoryShortage = Game.Gameplay.FloorballRinkRelease.CategoryShortage;
using Outcome = Game.Gameplay.FloorballRinkRelease.Outcome;
using Receipt = Game.Gameplay.FloorballRinkRelease.Receipt;
using ReceiptLine = Game.Gameplay.FloorballRinkRelease.ReceiptLine;
using Requirement = Game.Gameplay.FloorballRinkRelease.Requirement;
using Rink = Game.Gameplay.FloorballRinkRelease.Rink;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie floorball tournament quantities and simulation minutes (WORKING_VALUE).
    public sealed class B9910Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Rink RinkA() => new Rink("HALA-A", new[]
        {
            new Requirement("sticks", 12L),
            new Requirement("balls", 6L),
            new Requirement("goals", 2L),
            new Requirement("boards", 4L)
        });

        private static Rink RinkB() => new Rink("HALA-B", new[]
        {
            new Requirement("sticks", 8L),
            new Requirement("balls", 10L),
            new Requirement("goals", 2L)
        });

        private static Rink RinkC() => new Rink("HALA-C", new[]
        {
            new Requirement("boards", 6L),
            new Requirement("balls", 4L)
        });

        [Test]
        public void TypicalPartialReceiptsReleaseReadyRinksAndListShortages()
        {
            var rinks = new[] { RinkB(), RinkC(), RinkA() };
            var receipts = new[]
            {
                new Receipt("r-late", "HALA-A", 40L, new[] { new ReceiptLine("balls", 2L) }),
                new Receipt("r-b2", "HALA-B", 25L, new[] { new ReceiptLine("balls", 4L) }),
                new Receipt("r-a2", "HALA-A", 20L, new[]
                {
                    new ReceiptLine("balls", 6L),
                    new ReceiptLine("boards", 1L),
                    new ReceiptLine("goals", 1L)
                }),
                new Receipt("r-a1", "HALA-A", 10L, new[]
                {
                    new ReceiptLine("sticks", 12L),
                    new ReceiptLine("goals", 1L),
                    new ReceiptLine("boards", 3L)
                }),
                new Receipt("r-b1", "HALA-B", 12L, new[]
                {
                    new ReceiptLine("sticks", 8L),
                    new ReceiptLine("goals", 1L)
                })
            };

            var result = FloorballRinkRelease.Evaluate(Pallets, rinks, receipts);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);
            Assert.IsFalse(result.Output.AllReady);

            Assert.AreEqual(1, result.Output.Ready.Count);
            var readyA = result.Output.Ready[0];
            Assert.AreEqual("HALA-A", readyA.RinkId);
            Assert.AreEqual(20L, readyA.ReadyMinute);
            Assert.AreEqual("r-a2", readyA.ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "balls", "boards", "goals" }, readyA.ClosedCategories);

            Assert.AreEqual(2, result.Output.Pending.Count);
            Assert.AreEqual("HALA-B", result.Output.Pending[0].RinkId);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 6L), new CategoryShortage("goals", 1L) },
                result.Output.Pending[0].Categories);

            Assert.AreEqual("HALA-C", result.Output.Pending[1].RinkId);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 4L), new CategoryShortage("boards", 6L) },
                result.Output.Pending[1].Categories);
        }

        [Test]
        public void LastDeliveryClosesTwoCategoriesAtOnce()
        {
            var rinks = new[]
            {
                new Rink("RINK-FINAL", new[]
                {
                    new Requirement("sticks", 12L),
                    new Requirement("balls", 6L),
                    new Requirement("goals", 2L),
                    new Requirement("boards", 4L)
                })
            };
            var receipts = new[]
            {
                new Receipt("r-open", "RINK-FINAL", 10L, new[]
                {
                    new ReceiptLine("sticks", 12L),
                    new ReceiptLine("balls", 6L),
                    new ReceiptLine("boards", 1L)
                }),
                new Receipt("r-close", "RINK-FINAL", 28L, new[]
                {
                    new ReceiptLine("goals", 2L),
                    new ReceiptLine("boards", 3L),
                    new ReceiptLine("sticks", 2L)
                })
            };

            var result = FloorballRinkRelease.Evaluate(Pallets, rinks, receipts);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsTrue(result.Output.AllReady);
            Assert.AreEqual(0, result.Output.Pending.Count);
            Assert.AreEqual(1, result.Output.Ready.Count);

            var ready = result.Output.Ready[0];
            Assert.AreEqual("RINK-FINAL", ready.RinkId);
            Assert.AreEqual(28L, ready.ReadyMinute);
            Assert.AreEqual("r-close", ready.ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "boards", "goals" }, ready.ClosedCategories);
        }

        [Test]
        public void SameMinutePreservesEventOrderAndBreaksOutputTiesOrdinal()
        {
            var rinks = new[]
            {
                new Rink("a-rink", new[] { new Requirement("sticks", 2L) }),
                new Rink("Z-rink", new[] { new Requirement("sticks", 1L) }),
                new Rink("B-rink", new[]
                {
                    new Requirement("balls", 1L),
                    new Requirement("goals", 1L)
                })
            };
            var receipts = new[]
            {
                new Receipt("r-z", "a-rink", 15L, new[] { new ReceiptLine("sticks", 2L) }),
                new Receipt("r-a", "a-rink", 15L, new[] { new ReceiptLine("sticks", 5L) }),
                new Receipt("r-m", "Z-rink", 15L, new[] { new ReceiptLine("sticks", 1L) }),
                new Receipt("r-b", "B-rink", 15L, new[] { new ReceiptLine("balls", 1L) }),
                new Receipt("r-c", "B-rink", 15L, new[] { new ReceiptLine("goals", 1L) })
            };

            var result = FloorballRinkRelease.Evaluate(Pallets, rinks, receipts);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsTrue(result.Output.AllReady);
            Assert.AreEqual(3, result.Output.Ready.Count);

            Assert.AreEqual("B-rink", result.Output.Ready[0].RinkId);
            Assert.AreEqual(15L, result.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("r-c", result.Output.Ready[0].ClosingReceiptId);
            CollectionAssert.AreEqual(new[] { "goals" }, result.Output.Ready[0].ClosedCategories);

            Assert.AreEqual("Z-rink", result.Output.Ready[1].RinkId);
            Assert.AreEqual(15L, result.Output.Ready[1].ReadyMinute);
            Assert.AreEqual("r-m", result.Output.Ready[1].ClosingReceiptId);

            Assert.AreEqual("a-rink", result.Output.Ready[2].RinkId);
            Assert.AreEqual(15L, result.Output.Ready[2].ReadyMinute);
            Assert.AreEqual("r-z", result.Output.Ready[2].ClosingReceiptId);
        }

        [Test]
        public void SurplusLargeDemandAndMaxMinuteDoNotOverflow()
        {
            var surplusRinks = new[] { new Rink("S", new[] { new Requirement("balls", 1L) }) };
            var surplusResult = FloorballRinkRelease.Evaluate(Pallets, surplusRinks, new[]
            {
                new Receipt("big-1", "S", 0L, new[] { new ReceiptLine("balls", long.MaxValue) }),
                new Receipt("big-2", "S", 1L, new[] { new ReceiptLine("balls", long.MaxValue) })
            });
            Assert.AreEqual(Outcome.Evaluated, surplusResult.Status);
            Assert.IsTrue(surplusResult.Output.AllReady);
            Assert.AreEqual(0L, surplusResult.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("big-1", surplusResult.Output.Ready[0].ClosingReceiptId);

            var hugeRinks = new[] { new Rink("H", new[] { new Requirement("balls", long.MaxValue) }) };
            var partialHuge = FloorballRinkRelease.Evaluate(Pallets, hugeRinks, new[]
            {
                new Receipt("h1", "H", 12L, new[] { new ReceiptLine("balls", long.MaxValue - 5L) })
            });
            Assert.AreEqual(Outcome.Evaluated, partialHuge.Status);
            Assert.IsFalse(partialHuge.Output.AllReady);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 5L) },
                partialHuge.Output.Pending[0].Categories);

            var closedHuge = FloorballRinkRelease.Evaluate(Pallets, hugeRinks, new[]
            {
                new Receipt("h1", "H", 12L, new[] { new ReceiptLine("balls", long.MaxValue - 5L) }),
                new Receipt("h2", "H", long.MaxValue, new[] { new ReceiptLine("balls", 5L) })
            });
            Assert.AreEqual(Outcome.Evaluated, closedHuge.Status);
            Assert.IsTrue(closedHuge.Output.AllReady);
            Assert.AreEqual(long.MaxValue, closedHuge.Output.Ready[0].ReadyMinute);
            Assert.AreEqual("h2", closedHuge.Output.Ready[0].ClosingReceiptId);

            var empty = FloorballRinkRelease.Evaluate(Pallets, Array.Empty<Rink>(), Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Evaluated, empty.Status);
            Assert.IsTrue(empty.Output.AllReady);
            Assert.AreEqual(0, empty.Output.Ready.Count);
            Assert.AreEqual(0, empty.Output.Pending.Count);

            var noReceipts = FloorballRinkRelease.Evaluate(Pallets, surplusRinks, Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Evaluated, noReceipts.Status);
            Assert.IsFalse(noReceipts.Output.AllReady);
            CollectionAssert.AreEqual(
                new[] { new CategoryShortage("balls", 1L) },
                noReceipts.Output.Pending[0].Categories);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = FloorballRinkRelease.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = FloorballRinkRelease.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = FloorballRinkRelease.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = FloorballRinkRelease.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatibleExtra = FloorballRinkRelease.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Rink>(),
                Array.Empty<Receipt>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.IsTrue(compatibleExtra.Output.AllReady);
        }

        [Test]
        public void RejectsInvalidIdsReferencesAndRanges()
        {
            var rinkA = RinkA();
            var rinkB = RinkB();
            var emptyRinks = Array.Empty<Rink>();
            var emptyReceipts = Array.Empty<Receipt>();
            var okReceipt = new Receipt("r1", "HALA-A", 1L, new[] { new ReceiptLine("sticks", 1L) });

            var invalidCases = new List<FloorballRinkRelease.Result>
            {
                FloorballRinkRelease.Evaluate(Pallets, null, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, emptyRinks, null),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink(null, new[] { new Requirement("balls", 1L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink(" ", new[] { new Requirement("balls", 1L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink(" HALA-A", new[] { new Requirement("balls", 1L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA, rinkA }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-A", null) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-A", Array.Empty<Requirement>()) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-A", new[] { new Requirement("balls ", 1L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-A", new[] { new Requirement("balls", 1L), new Requirement("balls", 2L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-A", new[] { new Requirement("balls", 0L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-A", new[] { new Requirement("balls", -3L) }) }, emptyReceipts),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("", "HALA-A", 1L, new[] { new ReceiptLine("sticks", 1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1 ", "HALA-A", 1L, new[] { new ReceiptLine("sticks", 1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { okReceipt, okReceipt }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "UNKNOWN", 1L, new[] { new ReceiptLine("sticks", 1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", -1L, new[] { new ReceiptLine("sticks", 1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", 1L, null) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", 1L, Array.Empty<ReceiptLine>()) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", 1L, new[] { new ReceiptLine(" sticks", 1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", 1L, new[] { new ReceiptLine("sticks", 1L), new ReceiptLine("sticks", 2L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA, rinkB }, new[] { new Receipt("r1", "HALA-B", 1L, new[] { new ReceiptLine("boards", 1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", 1L, new[] { new ReceiptLine("sticks", 0L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { rinkA }, new[] { new Receipt("r1", "HALA-A", 1L, new[] { new ReceiptLine("sticks", -1L) }) }),
                FloorballRinkRelease.Evaluate(Pallets, new[] { new Rink("HALA-X", new[] { new Requirement("balls", 1L) }) }, new[]
                {
                    new Receipt("close", "HALA-X", 5L, new[] { new ReceiptLine("balls", 1L) }),
                    new Receipt("bad-after-ready", "HALA-X", 10L, new[] { new ReceiptLine("balls", 0L) })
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
            var rinks = new[] { RinkB(), RinkA() };
            var receipts = new[]
            {
                new Receipt("r2", "HALA-B", 12L, new[] { new ReceiptLine("sticks", 4L), new ReceiptLine("goals", 2L) }),
                new Receipt("r1", "HALA-A", 10L, new[] { new ReceiptLine("sticks", 12L), new ReceiptLine("balls", 6L) }),
                new Receipt("r3", "HALA-A", 20L, new[] { new ReceiptLine("goals", 2L), new ReceiptLine("boards", 4L) })
            };
            var originalRinks = (Rink[])rinks.Clone();
            var originalReceipts = (Receipt[])receipts.Clone();

            var first = FloorballRinkRelease.Evaluate(Pallets, rinks, receipts);
            var second = FloorballRinkRelease.Evaluate(Pallets, rinks, receipts);

            Assert.AreEqual(Outcome.Evaluated, first.Status);
            Assert.AreEqual(Outcome.Evaluated, second.Status);
            Assert.AreEqual(first.Output.Ready.Count, second.Output.Ready.Count);
            Assert.AreEqual(first.Output.Ready[0].RinkId, second.Output.Ready[0].RinkId);
            Assert.AreEqual(first.Output.Ready[0].ReadyMinute, second.Output.Ready[0].ReadyMinute);
            Assert.AreEqual(first.Output.Ready[0].ClosingReceiptId, second.Output.Ready[0].ClosingReceiptId);
            CollectionAssert.AreEqual(first.Output.Ready[0].ClosedCategories, second.Output.Ready[0].ClosedCategories);
            Assert.AreEqual(first.Output.Pending[0].RinkId, second.Output.Pending[0].RinkId);
            CollectionAssert.AreEqual(first.Output.Pending[0].Categories, second.Output.Pending[0].Categories);
            CollectionAssert.AreEqual(originalRinks, rinks);
            CollectionAssert.AreEqual(originalReceipts, receipts);
        }
    }
}
