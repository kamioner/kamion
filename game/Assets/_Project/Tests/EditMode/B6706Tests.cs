using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BowlingReturnUnit;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample interfaces, diameters and prices.
    public class B6706Tests
    {
        private static Unit Exact() => new Unit("P", "T", 200, 220, 500);

        [Test]
        public void CheapestFullCoverageWins()
        {
            var exact = Exact();
            var result = Select(F.Pallets | F.Refrigeration, "T", 200, 220, new[] {
                new Unit("wide", "T", 190, 230, 501), exact,
                new Unit("low", "T", 200, 219, 1), new Unit("high", "T", 201, 220, 2),
                new Unit("other", "t", 200, 220, 0)
            });
            Assert.AreEqual(V.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreSame(exact, result.Choice);
        }

        [Test]
        public void TouchingEndpointsCannotBeCombined()
        {
            var result = Select(F.Pallets, "T", 200, 220, new[] {
                new Unit("L", "T", 180, 200, 1), new Unit("R", "T", 220, 230, 2)
            });
            Assert.AreEqual(Outcome.NoMatch, result.Status);
            Assert.IsNull(result.Choice);
            Assert.AreEqual(Outcome.NoMatch, Select(F.Pallets, "T", 200, 220, new Unit[0]).Status);
        }

        [Test]
        public void SingleDiameterAndExtremeValues()
        {
            var max = new Unit("max", "T", int.MaxValue, int.MaxValue, long.MaxValue);
            var free = new Unit("free", "T", 1, int.MaxValue, 0);
            Assert.AreSame(max, Select(F.Pallets, "T", int.MaxValue, int.MaxValue, new[] { max }).Choice);
            Assert.AreSame(free, Select(F.Pallets, "T", int.MaxValue, int.MaxValue, new[] { max, free }).Choice);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReordering()
        {
            var a = new Unit("a", "T", 200, 220, 500);
            var z = new Unit("Z", "T", 200, 220, 500);
            var units = new[] { a, z };
            Assert.AreSame(z, Select(F.Pallets, "T", 200, 220, units).Choice);
            Assert.AreSame(z, Select(F.Pallets, "T", 200, 220, units).Choice);
            Assert.AreSame(z, Select(F.Pallets, "T", 200, 220, new[] { z, a }).Choice);
            Assert.AreSame(a, units[0]);
            Assert.AreSame(z, units[1]);
        }

        [Test]
        public void InvalidRequest()
        {
            var units = new[] { Exact() };
            Assert.AreEqual(Outcome.InvalidData, Select(F.Pallets, " ", 200, 220, units).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(F.Pallets, "T", 0, 220, units).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(F.Pallets, "T", 220, 200, units).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(F.Pallets, "T", 200, 220, null).Status);
        }

        [Test]
        public void InvalidDefinitionAfterMatch()
        {
            foreach (var bad in new Unit[] {
                null, new Unit("P", "X", 1, 2, 1), new Unit(" ", "T", 1, 2, 1),
                new Unit("B", null, 1, 2, 1), new Unit("B", "T", 0, 2, 1),
                new Unit("B", "T", 2, 1, 1), new Unit("B", "T", 1, 2, long.MinValue)
            })
            {
                var result = Select(F.Pallets, "T", 200, 220, new[] { Exact(), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Choice);
            }
        }

        [Test]
        public void CargoVerdictPrecedesSelection()
        {
            foreach (var declared in new F?[] { null, (F)8, F.None, F.LooseBulk })
            {
                var result = Select(declared, "T", 200, 220, new[] { Exact() });
                Assert.AreEqual(declared == F.None || declared == F.LooseBulk ? V.Incompatible : V.Unknown, result.Cargo);
                Assert.AreEqual(Outcome.CargoBlocked, result.Status);
                Assert.IsNull(result.Choice);
            }
        }
    }
}
