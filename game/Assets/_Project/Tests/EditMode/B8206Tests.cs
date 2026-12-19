using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryAxleStops;

namespace Game.Tests.EditMode
{
    public sealed class B8206Tests
    {
        // WORKING_VALUE: synthetic grams and millimetres.
        private const CargoFit.Feature Ready = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        private static readonly Axle Front = new Axle("z", 10, 15);
        private static readonly Axle Rear = new Axle("A", 20, 25);
        private static readonly Pallet Mid = new Pallet("p", 10, 2);
        private static readonly Stop Load = new Stop("z", Action.Load, "p");
        private static readonly Stop Drop = new Stop("a", Action.Unload, "p");

        private static Result Run(Pallet[] pallets, params Stop[] stops) =>
            Check(Ready, Front, Rear, 4, pallets, stops).Plan.Value;

        [Test]
        public void GatePrecedesInputValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128 })
            {
                var unknown = Check(feature, default, default, 0, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
                Assert.IsFalse(unknown.Plan.HasValue);
            }
            foreach (var feature in new[] { CargoFit.Feature.None, CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration })
            {
                var missing = Check(feature, default, default, 0, null, null);
                Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
                Assert.IsFalse(missing.Plan.HasValue);
            }
        }

        [Test]
        public void MidpointReachesBothLimitsExactly()
        {
            var result = Check(Ready, Front, Rear, 4, new[] { Mid }, new[] { Load });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Valid, result.Plan.Value.Status);
            Assert.AreEqual(15m, result.Plan.Value.FrontGmm / result.Plan.Value.SpanMm);
            Assert.AreEqual(25m, result.Plan.Value.RearGmm / result.Plan.Value.SpanMm);
        }

        [Test]
        public void UnloadByOrdinalIdIsRepeatable()
        {
            var pallets = new[] { new Pallet("p", 4, 1), new Pallet("P", 4, 4) };
            var stops = new[] { Load, new Stop("b", Action.Load, "P"), Drop };
            for (int i = 0; i < 2; i++)
            {
                var plan = Run(pallets, stops);
                Assert.AreEqual(Outcome.Valid, plan.Status);
                Assert.AreEqual(40m, plan.FrontGmm);
                Assert.AreEqual(96m, plan.RearGmm);
                Assert.AreEqual("p", pallets[0].Id);
                Assert.AreEqual("z", stops[0].Id);
            }
        }

        [Test]
        public void FractionalExcessStopsBeforeUnload()
        {
            var plan = Run(new[] { new Pallet("p", 7, 3) }, Load, Drop);
            Assert.AreEqual(Outcome.Overloaded, plan.Status);
            Assert.AreEqual("z", plan.StopId);
            Assert.AreEqual("A", plan.Exceeded.Value.Id);
            Assert.AreEqual(25L, plan.Exceeded.Value.LimitG);
            Assert.AreEqual(101m, plan.RearGmm);
        }

        [Test]
        public void SimultaneousExcessUsesOrdinalId()
        {
            var plan = Run(new[] { new Pallet("p", 11, 2) }, Load);
            Assert.AreEqual("A", plan.Exceeded.Value.Id);
        }

        [Test]
        public void FirstViolationAfterSecondPickup()
        {
            var plan = Run(new[] { Mid, new Pallet("q", 1, 0) },
                Load, new Stop("b", Action.Load, "q"), Drop);
            Assert.AreEqual("b", plan.StopId);
            Assert.AreEqual("z", plan.Exceeded.Value.Id);
        }

        [Test]
        public void ImpossibleSequenceIsDistinctFromBadReference()
        {
            var pallets = new[] { Mid };
            var absent = Run(pallets, Drop);
            Assert.AreEqual(Outcome.NotLoaded, absent.Status);
            Assert.AreEqual("a", absent.StopId);
            Assert.AreEqual(Outcome.AlreadyLoaded, Run(pallets, Load, new Stop("x", Action.Load, "p")).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new Pallet[0], Drop).Status);
            Assert.AreEqual(Outcome.Valid, Run(pallets, Load, Drop, new Stop("x", Action.Load, "p")).Status);
        }

        [Test]
        public void InvalidDefinitionsAndEvents()
        {
            foreach (var p in new[] { new Pallet("p", 1, -1), new Pallet("p", 1, 5),
                new Pallet("p", 0, 0), new Pallet(" ", 1, 1), default })
                Assert.AreEqual(Outcome.InvalidData, Run(new[] { p }).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new[] { Mid, Mid }).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new[] { Mid }, Load, Load).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new[] { Mid }, new Stop("", Action.Load, "p")).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new[] { Mid }, new Stop("x", (Action)5, "p")).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(null).Status);
        }

        [Test]
        public void InvalidVehicle()
        {
            var pallets = new[] { Mid };
            var stops = new[] { Load };
            foreach (var axle in new[] { Rear, new Axle("x", -1, 2), new Axle("x", 1, 0), default })
                Assert.AreEqual(Outcome.InvalidData, Check(Ready, axle, Rear, 4, pallets, stops).Plan.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Ready, Front, Rear, 0, pallets, stops).Plan.Value.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Ready, Front, Rear, 4, pallets, null).Plan.Value.Status);
        }

        [Test]
        public void InitialExcessHasNoStop()
        {
            var plan = Check(Ready, new Axle("x", 3, 2), Rear, 4, new Pallet[0], new Stop[0]).Plan.Value;
            Assert.AreEqual(Outcome.Overloaded, plan.Status);
            Assert.IsNull(plan.StopId);
        }

        [Test]
        public void MaximumInputsDoNotWrap()
        {
            var axle = new Axle("x", long.MaxValue, long.MaxValue);
            var plan = Check(Ready, axle, Rear, int.MaxValue,
                new[] { new Pallet("p", long.MaxValue, 0) }, new[] { Load }).Plan.Value;
            Assert.AreEqual(Outcome.Overloaded, plan.Status);
            Assert.AreEqual(2m * long.MaxValue * int.MaxValue, plan.FrontGmm);
        }
    }
}
