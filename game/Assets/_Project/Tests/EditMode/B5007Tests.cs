using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RinkCrates;

namespace Game.Tests.EditMode
{
    public sealed class B5007Tests
    {
        // WORKING_VALUE: synthetic dimensions, masses and shipment sizes.
        const CargoFit.Feature Allowed = CargoFit.Feature.Pallets;
        static Crate Box => new Crate
        {
            Id = "K", LengthMm = 400, WidthMm = 300, HeightMm = 200, MassG = 1000, MaxLayers = 3
        };
        static Pallet Base => new Pallet
        {
            Id = "P", LengthMm = 1200, WidthMm = 800, BaseHeightMm = 100,
            MaxGrossHeightMm = 500, TareG = 2000, MaxGrossG = 18000
        };

        [Test]
        public void RotationAndFullLastPallet()
        {
            var result = Calculate(Allowed | CargoFit.Feature.Refrigeration, Box, Base, 32);
            Assert.AreEqual(Status.Ready, result.Status);
            var p = result.Plan.Value;
            Assert.IsTrue(p.Rotated);
            Assert.AreEqual(4, p.Columns);
            Assert.AreEqual(2, p.Rows);
            Assert.AreEqual(8L, p.PerLayer);
            Assert.AreEqual(2L, p.Layers);
            Assert.AreEqual(16L, p.Capacity);
            Assert.AreEqual(2L, p.PalletCount);
            Assert.AreEqual(16L, p.LastCount);
            Assert.AreEqual(18000L, p.LastGrossG);
        }

        [Test]
        public void GrossLimitIncludesTareAndAllowsPartialLayer()
        {
            var pallet = Base;
            pallet.MaxGrossG = 11999;
            var p = Calculate(Allowed, Box, pallet, 20).Plan.Value;
            Assert.AreEqual(9L, p.Capacity);
            Assert.AreEqual(2L, p.Layers);
            Assert.AreEqual(3L, p.PalletCount);
            Assert.AreEqual(2L, p.LastCount);
            Assert.AreEqual(4000L, p.LastGrossG);
        }

        [Test]
        public void HeightAndStackLimitsIndependentlyBind()
        {
            var pallet = Base;
            pallet.MaxGrossHeightMm--;
            Assert.AreEqual(8L, Calculate(Allowed, Box, pallet, 20).Plan.Value.Capacity);
            var box = Box;
            box.MaxLayers = 1;
            Assert.AreEqual(8L, Calculate(Allowed, box, Base, 20).Plan.Value.Capacity);
        }

        [Test]
        public void EqualGridsKeepOriginalOrientationAndRepeat()
        {
            var pallet = Base;
            pallet.WidthMm = 1200;
            var first = Calculate(Allowed, Box, pallet, 1);
            Assert.IsFalse(first.Plan.Value.Rotated);
            Assert.AreEqual(12L, first.Plan.Value.PerLayer);
            Assert.AreEqual(first, Calculate(Allowed, Box, pallet, 1));
        }

        static void Reject(Status expected, CargoFit.Feature? declared, Crate box, Pallet pallet, long count)
        {
            var result = Calculate(declared, box, pallet, count);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Reject(Status.Unknown, null, default, default, 0);
            Reject(Status.Unknown, (CargoFit.Feature)8, Box, Base, 1);
            Reject(Status.Incompatible, CargoFit.Feature.None, default, default, 0);
            Reject(Status.Incompatible, CargoFit.Feature.LooseBulk, Box, Base, 1);
        }

        [Test]
        public void ZeroCapacityHasNoPlan()
        {
            var pallet = Base;
            pallet.WidthMm = 299;
            Reject(Status.Infeasible, Allowed, Box, pallet, 1);
            pallet = Base;
            pallet.MaxGrossHeightMm = 299;
            Reject(Status.Infeasible, Allowed, Box, pallet, 1);
            pallet = Base;
            pallet.MaxGrossG = 2999;
            Reject(Status.Infeasible, Allowed, Box, pallet, 1);
        }

        [Test]
        public void InvalidDefinitionsAndQuantity()
        {
            Reject(Status.InvalidData, Allowed, Box, Base, 0);
            var box = Box;
            box.Id = " ";
            Reject(Status.InvalidData, Allowed, box, Base, 1);
            box = Box;
            box.MassG = 0;
            Reject(Status.InvalidData, Allowed, box, Base, 1);
            box = Box;
            box.WidthMm = -1;
            Reject(Status.InvalidData, Allowed, box, Base, 1);
            var pallet = Base;
            pallet.TareG = -1;
            Reject(Status.InvalidData, Allowed, Box, pallet, 1);
            pallet = Base;
            pallet.Id = null;
            Reject(Status.InvalidData, Allowed, Box, pallet, 1);
        }

        [Test]
        public void MassBoundsGridBeyondInt64()
        {
            var box = Box;
            box.LengthMm = box.WidthMm = box.HeightMm = 1;
            box.MassG = 1;
            var pallet = Base;
            pallet.LengthMm = pallet.WidthMm = int.MaxValue;
            pallet.MaxGrossG = long.MaxValue;
            var p = Calculate(Allowed, box, pallet, long.MaxValue).Plan.Value;
            Assert.AreEqual(long.MaxValue - pallet.TareG, p.Capacity);
            Assert.AreEqual(2L, p.PalletCount);
            Assert.AreEqual(4000L, p.LastGrossG);
        }
    }
}
