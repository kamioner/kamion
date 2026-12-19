using System;
using Game.Gameplay;
using NUnit.Framework;
using Pickup = Game.Gameplay.PotteryRunPickup;
using Batch = Game.Gameplay.PotteryRunPickup.Batch;
using Shop = Game.Gameplay.PotteryRunPickup.Workshop;
using Stop = Game.Gameplay.PotteryRunPickup.Stop;

namespace Game.Tests.EditMode
{
    // B-9501: fikcyjne dane zlecenia, wszystkie czasy w minutach symulacji (WORKING_VALUE).
    public sealed class B9501Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static readonly Batch[] TypicalBatches =
        {
            new Batch("P-1", 600), new Batch("P-2", 480), new Batch("P-3", 700)
        };

        // Kolejność wejściowa celowo nieposortowana ordinalnie (kolejność zdarzeń).
        private static readonly Shop[] TypicalShops =
        {
            new Shop("w-B", "P-2", 470, 500, 560, 40),
            new Shop("A-1", "P-1", 610, 600, 700, 50),
            new Shop("z-9", "P-3", 650, 600, 760, 45)
        };

        [Test]
        public void TypicalDayPlansEveryWorkshopExactly()
        {
            var (fit, status, stops) = Pickup.Plan(Pallets, TypicalBatches, TypicalShops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Pickup.Outcome.Loaded, status);
            Assert.AreEqual(3, stops.Count);

            // Okno otwiera się później niż dojazd i gotowość: start = open, wait = open - arrival.
            Assert.AreEqual("w-B", stops[0].Id);
            Assert.AreEqual(Pickup.State.Loaded, stops[0].Status);
            Assert.AreEqual(30L, stops[0].WaitMinutes);
            Assert.AreEqual(540L, stops[0].LoadEndMinute);

            // Dojazd po gotowości i otwarciu: start = arrival, bez oczekiwania.
            Assert.AreEqual("A-1", stops[1].Id);
            Assert.AreEqual(Pickup.State.Loaded, stops[1].Status);
            Assert.AreEqual(0L, stops[1].WaitMinutes);
            Assert.AreEqual(660L, stops[1].LoadEndMinute);

            // Gotowość całej partii później niż dojazd: start = ready.
            Assert.AreEqual("z-9", stops[2].Id);
            Assert.AreEqual(Pickup.State.Loaded, stops[2].Status);
            Assert.AreEqual(50L, stops[2].WaitMinutes);
            Assert.AreEqual(745L, stops[2].LoadEndMinute);
        }

        [Test]
        public void EndExactlyAtCloseFitsAndLaterIsRefused()
        {
            var batches = new[] { new Batch("P", 100) };
            var shops = new[]
            {
                new Shop("G-1", "P", 100, 100, 130, 30), // end == 130 == close: mieści się w [100, 130)
                new Shop("G-2", "P", 100, 100, 129, 30), // end 130 > 129: odmowa
                new Shop("G-3", "P", 140, 100, 130, 0)   // dojazd po zamknięciu: odmowa
            };

            var (fit, status, stops) = Pickup.Plan(Pallets, batches, shops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Pickup.Outcome.Refused, status);
            Assert.AreEqual(3, stops.Count);

            Assert.AreEqual("G-1", stops[0].Id);
            Assert.AreEqual(Pickup.State.Loaded, stops[0].Status);
            Assert.AreEqual(0L, stops[0].WaitMinutes);
            Assert.AreEqual(130L, stops[0].LoadEndMinute);

            Assert.AreEqual("G-2", stops[1].Id);
            Assert.AreEqual(Pickup.State.Refused, stops[1].Status);
            Assert.AreEqual(0L, stops[1].WaitMinutes);
            Assert.AreEqual(0L, stops[1].LoadEndMinute);

            Assert.AreEqual("G-3", stops[2].Id);
            Assert.AreEqual(Pickup.State.Refused, stops[2].Status);
        }

        [Test]
        public void CargoFitVerdictsPrecedeValidation()
        {
            var unknown = Pickup.Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Pickup.Outcome.CargoBlocked, unknown.Status);
            Assert.IsNull(unknown.Stops);

