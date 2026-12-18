using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FoldCrateMidnight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, quantities and example timestamps.
    public class B6315Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static Stock[] Opening() => new[]
        {
            new Stock("shop", "B", 2), new Stock("shop", "A", 5),
            new Stock("Wash", "A", 1)
        };

        [Test]
        public void MidnightAndRepeatability()
        {
            var rows = Opening();
            var moves = new[]
            {
                new Transfer("next", 2880, "Wash", "shop", "A", 1),
                new Transfer("last", 2879, "Wash", "shop", "A", 4),
                new Transfer("old", 1439, "shop", "Wash", "A", 5),
                new Transfer("first", 1440, "shop", "Wash", "A", 3),
                new Transfer("other", 1441, "shop", "Wash", "B", 2)
            };
            var original = (Transfer[])moves.Clone();
            var result = Close(P, 1440, rows, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Closed, result.Status);
            var expected = new[] { new Stock("Wash", "A", 0), new Stock("Wash", "B", 2),
                new Stock("shop", "A", 6), new Stock("shop", "B", 0) };
            CollectionAssert.AreEqual(expected, result.Closing);
            CollectionAssert.AreEqual(expected, Close(P, 1440, rows, moves).Closing);
            CollectionAssert.AreEqual(Opening(), rows);
            CollectionAssert.AreEqual(original, moves);
            Assert.AreEqual(Outcome.InsufficientStock, Close(P, 2880, result.Closing, moves).Status);
        }

        [Test]
        public void JournalOrderAndImmediateDeficit()
        {
            var z = new Transfer("z", 1, "shop", "Wash", "A", 2);
            var a = new Transfer("a", 1, "Wash", "shop", "A", 3);
            Assert.AreEqual(Outcome.Closed, Close(P, 0, Opening(), new[] { z, a }).Status);
            var deficit = Close(P, 0, Opening(), new[] { a, z });
            Assert.AreEqual(Outcome.InsufficientStock, deficit.Status);
            Assert.IsNull(deficit.Closing);
        }

        [Test]
        public void RejectedCargo()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict verdict)
            {
                var result = Close(declared, 0, Opening(), new Transfer[0]);
                Assert.AreEqual(verdict, result.Fit);
                Assert.AreEqual(Outcome.CargoRejected, result.Status);
                Assert.IsNull(result.Closing);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            void Invalid(long start, Stock[] rows, params Transfer[] moves)
            {
                var result = Close(P, start, rows, moves);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Closing);
            }
            var row = Opening()[0];
            Invalid(0, null);
            Invalid(0, Opening(), null);
            Invalid(0, new Stock[0]);
            Invalid(0, new[] { row, row });
            Invalid(0, new[] { new Stock(" ", "A", 1) });
            Invalid(0, new[] { new Stock("shop", null, 1) });
            Invalid(0, new[] { new Stock("shop", "A", -1) });
            Invalid(0, new[] { row, new Stock("Wash", "B", long.MaxValue) });
            Invalid(-1440, Opening());
            Invalid(1, Opening());
            Invalid(long.MaxValue / 1440 * 1440, Opening());
            var move = new Transfer("x", 0, "shop", "Wash", "A", 1);
            Invalid(0, Opening(), move, move);
            Invalid(0, Opening(), new Transfer("", 0, "shop", "Wash", "A", 1));
            Invalid(0, Opening(), new Transfer("x", -1, "shop", "Wash", "A", 1));
            Invalid(0, Opening(), new Transfer("x", 0, "shop", "Wash", "A", 0));
            Invalid(0, Opening(), new Transfer("x", 0, "shop", "shop", "A", 1));
            Invalid(0, Opening(), new Transfer("x", 0, "shop", "wash", "A", 1));
            Invalid(0, Opening(), new Transfer("x", 0, "shop", "Wash", "C", 1));
        }

        [Test]
        public void MaximumTypeTotal()
        {
            var rows = new[] { new Stock("A", "X", long.MaxValue), new Stock("B", "X", 0) };
            var result = Close(P, 0, rows, new[] { new Transfer("m", 0, "A", "B", "X", long.MaxValue) });
            Assert.AreEqual(Outcome.Closed, result.Status);
            Assert.AreEqual(0L, result.Closing[0].Count);
            Assert.AreEqual(long.MaxValue, result.Closing[1].Count);
        }
    }
}
