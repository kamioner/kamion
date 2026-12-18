using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetRest;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs, moves and durations.
    public class B4910Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static Move In(string id, long at) => new Move(id, "R", at, true);
        private static Move Out(string id, long at) => new Move(id, "R", at, false);
        private static Result One(long rest, params Move[] moves) =>
            Evaluate(P, "R", rest, new[] { "A" }, moves);

        [Test]
        public void ReentryAcrossMidnight()
        {
            var ids = new[] { "a", "Z" };
            var moves = new[] { In("Z", 1420), Out("Z", 1432), In("a", 1433), In("Z", 1440) };
            var r = Evaluate(P, "R", 10, ids, moves);
            Assert.AreEqual(Status.Ready, r.State);
            Assert.AreEqual(1450L, r.StartMinute);
            Assert.AreEqual("Z", r.Batches[0].BatchId);
            var stay = r.Batches[0].First.Value;
            Assert.AreEqual(1420L, stay.From);
            Assert.AreEqual(1430L, stay.ReadyAt);
            Assert.AreEqual(1432L, stay.Until);
            Assert.AreEqual(1443L, r.Batches[1].First.Value.ReadyAt);
            Assert.IsNull(r.Batches[1].First.Value.Until);
            Assert.AreEqual(r.StartMinute, Evaluate(P, "R", 10, ids, moves).StartMinute);
            Assert.AreEqual("a", ids[0]);
            Assert.AreEqual(1432L, moves[1].Minute);
        }

        [Test]
        public void SameMinuteReentryResetsShortStay()
        {
            var r = One(5, In("A", 0), Out("A", 4), In("A", 4));
            Assert.AreEqual(4L, r.Batches[0].First.Value.From);
            Assert.AreEqual(9L, r.StartMinute);
        }

        [Test]
        public void ExactRestAtExit()
        {
            var r = One(5, In("A", 0), Out("A", 5));
            Assert.AreEqual(5L, r.Batches[0].First.Value.ReadyAt);
            Assert.AreEqual(Status.Infeasible, r.State);
            Assert.IsNull(r.StartMinute);
        }

        [Test]
        public void DisjointAndTouchingWindows()
        {
            foreach (long at in new[] { 5L, 10L })
            {
                var r = Evaluate(P, "R", 5, new[] { "A", "B" },
                    new[] { In("A", 0), In("B", at), Out("A", 10) });
                Assert.AreEqual(Status.Infeasible, r.State);
                Assert.IsNull(r.StartMinute);
                Assert.AreEqual(at + 5, r.Batches[1].First.Value.ReadyAt);
            }
        }

        [Test]
        public void MissingAndWrongRoom()
        {
            var r = Evaluate(P, "R", 1, new[] { "A", "B", "C" },
                new[] { In("X", 0), new Move("A", "r", 0, true), In("B", 0) });
            Assert.AreEqual(Status.Infeasible, r.State);
            Assert.IsNull(r.Batches[0].First);
            Assert.AreEqual(1L, r.Batches[1].First.Value.ReadyAt);
            Assert.IsNull(r.Batches[2].First);
            Assert.AreEqual(Status.Infeasible, One(1).State);
        }

        [Test]
        public void TimeLimits()
        {
            Assert.AreEqual(0L, One(0, In("A", 0)).StartMinute);
            Assert.AreEqual(long.MaxValue, One(1, In("A", long.MaxValue - 1)).StartMinute);
            Assert.AreEqual(Status.InvalidData, One(1, In("A", long.MaxValue)).State);
            Assert.AreEqual(Status.Infeasible, One(2, In("A", long.MaxValue - 1), Out("A", long.MaxValue)).State);
        }

        [Test]
        public void InvalidDefinitions()
        {
            foreach (var ids in new[] { null, new string[0], new[] { "A", "A" }, new[] { " " } })
                Assert.AreEqual(Status.InvalidData, Evaluate(P, "R", 1, ids, new Move[0]).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(P, "", 1, new[] { "A" }, new Move[0]).State);
            Assert.AreEqual(Status.InvalidData, One(-1).State);
            Assert.AreEqual(Status.InvalidData, One(1, null).State);
        }

        [Test]
        public void InvalidHistory()
        {
            Assert.AreEqual(Status.InvalidData, One(1, In(null, 0)).State);
            Assert.AreEqual(Status.InvalidData, One(1, new Move("A", "", 0, true)).State);
            Assert.AreEqual(Status.InvalidData, One(1, In("A", -1)).State);
            Assert.AreEqual(Status.InvalidData, One(1, Out("A", 0)).State);
            Assert.AreEqual(Status.InvalidData, One(1, In("A", 2), Out("A", 1)).State);
            Assert.AreEqual(Status.InvalidData, One(1, In("A", 0), new Move("A", "X", 3, false)).State);
            Assert.AreEqual(Status.InvalidData, One(1, In("A", 0), In("A", 3), Out("A", 3)).State);
        }

        [Test]
        public void CargoFirst()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var r = Evaluate(feature, null, -1, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? Status.Incompatible : Status.Unknown, r.State);
                Assert.IsNull(r.StartMinute);
                Assert.AreEqual(0, r.Batches.Count);
            }
            Assert.AreEqual(Status.Ready, One(1, In("A", 0)).State);
        }
    }
}
