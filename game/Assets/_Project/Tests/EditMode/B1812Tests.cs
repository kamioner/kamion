using System;
using Game.Gameplay;
using M = Game.Gameplay.BulkReceiverSpace.Movement;
using S = Game.Gameplay.BulkReceiverSpace.Status;
using F = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1812Tests
    {
        private static void Check(S state, F? declared, long initial, M[] movements,
            long? stock = null, long? unload = null, long? remaining = null,
            long capacity = 100, long truck = 60, long arrival = 10)
        {
            var result = BulkReceiverSpace.Calculate(declared, capacity, initial, truck, arrival, movements);
            Assert.AreEqual((state, stock, unload, remaining), result);
        }

        [Test]
        public void ForecastChecksEachMovementAndGatesOnCargoFit()
        {
            var empty = Array.Empty<M>();
            // WORKING_VALUE, synthetic seconds and kilograms.
            var moves = new[] { new M(10, 2, 40), new M(11, 1, 100), new M(10, 1, -30) };
            Check(S.Ready, F.LooseBulk, 80, moves, 90, 10, 50);
            Check(S.Ready, F.LooseBulk, 0, empty, 0, 60, 0);
            Check(S.OutOfBounds, F.LooseBulk, 80, new[] { new M(10, 2, -30), new M(10, 1, 40) });
            Check(S.Unknown, null, 0, empty);
            Check(S.Incompatible, F.None, 0, empty);
            Check(S.Unknown, null, -1, null);
            Check(S.Incompatible, F.None, -1, null);
            Check(S.Unknown, (F)8, 0, empty);
            Check(S.Ready, F.LooseBulk | F.Pallets, 80,
                new[] { new M(10, 0, 50), new M(9, 1, -30) }, 100, 0, 60);
            Check(S.OutOfBounds, F.LooseBulk, 0, new[] { new M(1, 0, -1), new M(2, 1, 1) });
            Check(S.OutOfBounds, F.LooseBulk, 101, new[] { new M(1, 0, -1) });
            Check(S.OutOfBounds, F.LooseBulk, 1, new[] { new M(1, 0, long.MaxValue) });
            Check(S.OutOfBounds, F.LooseBulk, 1, new[] { new M(1, 0, long.MinValue) });
            Check(S.InvalidInput, F.LooseBulk, 0, new[] { new M(1, 0, -1), new M(1, 0, 1) });
            Check(S.InvalidInput, F.LooseBulk, 0, null);
            Check(S.InvalidInput, F.LooseBulk, 0, new[] { new M(-1, 0, 1) });
            Check(S.InvalidInput, F.LooseBulk, 0, new[] { new M(1, -1, 1) });
            Check(S.InvalidInput, F.LooseBulk, 0, empty, capacity: 0);
            Check(S.InvalidInput, F.LooseBulk, 0, empty, truck: -1);
            Check(S.InvalidInput, F.LooseBulk, 0, empty, arrival: -1);
            Assert.AreEqual(2L, moves[0].Operation);
            Assert.AreEqual(11L, moves[1].Seconds);
        }
    }
}
