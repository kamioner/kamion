using NUnit.Framework;
using static Game.Gameplay.GelatoBay;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic bay IDs, equipment and simulation minutes.
    public class B6205Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;
        static Bay Free(string id) => new Bay(id, System.Array.Empty<(long, long)>());

        [Test]
        public void EquipmentPrecedesValidation()
        {
            Assert.AreEqual((Status.Unknown, (object)null), Gate(null));
            Assert.AreEqual((Status.Incompatible, (object)null), Gate(Feature.Pallets));
            Assert.AreEqual((Status.Incompatible, (object)null), Gate(Feature.Refrigeration));
            Assert.AreEqual((Status.Unknown, (object)null), Gate((Feature)128));
        }

        static (Status, object) Gate(Feature? declared)
        {
            var result = FindEarliest(declared, -1, 0, 0, 0, null);
            return (result.Outcome, result.Slot);
        }

        [Test]
        public void MergesUnsortedChainWithoutChangingInput()
        {
            var blocks = new (long, long)[] { (20, 40), (10, 25), (22, 23), (39, 50) };
            var bays = new[] { new Bay("A", blocks) };
            var result = FindEarliest(Both, 15, 0, 60, 10, bays);
            Assert.AreEqual(Status.Available, result.Outcome);
            Assert.AreEqual(("A", 50L, 60L), result.Slot);
            Assert.AreEqual(result, FindEarliest(Both, 15, 0, 60, 10, bays));
            Assert.AreEqual((20L, 40L), blocks[0]);
        }

        [Test]
        public void FitsBetweenBlocksAcrossMidnight()
        {
            var bays = new[] { new Bay("B", new (long, long)[] { (1400, 1435), (1445, 1500) }) };
            Assert.AreEqual(("B", 1435L, 1445L), FindEarliest(Both, 1435, 1420, 1500, 10, bays).Slot);
            Assert.AreEqual(Status.Infeasible, FindEarliest(Both, 1436, 1420, 1500, 10, bays).Outcome);
        }

        [Test]
        public void EarliestThenOrdinalRegardlessOfOrder()
        {
            var late = new Bay("A", new (long, long)[] { (0, 20) });
            var bays = new[] { Free("a"), late, Free("Z") };
            var result = FindEarliest(Both, 0, 10, 30, 5, bays);
            Assert.AreEqual(("Z", 10L, 15L), result.Slot);
            Assert.AreEqual("a", bays[0].Id);
            Assert.AreEqual(result, FindEarliest(Both, 0, 10, 30, 5, new[] { Free("Z"), Free("a"), late }));
        }

        [Test]
        public void RejectsMalformedScheduleEvenAfterValidCandidate()
        {
            var a = Free("A");
            foreach (var bad in new[] { a, Free(" "), Free(" B"), new Bay("B", null),
                         new Bay("B", new (long, long)[] { (0, 0) }),
                         new Bay("B", new (long, long)[] { (-1, 2) }),
                         new Bay("B", new (long, long)[] { (8, 7) }) })
            {
                var result = FindEarliest(Both, 0, 0, 10, 1, new[] { a, bad });
                Assert.AreEqual(Status.InvalidData, result.Outcome);
                Assert.IsNull(result.Slot);
            }
        }

        [Test]
        public void InvalidRangesDifferFromNoCapacity()
        {
            var bays = new[] { Free("A") };
            Assert.AreEqual(Status.InvalidData, FindEarliest(Both, -1, 0, 5, 1, bays).Outcome);
            Assert.AreEqual(Status.InvalidData, FindEarliest(Both, 0, -1, 5, 1, bays).Outcome);
            Assert.AreEqual(Status.InvalidData, FindEarliest(Both, 0, 5, 5, 1, bays).Outcome);
            Assert.AreEqual(Status.InvalidData, FindEarliest(Both, 0, 0, 5, 0, bays).Outcome);
            Assert.AreEqual(Status.InvalidData, FindEarliest(Both, 0, 0, 5, 1, null).Outcome);
            Assert.AreEqual(Status.Infeasible, FindEarliest(Both, 0, 0, 5, 1, new Bay[0]).Outcome);
        }

        [Test]
        public void NeverWrapsEndMinute()
        {
            const long end = long.MaxValue;
            var bays = new[] { Free("A") };
            Assert.AreEqual(("A", end - 1, end), FindEarliest(Both, end - 1, 0, end, 1, bays).Slot);
            var result = FindEarliest(Both, end - 1, 0, end, 2, bays);
            Assert.AreEqual(Status.Infeasible, result.Outcome);
            Assert.IsNull(result.Slot);
        }
    }
}
