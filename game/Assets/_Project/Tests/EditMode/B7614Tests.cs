using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuzzleDepotCrates;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample IDs and simulation minutes.
    public sealed class B7614Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Holders = { "auto", "sklep", "magazyn" };
        private static readonly Crate[] Crates = { new Crate("a", "auto"), new Crate("Z", "magazyn") };

        [Test]
        public void ReplaysTiesAndRejectsWrongSenderWithoutResettingClock()
        {
            var events = new[] {
                new Transfer("a", "auto", "sklep", 1439),
                new Transfer("a", "sklep", "magazyn", 1439),
                new Transfer("a", "auto", "sklep", 1440),
                new Transfer("Z", "magazyn", "auto", 1442),
                new Transfer("a", "magazyn", "auto", 1443)
            };
            var original = (Transfer[])events.Clone();
            var check = Inspect(Pallets, Holders, Crates, events, 1442);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            var report = check.Result;
            Assert.AreEqual(4, report.History.Count);
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(original[i], report.History[i].Event);
                Assert.AreEqual(i != 2, report.History[i].Accepted);
            }
            Assert.AreEqual(("Z", "auto", (long?)0), report.States[0]);
            Assert.AreEqual(("a", "magazyn", (long?)3), report.States[1]);
            Assert.AreEqual(original, events);
            Assert.AreEqual("a", Crates[0].Id);
        }

        [Test]
        public void EmptyHistoryHasNoTransferAge()
        {
            var report = Inspect(Pallets, Holders, Crates, Array.Empty<Transfer>(), 55).Result;
            Assert.AreEqual(0, report.History.Count);
            Assert.AreEqual(2, report.States.Count);
            Assert.AreEqual(("a", "auto", (long?)null), report.States[1]);
        }

        [Test]
        public void RepeatIsAnEventAndLaterReturnStillWorks()
        {
            var first = new Transfer("a", "auto", "sklep", 0);
            var events = new[] { first, first, new Transfer("a", "sklep", "auto", 0) };
            var report = Inspect(Pallets, Holders, Crates, events, long.MaxValue).Result;
            Assert.AreEqual(3, report.History.Count);
            Assert.IsFalse(report.History[1].Accepted);
            Assert.IsTrue(report.History[2].Accepted);
            Assert.AreEqual(("a", "auto", (long?)long.MaxValue), report.States[1]);
        }

        [Test]
        public void InvalidDefinitionsFail()
        {
            var empty = Array.Empty<Transfer>();
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { "auto", "auto" }, Array.Empty<Crate>(), empty, 0));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Holders, new[] { Crates[0], Crates[0] }, empty, 0));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Holders, new[] { new Crate(" ", "auto") }, empty, 0));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Holders, new[] { new Crate("a", "obcy") }, empty, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Inspect(Pallets, Holders, Crates, empty, -1));
            Assert.Throws<ArgumentNullException>(() => Inspect(Pallets, Holders, Crates, null, 0));
        }

        [Test]
        public void InvalidEventsFail()
        {
            void Invalid(params Transfer[] events) =>
                Assert.Throws<ArgumentException>(() => Inspect(Pallets, Holders, Crates, events, 2));
            Invalid(new Transfer("A", "auto", "sklep", 0));
            Invalid(new Transfer("a", "auto", "obcy", 0));
            Invalid(new Transfer("a", "auto", "auto", 0));
            Invalid(new Transfer("a", "auto", "sklep", -1));
            Invalid(new Transfer("a", "auto", "sklep", 2), new Transfer("a", "sklep", "auto", 1));
        }

        [Test]
        public void MissingDeclaration()
        {
            var check = Inspect(null, Holders, Crates, Array.Empty<Transfer>(), 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, check.Status);
            Assert.IsNull(check.Result);
        }

        [Test]
        public void NoPalletSupport()
        {
            var check = Inspect(CargoFit.Feature.None, Holders, Crates, Array.Empty<Transfer>(), 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, check.Status);
            Assert.IsNull(check.Result);
        }
    }
}
