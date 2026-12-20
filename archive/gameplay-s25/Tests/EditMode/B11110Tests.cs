using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DartsLaneRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament receipts.
    public class B11110Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static (string, IReadOnlyList<Item>) Lane(string id, params Item[] items)
            => (id, items);

        private static Receipt Drop(string id, long minute, params Item[] items)
            => new Receipt(id, "A", minute, items);

        [Test]
        public void PartialReceiptsKeepFirstMinuteAndOrdinalShortages()
        {
            var lanes = new[] {
                Lane("a", new Item("tarcza", 3), new Item("mata", 2)),
                Lane("A", new Item("tarcza", 2))
            };
            var receipts = new[] {
                Drop("z", 1439, new Item("tarcza", 1)),
                new Receipt("b", "a", 1439, new[] { new Item("tarcza", 1) }),
                Drop("a", 1441, new Item("tarcza", 1)),
                Drop("d", 1450, new Item("tarcza", 3))
            };
            for (int i = 0; i < 2; i++)
            {
                var result = Evaluate(Pallets, lanes, receipts);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Status.Incomplete, result.State);
                Assert.AreEqual(2, result.Lanes.Count);
                Assert.AreEqual("A", result.Lanes[0].LaneId);
                Assert.AreEqual(1441L, result.Lanes[0].ReadyMinute);
                Assert.AreEqual(0, result.Lanes[0].Missing.Count);
                Assert.AreEqual("a", result.Lanes[1].LaneId);
                Assert.AreEqual(null, result.Lanes[1].ReadyMinute);
                Assert.AreEqual(2, result.Lanes[1].Missing.Count);
                Assert.AreEqual(new Item("mata", 2), result.Lanes[1].Missing[0]);
                Assert.AreEqual(new Item("tarcza", 2), result.Lanes[1].Missing[1]);
                Assert.AreEqual("a", lanes[0].Item1);
                Assert.AreEqual(new Item("tarcza", 3), lanes[0].Item2[0]);
                Assert.AreEqual("z", receipts[0].Id);
                Assert.AreEqual(new Item("tarcza", 1), receipts[0].Items[0]);
            }
        }

        [Test]
        public void FinalReceiptCompletesBothCategories()
        {
            var lanes = new[] { Lane("A", new Item("mata", 2), new Item("tarcza", 3)) };
            var first = Drop("1", 0, new Item("mata", 1), new Item("tarcza", 2));
            var last = Drop("2", 12, new Item("mata", 1), new Item("tarcza", 1));
            var before = Evaluate(Pallets, lanes, new[] { first }).Lanes[0];
            Assert.AreEqual(null, before.ReadyMinute);
            Assert.AreEqual(2, before.Missing.Count);
            Assert.AreEqual(new Item("mata", 1), before.Missing[0]);
            Assert.AreEqual(new Item("tarcza", 1), before.Missing[1]);
            var after = Evaluate(Pallets, lanes, new[] { first, last });
            Assert.AreEqual(Status.Ready, after.State);
            Assert.AreEqual(12L, after.Lanes[0].ReadyMinute);
            Assert.AreEqual(0, after.Lanes[0].Missing.Count);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.Blocked, unknown.State);
            Assert.AreEqual(null, unknown.Lanes);
            var rejected = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Status.Blocked, rejected.State);
            Assert.AreEqual(null, rejected.Lanes);
        }

        [Test]
        public void InvalidManifestHasNoPartialResult()
        {
            var item = new Item("mata", 1);
            var lane = Lane("A", item);
            var valid = Drop("1", 2, item);
            void Reject((string, IReadOnlyList<Item>)[] lanes, params Receipt[] receipts)
            {
                var result = Evaluate(Pallets, lanes, receipts);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.AreEqual(null, result.Lanes);
            }

            Reject(null);
            Reject(new[] { lane }, null);
            Reject(new[] { lane, lane });
            Reject(new[] { Lane(" ", item) });
            Reject(new[] { Lane("A") });
            Reject(new[] { Lane("A", item, item) });
            Reject(new[] { Lane("A", new Item(null, 1)) });
            Reject(new[] { Lane("A", new Item("mata", 0)) });
            Reject(new[] { lane }, valid, valid);
            Reject(new[] { lane }, Drop("", 0, item));
            Reject(new[] { lane }, Drop("1", -1, item));
            Reject(new[] { lane }, valid, Drop("2", 1, item));
            Reject(new[] { lane }, new Receipt("1", "a", 0, new[] { item }));
            Reject(new[] { lane }, Drop("1", 0));
            Reject(new[] { lane }, Drop("1", 0, new Item("inna", 1)));
            Reject(new[] { lane }, Drop("1", 0, new Item("mata", -1)));
            Reject(new[] { lane }, valid, Drop("2", 2, new Item("mata", long.MaxValue)));
        }

        [Test]
        public void EmptyHistoryAndMaximumQuantityAreValid()
        {
            var item = new Item("mata", long.MaxValue);
            var lanes = new[] { Lane("A", item) };
            var empty = Evaluate(Pallets, lanes, new Receipt[0]);
            Assert.AreEqual(Status.Incomplete, empty.State);
            Assert.AreEqual(item, empty.Lanes[0].Missing[0]);
            var full = Evaluate(Pallets, lanes, new[] { Drop("1", 0, item) });
            Assert.AreEqual(Status.Ready, full.State);
            Assert.AreEqual(0L, full.Lanes[0].ReadyMinute);
        }
    }
}
