using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkOpening;

namespace Game.Tests.EditMode
{
    // B-5012. Wszystkie dane scenariuszy to WORKING_VALUE.
    public class B5012Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Kit[] Kits => new[] { new Kit("A", 2, 1) };
        static Delivery[] Loads => new[] { new Delivery("A", 5, 2) };

        static void NoPlan(Status expected, (Status Status, Plan Plan) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void ParallelAssemblyAndStableDeliveryOrder()
        {
            var kits = new[] { new Kit("a", 1, 0), new Kit("Z", 3, 10), new Kit("B", 2, 20) };
            var loads = new[] {
                new Delivery("Z", 2000, long.MaxValue), new Delivery("Z", 1445, 1),
                new Delivery("B", 1435, 2), new Delivery("Z", 1430, 1),
                new Delivery("Z", 1445, 4), new Delivery("a", 1454, 1)
            };
            var originalKits = (Kit[])kits.Clone();
            var originalLoads = (Delivery[])loads.Clone();
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 1450, kits, loads);
            Assert.AreEqual(Status.Planned, result.Status);
            var plan = result.Plan;
            Assert.AreEqual(1455L, plan.ReadyMinute);
            Assert.AreEqual(5L, plan.LateMinutes);
            CollectionAssert.AreEqual(new[] { "B", "Z" }, plan.CriticalKitIds);
            Assert.AreEqual(3, plan.Timings.Count);
            Assert.AreEqual("Z", plan.Timings[1].KitId);
            Assert.AreEqual(1445L, plan.Timings[1].CompleteMinute);
            Assert.AreEqual(4, plan.Timings[1].CompletingDeliveryIndex);
            Assert.AreEqual(1454L, plan.Timings[2].ReadyMinute);
            var repeat = Evaluate(Pallets, 1450, kits, loads).Plan;
            CollectionAssert.AreEqual(plan.Timings, repeat.Timings);
            CollectionAssert.AreEqual(plan.CriticalKitIds, repeat.CriticalKitIds);
            CollectionAssert.AreEqual(originalKits, kits);
            CollectionAssert.AreEqual(originalLoads, loads);
        }

        [Test]
        public void BoundaryAndEarlyFinish()
        {
            Assert.AreEqual(0L, Evaluate(Pallets, 6, Kits, Loads).Plan.LateMinutes);
            Assert.AreEqual(0L, Evaluate(Pallets, 7, Kits, Loads).Plan.LateMinutes);
            Assert.AreEqual(1L, Evaluate(Pallets, 5, Kits, Loads).Plan.LateMinutes);
            var large = new[] { new Delivery("A", long.MaxValue - 1, long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, 0, Kits, large).Plan.LateMinutes);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            NoPlan(Status.Unknown, Evaluate(null, -1, null, null));
            NoPlan(Status.Unknown, Evaluate((CargoFit.Feature)9, 6, Kits, Loads));
            NoPlan(Status.Incompatible, Evaluate(CargoFit.Feature.None, -1, null, null));
            NoPlan(Status.Incompatible, Evaluate(CargoFit.Feature.LooseBulk, 6, Kits, Loads));
        }

        [Test]
        public void MissingPartsPreventOpening()
        {
            NoPlan(Status.MissingParts, Evaluate(Pallets, 6, Kits, new Delivery[0]));
            var kits = new[] { Kits[0], new Kit("a", 1, 0) };
            NoPlan(Status.MissingParts, Evaluate(Pallets, 6, kits, Loads));
            NoPlan(Status.MissingParts, Evaluate(Pallets, 6, Kits, new[] { new Delivery("A", 0, 1) }));
        }

        [Test]
        public void InvalidDefinitions()
        {
            NoPlan(Status.InvalidData, Evaluate(Pallets, -1, Kits, Loads));
            NoPlan(Status.InvalidData, Evaluate(Pallets, 0, null, Loads));
            NoPlan(Status.InvalidData, Evaluate(Pallets, 0, new Kit[0], Loads));
            NoPlan(Status.InvalidData, Evaluate(Pallets, 0, new[] { Kits[0], Kits[0] }, Loads));
            foreach (var kit in new[] { new Kit(null, 1, 0), new Kit(" ", 1, 0),
                new Kit("A", 0, 0), new Kit("A", 1, -1) })
                NoPlan(Status.InvalidData, Evaluate(Pallets, 0, new[] { kit }, Loads));
        }

        [Test]
        public void InvalidDeliveriesEvenAfterCompletionAndTimeOverflow()
        {
            NoPlan(Status.InvalidData, Evaluate(Pallets, 0, Kits, null));
            foreach (var load in new[] { new Delivery(null, 6, 1), new Delivery(" ", 6, 1),
                new Delivery("X", 6, 1), new Delivery("A", -1, 1), new Delivery("A", 6, 0),
                new Delivery("A", 6, -1) })
                NoPlan(Status.InvalidData, Evaluate(Pallets, 0, Kits, new[] { Loads[0], load }));
            NoPlan(Status.InvalidData, Evaluate(Pallets, 0, Kits,
                new[] { new Delivery("A", long.MaxValue, 2) }));
        }
    }
}
