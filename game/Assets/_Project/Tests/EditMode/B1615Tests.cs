using NUnit.Framework;
using System.Collections.Generic;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.PalletReturnBalance;

namespace Game.Tests.EditMode
{
    public class B1615Tests
    {
        [Test]
        public void BalancesByFormatAndStopsAtFirstShortage()
        {
            // WORKING_VALUE
            var initial = new Dictionary<string, int> { ["A"] = 1, ["B"] = 4 };
            var routes = new[] {
                new[] { (1, "A", 2), (2, "A", -1), (2, "B", -4) },
                new[] { (1, "A", -3), (2, "A", 2) }
            };
            const Feature p = Feature.Pallets;
            Result Move(params (int, string, int)[] moves) => Calculate(p, initial, moves);
            var complete = Calculate(p, initial, routes[0]);
            Assert.AreEqual(Status.Complete, complete.State);
            Assert.AreEqual(2, complete.FinalCounts["A"]);
            Assert.AreEqual(0, complete.FinalCounts["B"]);
            var shortage = Calculate(p, initial, routes[1]);
            Assert.AreEqual(Status.Shortage, shortage.State);
            Assert.AreEqual(0, shortage.MoveIndex);
            Assert.AreEqual(2L, shortage.Missing);
            Assert.IsNull(shortage.FinalCounts);
            Assert.IsTrue(Move((1, "B", -1), (1, "A", -2), (1, "A", 2)).MoveIndex == 1);
            Assert.IsTrue(Move((1, "A", 1), (1, "A", -2)).FinalCounts["A"] == 0);
            Assert.IsTrue(Move().FinalCounts["B"] == 4);
            Assert.IsTrue(initial["A"] == 1 && initial["B"] == 4 && initial.Count == 2);
            Assert.IsTrue(routes[0][0] == (1, "A", 2) && routes[1][0] == (1, "A", -3));
        }

        [Test]
        public void ChecksDeclarationBeforeInputAndRejectsBadData()
        {
            // WORKING_VALUE
            var initial = new Dictionary<string, int> { ["A"] = 1, ["B"] = 4 };
            var routes = new[] {
                new[] { (1, "A", 2), (2, "A", -1), (2, "B", -4) },
                new[] { (1, "A", -3), (2, "A", 2) }
            };
            const Feature p = Feature.Pallets;
            Assert.IsTrue(Calculate(null, null, null).State == Status.Unknown);
            Assert.IsTrue(Calculate(Feature.None, null, null).State == Status.Incompatible);
            Assert.IsTrue(Calculate((Feature)8, null, null).State == Status.Unknown);
            Assert.IsTrue(Calculate(p, null, routes[0]).State == Status.InvalidInput);
            Assert.IsTrue(Calculate(p, initial, null).State == Status.InvalidInput);
            Assert.IsTrue(Calculate(p, new Dictionary<string, int> { ["A"] = -1 }, routes[0]).State == Status.InvalidInput);
            Assert.IsTrue(Move((1, null, 1)).State == Status.InvalidInput);
            Assert.IsTrue(Move((1, " ", 1)).State == Status.InvalidInput);
            Assert.IsTrue(Move((1, "A", 0)).State == Status.InvalidInput);
            Assert.IsTrue(Move((-1, "A", 1)).State == Status.InvalidInput);
            Assert.IsTrue(Move((2, "A", 1), (1, "A", 1)).State == Status.InvalidInput);
        }

        [Test]
        public void HandlesIntegerLimits()
        {
            // WORKING_VALUE
            var initial = new Dictionary<string, int> { ["A"] = 1, ["B"] = 4 };
            var routes = new[] {
                new[] { (1, "A", 2), (2, "A", -1), (2, "B", -4) },
                new[] { (1, "A", -3), (2, "A", 2) }
            };
            const Feature p = Feature.Pallets;
            Result Move(params (int, string, int)[] moves) => Calculate(p, initial, moves);
            Assert.IsTrue(Move((1, "A", int.MaxValue)).State == Status.Overflow);
            Assert.IsTrue(Move((1, "C", int.MinValue)).Missing == 2147483648L);
            Assert.IsTrue(Move((1, "C", int.MaxValue)).FinalCounts["C"] == int.MaxValue);
        }
    }
}
