using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RinkLockers;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm.
    public class B5006Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Crate[] Load = { new Crate("A", 800, 600, 1800) };
        private static readonly Opening[] Route = { new Opening("Z", 800, 1800) };

        [Test]
        public void NarrowDoorDeterminesFacingBackToLastZone()
        {
            var route = new[] { Route[0], new Opening("B", 800, 1800, true),
                new Opening("A", 600, 1800) };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, Load, route);
            Assert.AreEqual(Status.Ready, result.State);
            Assert.IsNull(result.FirstBlock);
            Assert.AreEqual(new[] { Facing.WidthAcross, Facing.DepthAcross, Facing.DepthAcross },
                result.Plan[0].Facings);
            var fixedRoute = new[] { Route[0], route[2] };
            Assert.AreEqual(new[] { Facing.DepthAcross, Facing.DepthAcross },
                Check(Pallets, Load, fixedRoute).Plan[0].Facings);
        }

        [Test]
        public void NoTiltAndFirstBlockByRouteThenOrdinalId()
        {
            var crates = new[] { new Crate("a", 600, 600, 1800), Load[0],
                new Crate("0", 600, 600, 1700), new Crate("b", 500, 500, 1700) };
            var route = new[] { Route[0], new Opening("Y", 1800, 1799, true),
                new Opening("A", 599, 1800) };
            var r = Check(Pallets, crates, route);
            Assert.AreEqual(Status.Blocked, r.State);
            Assert.AreEqual("A", r.FirstBlock.CrateId);
            Assert.AreEqual("Y", r.FirstBlock.BlockedAt);
            Assert.AreEqual(1, r.FirstBlock.Facings.Count);
            Assert.AreEqual("A", r.Plan[0].BlockedAt);
            Assert.AreEqual("Y", r.Plan[2].BlockedAt);
            Assert.IsNull(r.Plan[3].BlockedAt);
            Assert.AreEqual("a", crates[0].Id);
            Assert.AreEqual("Z", route[0].Id);
            var again = Check(Pallets, crates, route);
            Assert.AreEqual(r.FirstBlock.CrateId, again.FirstBlock.CrateId);
            Assert.AreEqual(r.Plan[3].Facings, again.Plan[3].Facings);
        }

        [Test]
        public void OneMillimetreTooNarrow()
        {
            var r = Check(Pallets, Load, new[] { new Opening("X", 599, 1800), Route[0] });
            Assert.AreEqual("X", r.FirstBlock.BlockedAt);
            Assert.AreEqual(0, r.FirstBlock.Facings.Count);
        }

        [Test]
        public void MaximumDimensionsFitExactly()
        {
            const int m = int.MaxValue;
            Assert.AreEqual(Status.Ready, Check(Pallets, new[] { new Crate("A", m, m, m) },
                new[] { new Opening("X", m, m) }).State);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            AssertGate(null, Status.Unknown);
            AssertGate((CargoFit.Feature)8, Status.Unknown);
            AssertGate(CargoFit.Feature.None, Status.Incompatible);
            AssertGate(CargoFit.Feature.LooseBulk, Status.Incompatible);
        }

        private static void AssertGate(CargoFit.Feature? declared, Status expected)
        {
            var r = Check(declared, null, null);
            Assert.AreEqual(expected, r.State);
            Assert.IsNull(r.Plan);
            Assert.IsNull(r.FirstBlock);
        }

        [Test]
        public void RejectInvalidDefinitionsBeforePlanning()
        {
            Invalid(null, Route);
            Invalid(Load, null);
            Invalid(new Crate[0], Route);
            Invalid(Load, new Opening[0]);
            Invalid(new[] { Load[0], Load[0] }, Route);
            Invalid(Load, new[] { Route[0], Route[0] });
            Invalid(new[] { new Crate(null, 1, 1, 1) }, Route);
            Invalid(Load, new[] { new Opening(" ", 1, 1) });
            Invalid(new[] { new Crate("X", -1, 1, 1) }, Route);
            Invalid(new[] { new Crate("X", 1, 0, 1) }, Route);
            Invalid(new[] { new Crate("X", 1, 1, 0) }, Route);
            Invalid(Load, new[] { new Opening("X", 0, 1) });
            Invalid(Load, new[] { new Opening("X", 1, 1), new Opening("Y", 1, -1) });
        }

        private static void Invalid(Crate[] crates, Opening[] route)
        {
            var r = Check(Pallets, crates, route);
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.IsNull(r.Plan);
            Assert.IsNull(r.FirstBlock);
        }
    }
}
