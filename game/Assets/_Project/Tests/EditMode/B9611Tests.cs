using System;
using Game.Gameplay;
using NUnit.Framework;
using Court = Game.Gameplay.ShuttleCourtRelease.Court;
using Receipt = Game.Gameplay.ShuttleCourtRelease.Receipt;

namespace Game.Tests.EditMode
{
    // Fictional tournament quantities and minutes (WORKING_VALUE).
    public sealed class B9611Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Court HallA() => new Court("A", new[] { ("net", 1L), ("post", 4L) });
        private static Court HallB() => new Court("B", new[] { ("floor", 2L), ("net", 1L), ("post", 4L) });

        [Test]
        public void TypicalPartialReceiptsReleaseReadyCourtsAndListShortages()
        {
            var courts = new[] { HallB(), HallA() };
            var receipts = new[]
            {
                new Receipt("r2", "B", 12, new[] { ("floor", 1L), ("post", 4L) }),
                new Receipt("r1", "A", 10, new[] { ("post", 2L) }),
                new Receipt("r3", "A", 20, new[] { ("net", 1L), ("post", 2L) }),
                new Receipt("r4", "B", 25, new[] { ("floor", 1L) })
            };

            var result = ShuttleCourtRelease.Evaluate(Pallets, courts, receipts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(1, result.Output.Ready.Count);
            Assert.AreEqual(("A", 20L), result.Output.Ready[0]);
            Assert.AreEqual(1, result.Output.Pending.Count);
            Assert.AreEqual("B", result.Output.Pending[0].CourtId);
            CollectionAssert.AreEqual(new[] { ("net", 1L) }, result.Output.Pending[0].Categories);
        }

        [Test]
        public void LastDeliveryClosesTwoCategoriesAtOnce()
        {
            var courts = new[] { new Court("C", new[] { ("line", 1L), ("net", 1L), ("post", 2L) }) };
            var receipts = new[]
            {
                new Receipt("a", "C", 5, new[] { ("post", 2L) }),
                new Receipt("b", "C", 8, new[] { ("line", 1L), ("net", 1L) })
            };

            var output = ShuttleCourtRelease.Evaluate(Pallets, courts, receipts).Output;
            Assert.AreEqual(1, output.Ready.Count);
            Assert.AreEqual(("C", 8L), output.Ready[0]);
            Assert.AreEqual(0, output.Pending.Count);
        }

        [Test]
        public void SameMinuteReceiptsFollowOrdinalIdAndKeepReadyMinute()
        {
            var courts = new[] { new Court("Z", new[] { ("net", 1L) }), new Court("a", new[] { ("net", 1L) }) };
            var receipts = new[]
            {
                new Receipt("z", "a", 7, new[] { ("net", 1L) }),
                new Receipt("m", "Z", 7, new[] { ("net", 1L) }),
                new Receipt("later", "Z", 9, new[] { ("net", 3L) })
            };

            var output = ShuttleCourtRelease.Evaluate(Pallets, courts, receipts).Output;
            Assert.AreEqual(("Z", 7L), output.Ready[0]);
            Assert.AreEqual(("a", 7L), output.Ready[1]);
            Assert.AreEqual(0, output.Pending.Count);
        }

        [Test]
        public void SurplusDoesNotOverflowAndEmptyReceiptsLeaveFullDemand()
        {
            var courts = new[] { new Court("S", new[] { ("post", 1L) }) };
            var ready = ShuttleCourtRelease.Evaluate(Pallets, courts,
                new[] { new Receipt("big", "S", 0, new[] { ("post", long.MaxValue) }) }).Output;
            Assert.AreEqual(("S", 0L), ready.Ready[0]);

            var pending = ShuttleCourtRelease.Evaluate(Pallets, courts, Array.Empty<Receipt>()).Output;
            Assert.AreEqual(0, pending.Ready.Count);
            CollectionAssert.AreEqual(new[] { ("post", 1L) }, pending.Pending[0].Categories);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = ShuttleCourtRelease.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Output);

            var rejected = ShuttleCourtRelease.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Output);

            var unknownBits = ShuttleCourtRelease.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);

            var extra = ShuttleCourtRelease.Evaluate(Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Court>(), Array.Empty<Receipt>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Status);
            Assert.AreEqual(0, extra.Output.Ready.Count);
        }

        [Test]
        public void RejectsInvalidCourtsAndReceipts()
        {
            var court = HallA();
            var emptyCourts = Array.Empty<Court>();
            var emptyReceipts = Array.Empty<Receipt>();
            var ok = new Receipt("r", "A", 1, new[] { ("post", 1L) });

            Assert.Throws<ArgumentNullException>(() => ShuttleCourtRelease.Evaluate(Pallets, null, emptyReceipts));
            Assert.Throws<ArgumentNullException>(() => ShuttleCourtRelease.Evaluate(Pallets, emptyCourts, null));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court, court }, emptyReceipts));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets,
                new[] { new Court(" ", new[] { ("post", 1L) }) }, emptyReceipts));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets,
                new[] { new Court("A", Array.Empty<(string, long)>()) }, emptyReceipts));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets,
                new[] { new Court("A", new[] { ("post", 1L), ("post", 2L) }) }, emptyReceipts));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets,
                new[] { new Court("A", new[] { ("post", 0L) }) }, emptyReceipts));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court }, new[] { ok, ok }));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court },
                new[] { new Receipt("r", "Z", 1, new[] { ("post", 1L) }) }));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court },
                new[] { new Receipt("r", "A", -1, new[] { ("post", 1L) }) }));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court },
                new[] { new Receipt("r", "A", 1, new[] { ("floor", 1L) }) }));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court },
                new[] { new Receipt("r", "A", 1, new[] { ("post", 0L) }) }));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court },
                new[] { new Receipt("r", "A", 1, Array.Empty<(string, long)>()) }));
            Assert.Throws<ArgumentException>(() => ShuttleCourtRelease.Evaluate(Pallets, new[] { court },
                new[] { new Receipt("r", "A", 1, new[] { ("post", 1L), ("post", 1L) }) }));
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var courts = new[] { HallB(), HallA() };
            var receipts = new[]
            {
                new Receipt("r2", "B", 12, new[] { ("floor", 1L), ("post", 4L) }),
                new Receipt("r1", "A", 10, new[] { ("post", 2L) }),
                new Receipt("r3", "A", 20, new[] { ("net", 1L), ("post", 2L) }),
                new Receipt("r4", "B", 25, new[] { ("floor", 1L) })
            };
            var originalCourts = courts.Clone();
            var originalReceipts = receipts.Clone();
            var first = ShuttleCourtRelease.Evaluate(Pallets, courts, receipts);
            var second = ShuttleCourtRelease.Evaluate(Pallets, courts, receipts);
            Assert.AreEqual(("A", 20L), first.Output.Ready[0]);
            CollectionAssert.AreEqual(first.Output.Ready, second.Output.Ready);
            Assert.AreEqual(first.Output.Pending[0].CourtId, second.Output.Pending[0].CourtId);
            CollectionAssert.AreEqual(first.Output.Pending[0].Categories, second.Output.Pending[0].Categories);
            CollectionAssert.AreEqual(originalCourts, courts);
            CollectionAssert.AreEqual(originalReceipts, receipts);
        }
    }
}
