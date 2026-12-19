using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotClose;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic deliveries, amounts and simulation minutes.
    public class B7615Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByPaymentDayAndCountsReplayOnce()
        {
            var history = new[]
            {
                new Confirmation("d", "a", 2, 101, 1439, 1440),
                new Confirmation("D", "Z", 3, 202, 1440, 1440),
                new Confirmation("late", "a", 9, 999, 1500, 2880),
                new Confirmation("end", "a", 4, 303, 1500, 2879),
                new Confirmation("early", "a", 1, 50, 0, 1439),
                new Confirmation("open", "B", 8, 808, 1440, null),
                new Confirmation("d", "a", 2, 101, 1439, 1440)
            };
            var original = (Confirmation[])history.Clone();
            var result = Close(Pallets, 1, history);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Report.Count);
            Assert.AreEqual("Z", result.Report[0].CollectionId);
            Assert.AreEqual(3L, result.Report[0].Cartons);
            Assert.AreEqual(202L, result.Report[0].Grosze);
            Assert.AreEqual("a", result.Report[1].CollectionId);
            Assert.AreEqual(6L, result.Report[1].Cartons);
            Assert.AreEqual(404L, result.Report[1].Grosze);
            Assert.AreEqual(50L, Close(Pallets, 0, history).Report[0].Grosze);
            Assert.AreEqual(999L, Close(Pallets, 2, history).Report[0].Grosze);
            Assert.AreEqual(0, Close(Pallets, 3, history).Report.Count);
            Assert.AreEqual(original, history);
        }

        [Test]
        public void RequiresPalletDeclaration()
        {
            var input = new[] { new Confirmation("x", "A", 1, 1, 0, 0) };
            var unknown = Close(null, 0, input);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Report);
            var blocked = Close(CargoFit.Feature.Refrigeration, 0, input);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Report);
        }

        [Test]
        public void RejectsConflictsBeforeFiltering()
        {
            var first = new Confirmation("x", "A", 1, 2, 0, 10);
            void Conflict(Confirmation other) =>
                Assert.Throws<ArgumentException>(() => Close(Pallets, 0, new[] { first, other }));

            Conflict(new Confirmation("x", "B", 1, 2, 0, 10));
            Conflict(new Confirmation("x", "A", 2, 2, 0, 10));
            Conflict(new Confirmation("x", "A", 1, 3, 0, 10));
            Conflict(new Confirmation("x", "A", 1, 2, 1, 10));
            Conflict(new Confirmation("x", "A", 1, 2, 0, 1440));
            Conflict(new Confirmation("x", "A", 1, 2, 0, null));
        }

        [Test]
        public void RejectsInvalidHistory()
        {
            var empty = Array.Empty<Confirmation>();
            Assert.Throws<ArgumentNullException>(() => Close(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Close(Pallets, -1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Close(Pallets, long.MaxValue, empty));
            void Invalid(Confirmation item) =>
                Assert.Throws<ArgumentException>(() => Close(Pallets, 0, new[] { item }));

            Invalid(new Confirmation(" ", "A", 1, 2, 0, 0));
            Invalid(new Confirmation("x", null, 1, 2, 0, 0));
            Invalid(new Confirmation("x", "A", 0, 2, 0, 0));
            Invalid(new Confirmation("x", "A", 1, -1, 0, 0));
            Invalid(new Confirmation("x", "A", 1, 2, -1, null));
            Invalid(new Confirmation("x", "A", 1, 2, 1, 0));
        }

        [Test]
        public void ChecksBothSumsAndHandlesLastMinute()
        {
            const long max = long.MaxValue;
            var extra = new Confirmation("y", "A", 1, 1, 0, 0);
            var boxes = new Confirmation("x", "A", max, 1, 0, 0);
            var money = new Confirmation("x", "A", 1, max, 0, 0);
            Assert.Throws<OverflowException>(() => Close(Pallets, 0, new[] { boxes, extra }));
            Assert.Throws<OverflowException>(() => Close(Pallets, 0, new[] { money, extra }));
            var last = new Confirmation("z", "A", max, max, max, max);
            var row = Close(Pallets, max / 1440, new[] { last, last }).Report[0];
            Assert.AreEqual(max, row.Cartons);
            Assert.AreEqual(max, row.Grosze);
        }
    }
}
