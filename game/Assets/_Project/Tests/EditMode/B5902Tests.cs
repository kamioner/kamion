using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GlazeBatchPick;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All sample inventory and order quantities are WORKING_VALUE.
    public class B5902Tests
    {
        private static Stock Row(string id, int free, string batch = "B", string calibre = "K",
            string shade = "S", string pattern = "P") =>
            new Stock(id, pattern, shade, calibre, batch, free);

        private static Result Pick(params Stock[] rows) => Check(F.Pallets, "P", 10, rows).Pick.Value;

        [Test]
        public void SmallestSufficientGroup()
        {
            var result = Check(F.Pallets | F.Refrigeration, "P", 10, new[]
            {
                Row("1", 9, "A"), Row("2", 7), Row("3", 5), Row("4", 14, "C"),
                Row("5", 10, pattern: "p")
            });
            Assert.AreEqual(V.Compatible, result.Fit);
            var pick = result.Pick.Value;
            Assert.AreEqual(Outcome.Ready, pick.Status);
            Assert.AreEqual(("S", "K", "B"), pick.Group.Value);
            Assert.AreEqual(2, pick.Remainder);
            Assert.AreEqual(0, pick.Shortfall);
        }

        [Test]
        public void SameShadeCannotCombineBatches()
        {
            var pick = Pick(Row("1", 6), Row("2", 7, "C"));
            Assert.AreEqual(Outcome.Shortage, pick.Status);
            Assert.AreEqual("C", pick.Group.Value.Batch);
            Assert.AreEqual(3, pick.Shortfall);
            Assert.AreEqual(0, pick.Remainder);
        }

        [Test]
        public void ShadeAndCalibreStaySeparate()
        {
            var pick = Pick(Row("1", 6, shade: "s"), Row("2", 6, calibre: "k"), Row("3", 6));
            Assert.AreEqual(4, pick.Shortfall);
            Assert.AreEqual(("S", "K", "B"), pick.Group.Value);
        }

        [Test]
        public void ExactOrdinalTieAndRepeatability()
        {
            var rows = new[] { Row("x", 10, "a"), Row("X", 10, "Z") };
            var pick = Pick(rows);
            Assert.AreEqual(Outcome.Ready, pick.Status);
            Assert.AreEqual(0, pick.Remainder);
            Assert.AreEqual("Z", pick.Group.Value.Batch);
            Assert.AreEqual(pick, Pick(rows));
            Assert.AreEqual(pick, Pick(rows[1], rows[0]));
            Assert.AreEqual(Row("x", 10, "a"), rows[0]);
            Assert.AreEqual(Row("X", 10, "Z"), rows[1]);
        }

        [Test]
        public void NoFreeStock()
        {
            var pick = Pick(Row("1", 0), Row("2", 12, pattern: "Q"));
            Assert.AreEqual(Outcome.Shortage, pick.Status);
            Assert.AreEqual(10, pick.Shortfall);
            Assert.IsFalse(pick.Group.HasValue);
            Assert.AreEqual(pick, Pick());
        }

        [Test]
        public void VehicleGatePrecedesValidation()
        {
            var unknown = Check(null, null, 0, null);
            var flags = Check((F)128, null, 0, null);
            var blocked = Check(F.None, null, 0, null);
            Assert.AreEqual(V.Unknown, unknown.Fit);
            Assert.AreEqual(V.Unknown, flags.Fit);
            Assert.AreEqual(V.Incompatible, blocked.Fit);
            Assert.IsFalse(unknown.Pick.HasValue);
            Assert.IsFalse(flags.Pick.HasValue);
            Assert.IsFalse(blocked.Pick.HasValue);
        }

        [Test]
        public void RejectsBadDefinitions()
        {
            Assert.AreEqual(Outcome.InvalidData, Pick(Row(null, 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", 1, " ")).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", 1, calibre: "")).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", 1, shade: null)).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", 1, pattern: null)).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", 10), Row("1", 1, "D")).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, " ", 1, new Stock[0]).Pick.Value.Status);
        }

        [Test]
        public void QuantityLimits()
        {
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", -1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, "P", 0, new Stock[0]).Pick.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, "P", -1, new Stock[0]).Pick.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Row("1", int.MaxValue), Row("2", 1)).Status);
            Assert.AreEqual(int.MaxValue - 10, Pick(Row("1", int.MaxValue - 1), Row("2", 1)).Remainder);
        }
    }
}