            var unknownBits = Pickup.Plan((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(Pickup.Outcome.CargoBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Stops);

            var incompatible = Pickup.Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Pickup.Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Stops);

            var withExtra = Pickup.Plan(Pallets | CargoFit.Feature.Refrigeration, TypicalBatches, TypicalShops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, withExtra.Fit);
            Assert.AreEqual(Pickup.Outcome.Loaded, withExtra.Status);
            Assert.IsNotNull(withExtra.Stops);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromRefusal()
        {
            var batches = new[] { new Batch("P-1", 10) };
            var shops = new[] { new Shop("W-1", "P-1", 0, 0, 100, 10) };

            AssertInvalid(null, shops);
            AssertInvalid(new Batch[0], shops);
            AssertInvalid(batches, null);
            AssertInvalid(batches, new Shop[0]);
            AssertInvalid(new[] { new Batch(" ", 1) }, shops);
            AssertInvalid(new[] { new Batch("P-1", 1), new Batch("P-1", 2) }, shops);
            AssertInvalid(new[] { new Batch("P-1", -1) }, shops);
            AssertInvalid(batches, new[] { new Shop("", "P-1", 0, 0, 100, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", "P-1", 0, 0, 100, 10), new Shop("W-1", "P-1", 0, 0, 100, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", null, 0, 0, 100, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", "X-9", 0, 0, 100, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", "P-1", -1, 0, 100, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", "P-1", 0, -1, 100, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", "P-1", 0, 100, 99, 10) });
            AssertInvalid(batches, new[] { new Shop("W-1", "P-1", 0, 0, 100, -1) });

            // Przepełnienie: start = long.MaxValue, load = 1.
            AssertInvalid(new[] { new Batch("P-1", long.MaxValue) },
                new[] { new Shop("W-1", "P-1", long.MaxValue, long.MaxValue, long.MaxValue, 1) });
        }

        [Test]
        public void RepeatCallsAreDeterministic()
        {
            var first = Pickup.Plan(Pallets, TypicalBatches, TypicalShops);
            var second = Pickup.Plan(Pallets, TypicalBatches, TypicalShops);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Stops.Count, second.Stops.Count);
            for (int i = 0; i < first.Stops.Count; i++)
            {
                Assert.AreEqual(first.Stops[i].Id, second.Stops[i].Id);
                Assert.AreEqual(first.Stops[i].Status, second.Stops[i].Status);
                Assert.AreEqual(first.Stops[i].WaitMinutes, second.Stops[i].WaitMinutes);
                Assert.AreEqual(first.Stops[i].LoadEndMinute, second.Stops[i].LoadEndMinute);
            }
        }

        [Test]
        public void InputsAreNotMutated()
        {
            var batches = new[] { new Batch("P-2", 480), new Batch("P-1", 600) };
            var shops = new[] { new Shop("z-9", "P-1", 650, 600, 760, 45), new Shop("A-1", "P-2", 470, 500, 560, 40) };
            var (fit, status, stops) = Pickup.Plan(Pallets, batches, shops);
            Assert.AreEqual(Pickup.Outcome.Loaded, status);
            Assert.AreEqual(2, stops.Count);

            Assert.AreEqual("P-2", batches[0].Id);
            Assert.AreEqual(480L, batches[0].ReadyMinute);
            Assert.AreEqual("P-1", batches[1].Id);
            Assert.AreEqual(600L, batches[1].ReadyMinute);

            Assert.AreEqual("z-9", shops[0].Id);
            Assert.AreEqual("P-1", shops[0].BatchId);
            Assert.AreEqual(650L, shops[0].ArrivalMinute);
            Assert.AreEqual(600L, shops[0].OpenMinute);
            Assert.AreEqual(760L, shops[0].CloseMinute);
            Assert.AreEqual(45L, shops[0].LoadMinutes);
            Assert.AreEqual("A-1", shops[1].Id);
            Assert.AreEqual(470L, shops[1].ArrivalMinute);
            Assert.AreEqual(40L, shops[1].LoadMinutes);
        }

        private static void AssertInvalid(Batch[] batches, Shop[] shops)
        {
            var (fit, status, stops) = Pickup.Plan(Pallets, batches, shops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Pickup.Outcome.InvalidData, status);
            Assert.IsNull(stops);
        }
    }
}
