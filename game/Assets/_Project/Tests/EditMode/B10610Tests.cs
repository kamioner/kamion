using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SquashCourtRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament quantities and simulation minutes.
    public class B10610Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialReceiptsPreserveFirstMinuteAndOrdinalMissingIds()
        {
            var courts = new[] {
                new Court("a", new Item("balls", 2), new Item("Tape", 1), new Item("goggles", 1)),
                new Court("Z", new Item("balls", 3))
            };
            var events = new[] {
                new Receipt("z", "Z", 1439, new Item("balls", 1)),
                new Receipt("b", "a", 1439, new Item("goggles", 1), new Item("balls", 1)),
                new Receipt("c", "Z", 1442, new Item("balls", 2)),
                new Receipt("d", "Z", 1500, new Item("balls", 1))
            };
            var result = Evaluate(Pallets, courts, events);
            Assert.IsTrue(result.Status == CargoFit.Verdict.Compatible);
            Assert.IsTrue(result.Courts.Count == 2);
            var first = result.Courts[0];
            var second = result.Courts[1];
            Assert.IsTrue(first.CourtId == "Z");
            Assert.IsTrue(first.ReadyMinute == 1442);
            Assert.IsTrue(first.Missing.Count == 0);
            Assert.IsTrue(second.CourtId == "a");
            Assert.IsTrue(second.ReadyMinute == null);
            Assert.IsTrue(second.Missing.Count == 2);
            Assert.IsTrue(second.Missing[0] == "Tape");
            Assert.IsTrue(second.Missing[1] == "balls");
        }

        [Test]
        public void LastReceiptCompletesTwoCategoriesRepeatably()
        {
            var courts = new[] { new Court("A", new Item("tape", 3), new Item("balls", 2)) };
            var events = new[] {
                new Receipt("z", "A", 10, new Item("tape", 2), new Item("balls", 1)),
                new Receipt("a", "A", 17, new Item("balls", 1), new Item("tape", 1))
            };
            var before = Evaluate(Pallets, courts, new[] { events[0] }).Courts[0];
            Assert.IsTrue(before.ReadyMinute == null);
            Assert.IsTrue(before.Missing.Count == 2);
            for (int i = 0; i < 2; i++)
            {
                var after = Evaluate(Pallets, courts, events).Courts[0];
                Assert.IsTrue(after.ReadyMinute == 17);
                Assert.IsTrue(after.Missing.Count == 0);
            }
            Assert.IsTrue(events[0].Id == "z" && events[0].Items[0].Units == 2);
            Assert.IsTrue(courts[0].Required[0].Units == 3);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.IsTrue(unknown.Status == CargoFit.Verdict.Unknown);
            Assert.IsTrue(unknown.Courts == null);
            var blocked = Evaluate(CargoFit.Feature.None, null, null);
            Assert.IsTrue(blocked.Status == CargoFit.Verdict.Incompatible);
            Assert.IsTrue(blocked.Courts == null);
        }

        [Test]
        public void ZeroMinuteAndSurplusAtLongLimit()
        {
            var item = new Item("balls", long.MaxValue);
            var courts = new[] { new Court("A", item) };
            var events = new[] { new Receipt("1", "A", 0, item), new Receipt("2", "A", long.MaxValue, item) };
            Assert.IsTrue(Evaluate(Pallets, courts, Array.Empty<Receipt>()).Courts[0].Missing.Count == 1);
            Assert.IsTrue(Evaluate(Pallets, courts, events).Courts[0].ReadyMinute == 0);
        }

        [Test]
        public void RejectsInvalidScenarioEvenAfterRelease()
        {
            var item = new Item("balls", 1);
            var court = new Court("A", item);
            var courts = new[] { court };
            var ok = new Receipt("r", "A", 2, item);
            var none = Array.Empty<Receipt>();
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { court, court }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Court(" ", item) }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Court("A", item, item) }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, courts, new[] { ok, ok }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, courts, new[] { new Receipt("x", "B", 2, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, courts, new[] { new Receipt("x", "A", -1, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, courts, new[] { ok, new Receipt("x", "A", 1, item) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, courts, new[] { ok, new Receipt("x", "A", 3, new Item("tape", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, courts, new[] { new Receipt("x", "A", 0, new Item("balls", 0)) }));
        }
    }
}
