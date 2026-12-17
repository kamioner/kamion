using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using J = Game.Gameplay.DockTransferJoin;
using R = Game.Gameplay.DockTransferJoin.Receipt;
using S = Game.Gameplay.DockTransferJoin.State;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — wszystkie dane prób.
    public class B2106Tests
    {
        private static void Check(F? declared, string[] ids, R[] scans, S expected,
            long? minute = null, string missing = "", string closing = "")
        {
            var result = J.Evaluate(declared, ids, scans);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(minute, result.CompletedAt);
            Assert.AreEqual(missing, string.Join(",", result.Missing));
            Assert.AreEqual(closing, string.Join(",", result.Closing));
        }

        [Test]
        public void DeclarationGatesEvaluation()
        {
            Check(null, null, null, S.Unknown);
            Check(F.None, null, null, S.Incompatible);
            Check((F)128, null, null, S.Unknown);
        }

        [Test]
        public void ForeignIdAndRescanDoNotFillGaps()
        {
            Check(F.Pallets, new[] { "a", "B", "A", "B" },
                new[] { new R("X", 8), new R("A", 3), new R("A", 4) },
                S.Waiting, missing: "B,a");
        }

        [Test]
        public void AllLatestFirstReceiptsCloseTogether()
        {
            var ids = new[] { "C", "A", "B" };
            var scans = new[] { new R("C", 9), new R("A", 14), new R("B", 9),
                new R("A", 2), new R("X", 17) };
            Check(F.Pallets, ids, scans, S.Complete, 9, closing: "B,C");
            Assert.AreEqual("C,A,B", string.Join(",", ids));
            Assert.AreEqual(14L, scans[1].Minute);
            Array.Reverse(scans);
            Check(F.Pallets, ids, scans, S.Complete, 9, closing: "B,C");
        }

        [Test]
        public void MinuteBoundsAreValid()
        {
            foreach (long time in new[] { 0L, long.MaxValue })
                Check(F.Pallets, new[] { "A" }, new[] { new R("A", time) },
                    S.Complete, time, closing: "A");
        }

        [Test]
        public void InvalidInputProducesNoPartialResult()
        {
            var ids = new[] { "A" };
            var empty = Array.Empty<R>();
            Check(F.Pallets, null, empty, S.Invalid);
            Check(F.Pallets, ids, null, S.Invalid);
            Check(F.Pallets, Array.Empty<string>(), empty, S.Invalid);
            Check(F.Pallets, new[] { " " }, empty, S.Invalid);
            Check(F.Pallets, ids, new R[] { default }, S.Invalid);
            Check(F.Pallets, ids, new[] { new R("A", -1) }, S.Invalid);
            Check(F.Pallets, ids, empty, S.Waiting, missing: "A");
        }
    }
}
