using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BulkScalePair;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B1809Tests
    {
        private static readonly Ticket Gross = new Ticket("Z", "K", 100, 20000);
        private static Ticket T(long seconds, long kg = 8000) => new Ticket("Z", "K", seconds, kg);

        [Test]
        public void LatestEarlierOnSameRigAndTripInEitherOrder()
        {
            var rows = new[] { T(95), new Ticket("Z", "k", 99, 9000), new Ticket("z", "K", 98, 9000),
                T(92, 8100), T(100, 9000), T(101, 9000) };
            foreach (var input in new[] { rows, rows.Reverse().ToArray() })
            {
                var copy = input.ToArray();
                var result = Match(F.LooseBulk, Gross, input, 10);
                Assert.AreEqual(Status.Matched, result.State);
                Assert.AreEqual(T(95), result.Tare);
                Assert.AreEqual(12000L, result.NetKg);
                CollectionAssert.AreEqual(copy, input);
            }
            Assert.AreEqual(Status.NoTare, Match(F.LooseBulk, Gross,
                new[] { new Ticket("Z", "X", 99, 9000) }, 10).State);
        }

        [Test]
        public void AgeIncludesLowerTimeBoundaryAndExcludesGross()
        {
            Assert.AreEqual(11500L, Match(F.LooseBulk, Gross, new[] { T(90, 8500) }, 10).NetKg);
            Assert.AreEqual(Status.NoTare, Match(F.LooseBulk, Gross, new[] { T(89), T(100) }, 10).State);
            Assert.AreEqual(Status.NoTare, Match(F.LooseBulk, Gross, new[] { T(99) }, 0).State);
            var max = T(long.MaxValue, long.MaxValue);
            Assert.AreEqual(long.MaxValue - 1, Match(F.LooseBulk, max, new[] { T(0, 1) }, long.MaxValue).NetKg);
        }

        [Test]
        public void OnlyLatestTieBlocksNetAndNegativeCannotFallBack()
        {
            var tie = Match(F.LooseBulk, Gross, new[] { T(99), T(99, 8100) }, 10);
            Assert.AreEqual(Status.Ambiguous, tie.State);
            Assert.IsNull(tie.Tare);
            Assert.IsNull(tie.NetKg);
            Assert.AreEqual(0L, Match(F.LooseBulk, Gross, new[] { T(91), T(91), T(99, 20000) }, 10).NetKg);
            var negative = Match(F.LooseBulk, Gross, new[] { T(98), T(99, 20001) }, 10);
            Assert.AreEqual(Status.NegativeNet, negative.State);
            Assert.AreEqual(T(99, 20001), negative.Tare);
            Assert.IsNull(negative.NetKg);
        }

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Match(null, Gross, new[] { T(95) }, 10).State);
            Assert.AreEqual(Status.Incompatible, Match(F.None, Gross, new[] { T(95) }, 10).State);
            Assert.AreEqual(Status.Unknown, Match(null, default, null, -1).State);
            Assert.AreEqual(Status.Incompatible, Match(F.None, default, null, -1).State);
            Assert.AreEqual(Status.InvalidInput, Match(F.LooseBulk, Gross, null, 10).State);
            Assert.AreEqual(Status.InvalidInput, Match(F.LooseBulk, default, new[] { T(91) }, 10).State);
            Assert.AreEqual(Status.InvalidInput, Match(F.LooseBulk, Gross, new[] { T(91) }, -1).State);
            foreach (var bad in new[] { new Ticket(" ", "K", 91, 1), new Ticket("Z", null, 91, 1), T(-1), T(91, 0) })
                Assert.AreEqual(Status.InvalidInput, Match(F.LooseBulk, Gross, new[] { T(91), bad }, 10).State);
        }
    }
}
