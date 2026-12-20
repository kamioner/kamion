using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoBibPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional warm-up sessions.
    public class B10506Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PeaksAreIndependentAndOrderedByOrdinalColorId()
        {
            var stock = new[] { ("b", 6), ("Z", 3), ("a", 0) };
            var bookings = new[]
            {
                new Reservation("3", "Z", 15, 25, 4),
                new Reservation("1", "Z", 10, 20, 2),
                new Reservation("2", "b", 10, 30, 5)
            };
            var result = Calculate(Pallets, stock, bookings);
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(3, result.Rows.Count);
            Assert.AreEqual(("Z", 6L, 3L), result.Rows[0]);
            Assert.AreEqual(("a", 0L, 0L), result.Rows[1]);
            Assert.AreEqual(("b", 5L, 0L), result.Rows[2]);
            var repeat = Calculate(Pallets, stock, bookings);
            CollectionAssert.AreEqual(result.Rows, repeat.Rows);
            Assert.AreEqual("3", bookings[0].Id);
            Assert.AreEqual(("b", 6), stock[0]);
        }

        [Test]
        public void ReturnAtMidnightFreesBibsBeforeIssue()
        {
            var result = Calculate(Pallets, new[] { ("r", 5) }, new[]
            {
                new Reservation("a", "r", 1440, 1450, 5),
                new Reservation("z", "r", 1430, 1440, 4),
                new Reservation("m", "r", 1435, 1445, 1)
            });
            Assert.AreEqual(("r", 6L, 1L), result.Rows[0]);
        }

        [Test]
        public void OverlapCanExceedInt32()
        {
            var result = Calculate(Pallets, new[] { ("r", 0) }, new[]
            {
                new Reservation("a", "r", 0, long.MaxValue, int.MaxValue),
                new Reservation("b", "r", 0, 1, 1)
            });
            Assert.AreEqual(("r", 2147483648L, 2147483648L), result.Rows[0]);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsNull(unknown.Rows);
            var blocked = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(Status.Incompatible, blocked.State);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialRows()
        {
            var stock = new[] { ("r", 1) };
            var valid = new Reservation("x", "r", 0, 1, 1);
            foreach (var bad in new[]
            {
                valid, new Reservation(" ", "r", 0, 1, 1),
                new Reservation("y", "R", 0, 1, 1),
                new Reservation("y", "r", -1, 1, 1),
                new Reservation("y", "r", 1, 1, 1),
                new Reservation("y", "r", 0, 1, 0)
            })
            {
                var result = Calculate(Pallets, stock, new[] { valid, bad });
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.Rows);
            }
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, null, null).State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new[] { ("r", -1) }, new[] { valid }).State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new[] { ("r", 1), ("r", 2) }, new[] { valid }).State);
        }
    }
}
