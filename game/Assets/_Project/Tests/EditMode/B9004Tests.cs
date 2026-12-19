using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GlazingRackFork;

namespace Game.Tests.EditMode
{
    public sealed class B9004Tests
    {
        // WORKING_VALUE: fictional game data, mm and g.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Limit[] Table() => new[]
        {
            new Limit(400, 900000), new Limit(600, 700000), new Limit(800, 500000)
        };

        [Test]
        public void FirstCoveringLimitIsRepeatableAndLeavesTableIntact()
        {
            var rows = Table();
            var first = Check("R1", 401, 650000, rows, Pallets | CargoFit.Feature.LooseBulk);
            Assert.AreEqual(Status.Accepted, first.Status);
            Assert.AreEqual(600, first.Plan.Value.ReachMm);
            Assert.AreEqual(700000, first.Plan.Value.CapacityG);
            Assert.AreEqual(first, Check("R1", 401, 650000, rows, Pallets | CargoFit.Feature.LooseBulk));
            CollectionAssert.AreEqual(Table(), rows);
        }

        [TestCase(0, 900000, 400)]
        [TestCase(400, 900000, 400)]
        [TestCase(800, 500000, 800)]
        public void IncludesBoundaries(int reach, int mass, int threshold)
        {
            var result = Check("R1", reach, mass, Table(), Pallets);
            Assert.AreEqual(Status.Accepted, result.Status);
            Assert.AreEqual(threshold, result.Plan.Value.ReachMm);
        }

        [TestCase(801, 1, Status.OutOfReach)]
        [TestCase(401, 700001, Status.OverCapacity)]
        [TestCase(-1, 1, Status.InvalidInput)]
        [TestCase(1, 0, Status.InvalidInput)]
        public void RejectionHasNoPlan(int reach, int mass, Status expected)
        {
            var result = Check("R1", reach, mass, Table(), Pallets);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void RequiresPalletDeclaration()
        {
            Reject(null, Status.Unknown);
            Reject((CargoFit.Feature)8, Status.Unknown);
            Reject(CargoFit.Feature.None, Status.Incompatible);

            void Reject(CargoFit.Feature? declared, Status expected)
            {
                var result = Check("R1", 400, 1, Table(), declared);
                Assert.AreEqual(expected, result.Status);
                Assert.IsNull(result.Plan);
            }
        }

        [Test]
        public void ValidatesIdAndEntireTable()
        {
            Invalid(" ", Table());
            Invalid("R1", null);
            Invalid("R1", new Limit[0]);
            Invalid("R1", new[] { new Limit(-1, 1) });
            foreach (var tail in new[] { new Limit(400, 1), new Limit(399, 1),
                new Limit(500, 900000), new Limit(500, 900001), new Limit(500, 0) })
                Invalid("R1", new[] { Table()[0], tail });

            void Invalid(string id, Limit[] rows)
            {
                var result = Check(id, 1, 1, rows, Pallets);
                Assert.AreEqual(Status.InvalidInput, result.Status);
                Assert.IsNull(result.Plan);
            }
        }

        [Test]
        public void MaximumValuesAreComparedWithoutOverflow()
        {
            var rows = new[] { new Limit(long.MaxValue, long.MaxValue) };
            var result = Check("R1", long.MaxValue, long.MaxValue, rows, Pallets);
            Assert.AreEqual(Status.Accepted, result.Status);
            Assert.AreEqual(rows[0], result.Plan.Value);
        }
    }
}
