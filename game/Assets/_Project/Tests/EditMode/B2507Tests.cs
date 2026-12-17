using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.QuarryTrim.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2507Tests
    {
        [Test]
        public void TrimWholePortionsWithinGrossLimit()
        {
            // WORKING_VALUE
            Check(null, 10000, 12500, 21000, 800, 12000, S.Unknown);
            Check(F.None, 10000, 12500, 21000, 800, 12000, S.Incompatible);
            Check(F.LooseBulk, 10000, 12500, 21000, 800, 12000, S.Success, 2, 10900, 1100);
            Check(F.LooseBulk, 10000, 801, 10000, 800, 900, S.NoSolution);
            Check(F.LooseBulk, 10000, 800, 10000, 800, 900, S.Success, 1, 0, 900);
            Check(F.LooseBulk, 10000, 800, 10800, 800, 700, S.Success, 0, 800, 0);
            Check(F.LooseBulk, 10000, 800, 11000, 0, 900, S.InvalidInput);
            Check(F.LooseBulk, 10000, -1, 11000, 800, 900, S.InvalidInput);
            Check(F.LooseBulk, 10000, 0, 9999, 800, 900, S.NoSolution);
            Check(F.LooseBulk, 1, long.MaxValue, 1, 1, 1, S.InvalidInput);
            Check(F.LooseBulk, 1, long.MaxValue - 1, 1, long.MaxValue, 1, S.NoSolution);
        }

        static void Check(F? declared, long tare, long cargo, long limit, long portion,
            long order, S expected, long count = 0, long remaining = 0, long shortage = 0)
        {
            var result = QuarryTrim.Calculate(declared, tare, cargo, limit, portion, order);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(count, result.PortionsToRemove);
            Assert.AreEqual(remaining, result.RemainingKg);
            Assert.AreEqual(shortage, result.ShortfallKg);
        }
    }
}
