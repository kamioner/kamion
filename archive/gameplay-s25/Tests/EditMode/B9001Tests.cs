using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazingRackSelect;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pallet-based glass packages.
    public class B9001Tests
    {
        private static readonly Rack Fit = new Rack("B", 1200, 900, 52000, true);

        private static void Reject(Status expected, Rack[] racks, Feature? declared = Feature.Pallets,
            int width = 1200, int height = 900, long mass = 50000)
        {
            var result = Select(width, height, mass, racks, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(false, result.Plan.HasValue);
        }

        [Test]
        public void CompatibleSelectsSmallestAvailableReserve()
        {
            var racks = new[] {
                new Rack("A", 1300, 950, 60000, true), Fit,
                new Rack("C", 1200, 900, 50000, false),
                new Rack("D", 1200, 900, 49999, true)
            };
            var result = Select(1200, 900, 50000, racks, Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Status.Selected, result.Status);
            Assert.AreEqual("B", result.Plan.Value.RackId);
            Assert.AreEqual(2000L, result.Plan.Value.SpareG);
        }

        [Test]
        public void LighterRackIsOneMillimetreTooLow()
        {
            var racks = new[] { Fit, new Rack("A", 1200, 899, 50000, true) };
            var result = Select(1200, 900, 50000, racks, Feature.Pallets);
            Assert.AreEqual(Status.Selected, result.Status);
            Assert.AreEqual("B", result.Plan.Value.RackId);
        }

        [Test]
        public void NoRotationOrFallback()
        {
            Reject(Status.NoMatch, new Rack[0]);
            Reject(Status.NoMatch, new[] { new Rack("A", 900, 1200, 50000, true) });
            Reject(Status.NoMatch, new[] { Fit }, mass: 52001);
        }

        [Test]
        public void MissingOrUnsupportedDeclaration()
        {
            Reject(Status.Unknown, new[] { Fit }, null);
            Reject(Status.Unknown, new[] { Fit }, (Feature)9);
            Reject(Status.Incompatible, new[] { Fit }, Feature.None);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialPlan()
        {
            Reject(Status.InvalidInput, null);
            Reject(Status.InvalidInput, new[] { Fit }, width: 0);
            Reject(Status.InvalidInput, new[] { Fit }, height: -1);
            Reject(Status.InvalidInput, new[] { Fit }, mass: long.MinValue);
            foreach (var bad in new[] {
                Fit, default(Rack), new Rack(" ", 1, 1, 1, true),
                new Rack(" A", 1, 1, 1, true), new Rack("A", 0, 1, 1, false),
                new Rack("A", 1, -1, 1, true), new Rack("A", 1, 1, long.MinValue, true)
            })
                Reject(Status.InvalidInput, new[] { Fit, bad });
        }

        [Test]
        public void OrdinalTieIsRepeatableAndPreservesInput()
        {
            var lower = new Rack("a", 1200, 900, 52000, true);
            var racks = new[] { lower, Fit };
            var first = Select(1200, 900, 52000, racks, Feature.Pallets);
            Assert.AreEqual("B", first.Plan.Value.RackId);
            Assert.AreEqual(0L, first.Plan.Value.SpareG);
            Assert.AreEqual(first, Select(1200, 900, 52000, racks, Feature.Pallets));
            Assert.AreEqual(first, Select(1200, 900, 52000, new[] { Fit, lower }, Feature.Pallets));
            Assert.AreEqual(lower, racks[0]);
            Assert.AreEqual(Fit, racks[1]);
        }

        [Test]
        public void MaximumCapacityKeepsFullPrecision()
        {
            var rack = new Rack("X", int.MaxValue, int.MaxValue, long.MaxValue, true);
            var result = Select(int.MaxValue, int.MaxValue, 1, new[] { rack }, Feature.Pallets);
            Assert.AreEqual(long.MaxValue - 1, result.Plan.Value.SpareG);
        }
    }
}
