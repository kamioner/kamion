using NUnit.Framework;
using static Game.Gameplay.BerryHarvest;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional harvests and orders.
    public class B6801Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        private static void Check(Result result, Outcome status, long? minute = null,
            long? surplus = null, long? shortage = null, params Feature[] missing)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(minute, result.ReadyMinute);
            Assert.AreEqual(surplus, result.SurplusCrates);
            Assert.AreEqual(shortage, result.ShortageCrates);
            CollectionAssert.AreEqual(missing, result.Missing);
        }

        [Test]
        public void IncludesWholeMinuteOnlyAndPreservesInput()
        {
            var rows = new[] { new Harvest("b", 1441, 3), new Harvest("c", 1442, 20),
                new Harvest("a", 1441, 4), new Harvest("A", 1439, 6) };
            var original = (Harvest[])rows.Clone();
            Check(Evaluate(Both, 2, 5, rows), Outcome.Ready, 1441, 3);
            Check(Evaluate(Both, 2, 5, rows), Outcome.Ready, 1441, 3);
            CollectionAssert.AreEqual(original, rows);
            System.Array.Reverse(rows);
            Check(Evaluate(Both, 2, 5, rows), Outcome.Ready, 1441, 3);
        }

        [Test]
        public void ExactAtStart()
        {
            Check(Evaluate(Both | Feature.LooseBulk, 1, 5, new[] { new Harvest("x", 0, 5) }),
                Outcome.Ready, 0, 0);
        }

        [Test]
        public void LastMinuteAndMaximumCount()
        {
            Check(Evaluate(Both, long.MaxValue, 1, new[] { new Harvest("x", long.MaxValue, 1),
                new Harvest("y", 0, long.MaxValue - 1) }), Outcome.Ready, long.MaxValue, 0);
        }

        [Test]
        public void ShortageAtEnd()
        {
            Check(Evaluate(Both, 2, 5, new[] { new Harvest("x", 2, 4), new Harvest("y", 2, 5) }),
                Outcome.Shortage, shortage: 1);
            Check(Evaluate(Both, 2, 5, new Harvest[0]), Outcome.Shortage, shortage: 10);
        }

        [Test]
        public void CargoTakesPrecedence()
        {
            Check(Evaluate(null, 0, 0, null), Outcome.Unknown);
            Check(Evaluate((Feature)8, 1, 1, null), Outcome.Unknown);
            Check(Evaluate(Feature.None, 1, 1, null), Outcome.Incompatible,
                missing: new[] { Feature.Pallets, Feature.Refrigeration });
        }

        [TestCase(Feature.Pallets, Feature.Refrigeration)]
        [TestCase(Feature.Refrigeration, Feature.Pallets)]
        public void MissingOne(Feature declared, Feature absent)
        {
            Check(Evaluate(declared, 1, 1, new[] { new Harvest("x", 0, 1) }),
                Outcome.Incompatible, missing: new[] { absent });
        }

        [TestCase(null, 0, 1)]
        [TestCase("", 0, 1)]
        [TestCase(" ", 0, 1)]
        [TestCase(" x", 0, 1)]
        [TestCase("x", -1, 1)]
        [TestCase("x", 0, 0)]
        [TestCase("x", 0, -1)]
        [TestCase("duplicate", 2, 1)]
        public void InvalidEvenAfterTarget(string id, int minute, int crates)
        {
            Check(Evaluate(Both, 1, 1, new[] { new Harvest("duplicate", 0, 1),
                new Harvest(id, minute, crates) }), Outcome.InvalidData);
        }

        [Test]
        public void InvalidOrderOrForecast()
        {
            var rows = new Harvest[0];
            Check(Evaluate(Both, 1, 1, null), Outcome.InvalidData);
            Check(Evaluate(Both, 0, 1, rows), Outcome.InvalidData);
            Check(Evaluate(Both, -1, 1, rows), Outcome.InvalidData);
            Check(Evaluate(Both, 1, 0, rows), Outcome.InvalidData);
            Check(Evaluate(Both, 1, -1, rows), Outcome.InvalidData);
        }

        [Test]
        public void Overflow()
        {
            Check(Evaluate(Both, long.MaxValue, 2, new Harvest[0]), Outcome.InvalidData);
            Check(Evaluate(Both, 1, 1, new[] { new Harvest("x", 0, long.MaxValue),
                new Harvest("y", 1, 1) }), Outcome.InvalidData);
        }
    }
}
