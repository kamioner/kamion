using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageFreightStack;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All example dimensions and masses are WORKING_VALUE.
    public class B4302Tests
    {
        const Feature Ready = Feature.Pallets;

        [Test]
        public void GatePrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Pack(null, null, 0, 0, 0, 0).Outcome);
            Assert.AreEqual(Status.Unknown, Pack((Feature)9, null, 0, 0, 0, 0).Outcome);
            Assert.AreEqual(Status.Incompatible, Pack(Feature.None, null, 0, 0, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, null, 0, 0, 0, 0).Outcome);
        }

        [Test]
        public void ExactLimitsAndIndependentSplitsPreserveOrder()
        {
            var crates = new[] {
                new Crate("Z", 50, 20), new Crate("A", 30, 10),
                new Crate("a", 1, 10), new Crate("B", 80, 5), new Crate("C", 1, 36)
            };
            var result = Pack(Ready | Feature.Refrigeration, crates, 101, 50, 20, 10);
            Assert.AreEqual(Status.Packed, result.Outcome);
            Assert.AreEqual(3, result.Pallets.Count);
            CheckPallet(result.Pallets[0], 0, 3, 101, 50);
            CheckPallet(result.Pallets[1], 3, 4, 100, 15);
            CheckPallet(result.Pallets[2], 4, 5, 21, 46);
            Assert.AreEqual("Z", crates[0].Id);
            Assert.AreEqual("A", crates[1].Id);
        }

        static void CheckPallet(Pallet p, int start, int end, long mass, long height)
        {
            Assert.AreEqual(start, p.Start);
            Assert.AreEqual(end, p.EndExclusive);
            Assert.AreEqual(mass, p.GrossMassG);
            Assert.AreEqual(height, p.HeightMm);
        }

        [Test]
        public void MassAloneClosesPallet()
        {
            var crates = new[] { new Crate("X", 70, 1), new Crate("Y", 11, 1) };
            var result = Pack(Ready, crates, 100, 50, 20, 10);
            Assert.AreEqual(2, result.Pallets.Count);
            CheckPallet(result.Pallets[1], 1, 2, 31, 11);
        }

        [Test]
        public void OversizedCrateRejectsWholeShipment()
        {
            var heavy = new Crate("H", 81, 1);
            var tall = new Crate("T", 1, 41);
            Assert.AreEqual(Status.NoSolution, Pack(Ready, new[] { heavy }, 100, 50, 20, 10).Outcome);
            Assert.AreEqual(Status.NoSolution, Pack(Ready, new[] { tall }, 100, 50, 20, 10).Outcome);
            var result = Pack(Ready, new[] { new Crate("X", 80, 40), heavy }, 100, 50, 20, 10);
            Assert.AreEqual(Status.NoSolution, result.Outcome);
            Assert.AreEqual(0, result.Pallets.Count);
        }

        [Test]
        public void InvalidManifestTakesPriority()
        {
            var x = new Crate("X", 2, 2);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new Crate[0], 1, 1, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new[] { x, x }, 1, 1, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new[] { new Crate(" ", 1, 1) }, 1, 1, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new[] { new Crate("X", 0, 1) }, 1, 1, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new[] { new Crate("X", 1, -1) }, 1, 1, 0, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new[] { x }, 1, 1, -1, 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Pack(Ready, new[] { x }, 1, 0, 0, 0).Outcome);
        }

        [Test]
        public void CapacityChecksCannotWrap()
        {
            const long max = long.MaxValue;
            var crates = new[] { new Crate("X", max, max), new Crate("Y", 1, 1) };
            var result = Pack(Ready, crates, max, max, 0, 0);
            Assert.AreEqual(2, result.Pallets.Count);
            CheckPallet(result.Pallets[0], 0, 1, max, max);
            Assert.AreEqual(Status.NoSolution, Pack(Ready, crates, max, max, 1, 0).Outcome);
            Assert.AreEqual(Status.NoSolution, Pack(Ready, crates, max, max, 0, 1).Outcome);
        }
    }
}
