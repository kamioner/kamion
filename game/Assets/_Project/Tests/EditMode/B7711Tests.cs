using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletTrace;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic batch IDs, simulation minutes and masses in grams.
    public class B7711Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static Entry Add(string id, long minute, long grams) =>
            new Entry(id, Kind.Deposit, minute, grams);
        private static Entry Take(string id, long minute, long grams) =>
            new Entry(id, Kind.Withdrawal, minute, grams);

        [Test]
        public void RefusalPreservesPartialHeadForRetry()
        {
            var run = Replay(Bulk, new[] {
                Add("A", 0, 60), Take("T1", 1, 20), Add("B", 2, 50),
                Take("T2", 3, 91), Take("T3", 4, 70), Take("T4", 5, 20),
                Add("C", 6, 8)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            var trips = run.Result.Trips;
            Assert.AreEqual(4, trips.Count);
            Assert.AreEqual(("A", 20L), trips[0].Sources[0]);
            Assert.AreEqual(40L, trips[0].BalanceGrams);
            Assert.AreEqual("T2", trips[1].Id);
            Assert.AreEqual(Outcome.InsufficientStock, trips[1].Status);
            Assert.AreEqual(0, trips[1].Sources.Count);
            Assert.AreEqual(90L, trips[1].BalanceGrams);
            Assert.AreEqual(Outcome.Filled, trips[2].Status);
            Assert.AreEqual(2, trips[2].Sources.Count);
            Assert.AreEqual(("A", 40L), trips[2].Sources[0]);
            Assert.AreEqual(("B", 30L), trips[2].Sources[1]);
            Assert.AreEqual(20L, trips[2].BalanceGrams);
            Assert.AreEqual(("B", 20L), trips[3].Sources[0]);
            Assert.AreEqual(0L, trips[3].BalanceGrams);
            Assert.AreEqual(8L, run.Result.BalanceGrams);
        }

        [Test]
        public void ExactBoundaryAcrossMidnight()
        {
            var trips = Replay(Bulk | CargoFit.Feature.Pallets, new[] {
                Add("Z", 1438, 7), Add("A", 1439, 9),
                Take("X", 1440, 7), Take("Y", 1441, 1)
            }).Result.Trips;
            Assert.AreEqual(1, trips[0].Sources.Count);
            Assert.AreEqual(("Z", 7L), trips[0].Sources[0]);
            Assert.AreEqual(9L, trips[0].BalanceGrams);
            Assert.AreEqual(("A", 1L), trips[1].Sources[0]);
            Assert.AreEqual(8L, trips[1].BalanceGrams);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInput()
        {
            var input = new[] { Take("z", 0, 4), Add("a", 0, 3),
                Add("Z", 0, 1), Take("A", 0, 1) };
            var original = (Entry[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var trips = Replay(Bulk, input).Result.Trips;
                Assert.AreEqual("A", trips[0].Id);
                Assert.AreEqual(Outcome.InsufficientStock, trips[0].Status);
                Assert.AreEqual("z", trips[1].Id);
                Assert.AreEqual(("Z", 1L), trips[1].Sources[0]);
                Assert.AreEqual(("a", 3L), trips[1].Sources[1]);
                Assert.AreEqual(0L, trips[1].BalanceGrams);
                CollectionAssert.AreEqual(original, input);
            }
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Replay(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var flags = Replay(Bulk | (CargoFit.Feature)8, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Result);
            var incompatible = Replay(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void InvalidLogIsNotAShortage()
        {
            Assert.Throws<ArgumentNullException>(() => Replay(Bulk, null));
            Assert.Throws<ArgumentException>(() => Replay(Bulk, new[] { default(Entry) }));
            Assert.Throws<ArgumentException>(() => Replay(Bulk, new[] { Take(" ", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Replay(Bulk, new[] { Add(" X", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Replay(Bulk, new[] { Add("X", 0, 1), Add("X", 1, 2) }));
            Assert.Throws<ArgumentException>(() => Replay(Bulk, new[] { Take("T", 0, 1), Take("T", 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Bulk, new[] { Add("A", -1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Bulk, new[] { Add("A", 2, 1), Take("B", 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Bulk, new[] { Take("A", 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Bulk, new[] { Add("A", 0, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Bulk, new[] { new Entry("A", (Kind)5, 0, 1) }));
        }

        [Test]
        public void OnlyCurrentStockMustFitInLong()
        {
            Assert.AreEqual(0L, Replay(Bulk, Array.Empty<Entry>()).Result.BalanceGrams);
            Assert.Throws<OverflowException>(() => Replay(Bulk, new[] {
                Add("A", 0, long.MaxValue), Add("B", 1, 1)
            }));
            var report = Replay(Bulk, new[] {
                Add("A", 0, long.MaxValue), Take("T", 1, long.MaxValue),
                Add("B", long.MaxValue, long.MaxValue)
            }).Result;
            Assert.AreEqual(("A", long.MaxValue), report.Trips[0].Sources[0]);
            Assert.AreEqual(long.MaxValue, report.BalanceGrams);
        }
    }
}
