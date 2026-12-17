using System;
using Game.Gameplay;
using NUnit.Framework;
using D = Game.Gameplay.DockTransferDwell;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs, minutes, limits and declarations.
    public class B2111Tests
    {
        [Test]
        public void DeclarationGatesEvaluation()
        {
            foreach (F? declared in new F?[] { null, F.None, F.Pallets })
            {
                var expected = declared == null ? V.Unknown :
                    declared == F.None ? V.Incompatible : V.Compatible;
                var result = D.Evaluate(declared, 60, new[] { new D.Stay("P", 10, null, 20) });
                Assert.AreEqual(expected, result.Status);
                Assert.AreEqual(expected == V.Compatible ? 1 : 0, result.Overruns.Count);
            }
            Assert.AreEqual(V.Unknown, D.Evaluate(null, -1, null).Status);
            Assert.AreEqual(V.Incompatible, D.Evaluate(F.None, -1, null).Status);
        }

        [Test]
        public void ObservationCapsFutureReleaseAndSortsOnlyStrictOverruns()
        {
            var stays = new[]
            {
                new D.Stay("a", 10, 90, 40),
                new D.Stay("Z", 20, 60, 30),
                new D.Stay("B", 25, 55, 5),
                new D.Stay("equal", 10, null, 50),
                new D.Stay("future", 61, null, 0),
                new D.Stay("now", 60, null, 0),
                new D.Stay("C", 50, null, 6)
            };
            var original = (D.Stay[])stays.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var rows = D.Evaluate(F.Pallets, 60, stays).Overruns;
                Assert.AreEqual(4, rows.Count);
                Check(rows[0], "B", 30, 25, true);
                Check(rows[1], "Z", 40, 10, true);
                Check(rows[2], "a", 50, 10, false);
                Check(rows[3], "C", 10, 4, false);
                for (int i = 0; i < stays.Length; i++)
                    Assert.AreEqual(original[i], stays[i]);
                Array.Reverse(stays);
                Array.Reverse(original);
            }
        }

        static void Check(D.Overrun row, string id, long duration, long excess, bool closed)
        {
            Assert.AreEqual(id, row.Id);
            Assert.AreEqual(duration, row.DwellMinutes);
            Assert.AreEqual(excess, row.ExcessMinutes);
            Assert.AreEqual(closed, row.IsClosed);
        }

        [Test]
        public void MaximumMinuteDoesNotWrap()
        {
            var rows = D.Evaluate(F.Pallets, long.MaxValue, new[]
            {
                new D.Stay("X", 0, null, 0),
                new D.Stay("Y", 1, null, long.MaxValue)
            }).Overruns;
            Assert.AreEqual(1, rows.Count);
            Check(rows[0], "X", long.MaxValue, long.MaxValue, false);
        }

        [Test]
        public void InvalidInputsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => D.Evaluate(F.Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => D.Evaluate(F.Pallets, -1, Array.Empty<D.Stay>()));
            var valid = new D.Stay("A", 0, null, 0);
            foreach (var bad in new[]
            {
                default(D.Stay), new D.Stay(" ", 0, null, 0), valid,
                new D.Stay("B", -1, null, 0), new D.Stay("B", 2, 1, 0),
                new D.Stay("B", 0, null, -1)
            })
                Assert.Throws<ArgumentException>(() => D.Evaluate(F.Pallets, 10, new[] { valid, bad }));
        }
    }
}
