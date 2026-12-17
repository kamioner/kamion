using NUnit.Framework;
using Game.Gameplay;
using I = Game.Gameplay.FerryPower.Interval;
using S = Game.Gameplay.FerryPower.State;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2214Tests
    {
        // WORKING_VALUE: synthetic minutes and IDs.
        static readonly I Trip = new I("T", 100, 200);
        const F Full = F.Pallets | F.Refrigeration;

        static void Verify(F? declared, I? trip, I[] periods, S state,
            long? minutes = null, I? longest = null, params I[] gaps)
        {
            var result = FerryPower.Check(declared, trip, periods);
            Assert.AreEqual(state, result.Status);
            Assert.AreEqual(minutes, result.LongestMinutes);
            Assert.AreEqual(longest, result.Longest);
            if (state == S.Complete) CollectionAssert.AreEqual(gaps, result.Gaps);
            else Assert.IsNull(result.Gaps);
        }

        [Test]
        public void UnionAndClipping()
        {
            Verify(Full, Trip, new[] { new I("b", 130, 160), new I("a", 110, 140),
                new I("c", 135, 145), new I("d", 160, 170), new I("e", 190, 210) },
                S.Complete, 20, new I("e", 170, 190), new I("a", 100, 110), new I("e", 170, 190));
            Verify(Full, Trip, new[] { new I("x", 80, 100), new I("y", 205, 230) },
                S.Complete, 100, Trip, Trip);
            Verify(Full, Trip, new I[0], S.Complete, 100, Trip, Trip);
            Verify(Full, Trip, new[] { new I("x", 90, 210) }, S.Complete, 0);
            Verify(Full, Trip, new[] { new I("a", 110, 140), new I("Z", 150, 200) },
                S.Complete, 10, new I("Z", 140, 150), new I("a", 100, 110), new I("Z", 140, 150));
        }

        [Test]
        public void DeclarationAndMissingData()
        {
            Verify(null, Trip, new I[0], S.Unknown);
            Verify(F.None, Trip, new I[0], S.Incompatible);
            Verify(F.Pallets, Trip, new I[0], S.Incompatible);
            Verify(Full, Trip, null, S.Unknown);
            Verify(Full, null, new I[0], S.Unknown);
        }

        [Test]
        public void InvalidAndOverflow()
        {
            Verify(Full, new I("T", 100, 100), new I[0], S.InvalidRange);
            Verify(Full, Trip, new[] { new I("x", 60, 50) }, S.InvalidRange);
            Verify(Full, new I("T", long.MinValue, 0), new I[0], S.Overflow);
            Verify(Full, Trip, new[] { new I("x", -1, long.MaxValue) }, S.Overflow);
        }
    }
}
