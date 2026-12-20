using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VolleyballCourtOpen;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament quantities and simulation minutes.
    public class B9809Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialReceiptsKeepFirstOpeningAndExactOrdinalShortages()
        {
            var courts = new[]
            {
                new Court("a", new Item("posts", 3), new Item("Net", 2)),
                new Court("Z", new Item("balls", 4))
            };
            var receipts = new[]
            {
                new Receipt("z", "Z", 1439, new Item("balls", 1)),
                new Receipt("a", "a", 1439, new Item("posts", 1)),
                new Receipt("b", "Z", 1441, new Item("balls", 3)),
                new Receipt("c", "Z", 1442, new Item("balls", 1))
            };

            var result = Evaluate(Pallets, courts, receipts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Incomplete, result.Status);
            Assert.AreEqual(2, result.Courts.Count);
            Assert.AreEqual("Z", result.Courts[0].CourtId);
            Assert.AreEqual(1441L, result.Courts[0].Minute);
            Assert.IsEmpty(result.Courts[0].Missing);
            Assert.AreEqual("a", result.Courts[1].CourtId);
            Assert.IsNull(result.Courts[1].Minute);
            CollectionAssert.AreEqual(new[] { new Item("Net", 2), new Item("posts", 2) },
                result.Courts[1].Missing);
            var again = Evaluate(Pallets, courts, receipts);
            Assert.AreEqual(result.Status, again.Status);
            Assert.AreEqual(result.Courts[0].Minute, again.Courts[0].Minute);
            CollectionAssert.AreEqual(result.Courts[1].Missing, again.Courts[1].Missing);
            Assert.AreEqual("posts", courts[0].Required[0].Category);
            Assert.AreEqual(3L, courts[0].Required[0].Units);
            Assert.AreEqual("z", receipts[0].Id);
            Assert.AreEqual(3L, receipts[2].Items[0].Units);
        }

        [Test]
        public void LastReceiptCompletesTwoCategoriesTogether()
        {
            var courts = new[] { new Court("A", new Item("net", 2), new Item("posts", 4)) };
            var first = new Receipt("r1", "A", 10, new Item("net", 1), new Item("posts", 2));
            var last = new Receipt("r2", "A", 15, new Item("posts", 2), new Item("net", 1));
            var before = Evaluate(Pallets, courts, new[] { first });
            Assert.IsNull(before.Courts[0].Minute);
            CollectionAssert.AreEqual(new[] { new Item("net", 1), new Item("posts", 2) },
                before.Courts[0].Missing);
            var after = Evaluate(Pallets, courts, new[] { first, last });
            Assert.AreEqual(Outcome.Ready, after.Status);
            Assert.AreEqual(15L, after.Courts[0].Minute);
            Assert.IsEmpty(after.Courts[0].Missing);
        }

        [Test]
        public void SurplusCannotOverflowOrMoveOpeningFromZero()
        {
            var max = new Item("balls", long.MaxValue);
            var courts = new[] { new Court("A", max) };
            var result = Evaluate(Pallets, courts, new[]
            {
                new Receipt("z", "A", 0, new Item("balls", 1)),
                new Receipt("a", "A", 0, max),
                new Receipt("b", "A", long.MaxValue, max)
            });
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(0L, result.Courts[0].Minute);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(int flags, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = flags < 0 ? (CargoFit.Feature?)null : (CargoFit.Feature)flags;
            var result = Evaluate(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Courts);
        }

        [Test]
        public void NoReceiptsIsAValidShortage()
        {
            var court = new Court("A", new Item("net", 1));
            var result = Evaluate(Pallets, new[] { court }, Array.Empty<Receipt>());
            Assert.AreEqual(Outcome.Incomplete, result.Status);
            CollectionAssert.AreEqual(court.Required, result.Courts[0].Missing);
        }

        [Test]
        public void InvalidManifestOrEventDiscardsAllResultsEvenAfterOpening()
        {
            var line = new Item("net", 1);
            var court = new Court("A", line);
            var courts = new[] { court };
            var first = new Receipt("r", "A", 2, line);
            void Invalid(Court[] input, params Receipt[] events)
            {
                var result = Evaluate(Pallets, input, events);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Courts);
            }
            Invalid(null);
            Invalid(courts, null);
            Invalid(Array.Empty<Court>());
            Invalid(new[] { court, court });
            Invalid(new[] { new Court(" ", line) });
            Invalid(new[] { new Court("A") });
            Invalid(new[] { new Court("A", line, line) });
            Invalid(new[] { new Court("A", new Item(null, 1)) });
            Invalid(new[] { new Court("A", new Item("net", 0)) });
            Invalid(courts, first, first);
            Invalid(courts, first, new Receipt("s", "A", 1, line));
            Invalid(courts, new Receipt("s", "A", -1, line));
            Invalid(courts, new Receipt("", "A", 0, line));
            Invalid(courts, new Receipt("s", "a", 0, line));
            Invalid(courts, new Receipt("s", "A", 0));
            Invalid(courts, new Receipt("s", "A", 0, line, line));
            Invalid(courts, new Receipt("s", "A", 0, new Item("net", -1)));
            Invalid(courts, first, new Receipt("s", "A", 2, new Item("Net", 1)));
        }
    }
}
