using NUnit.Framework;
using Game.Gameplay;
using W = Game.Gameplay.GlassArtReceipt.Window;
using A = Game.Gameplay.GlassArtReceipt.Acceptance;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario prices, identifiers and timestamps.
    public class B5515Tests
    {
        [Test]
        public void FirstCompletionPaysOnceOnItsDay()
        {
            var windows = new[] { new W("a", 17, "x", "y"), new W("b", 20, "z"),
                new W("c", 30, "w"), new W("d", 12, "u", "v"), new W("D", 10, "X") };
            var history = new[] { new A("u", 0), new A("x", 1), new A("x", 2),
                new A("z", 1439), new A("y", 1440), new A("w", 1440), new A("y", 2880) };
            for (int run = 0; run < 2; run++)
            {
                var response = GlassArtReceipt.Calculate(F.Pallets | F.Refrigeration, windows, history);
                Assert.AreEqual(V.Compatible, response.Status);
                var report = response.Result;
                CollectionAssert.AreEqual(new long[] { 0, 1 }, report.GroszeByDay.Keys);
                Assert.AreEqual(20, report.GroszeByDay[0]);
                Assert.AreEqual(47, report.GroszeByDay[1]);
                CollectionAssert.AreEqual(new[] { "D", "d" }, report.Incomplete);
            }
            Assert.AreEqual("d", windows[3].Id);
            Assert.AreEqual("y", history[4].PaneId);
            CollectionAssert.AreEqual(new[] { "x", "y" }, windows[0].Required);
        }

        [Test]
        public void EmptyHistoryLeavesWindowUnpaid()
        {
            var report = GlassArtReceipt.Calculate(F.Pallets, new[] { new W("a", 1, "x") }, new A[0]).Result;
            Assert.IsEmpty(report.GroszeByDay);
            CollectionAssert.AreEqual(new[] { "a" }, report.Incomplete);
        }

        [Test]
        public void IndependentDaysCanEachReachMaximum()
        {
            var report = GlassArtReceipt.Calculate(F.Pallets,
                new[] { new W("a", long.MaxValue, "x"), new W("b", long.MaxValue, "y") },
                new[] { new A("x", 0), new A("y", long.MaxValue) }).Result;
            Assert.AreEqual(long.MaxValue, report.GroszeByDay[0]);
            Assert.AreEqual(long.MaxValue, report.GroszeByDay[long.MaxValue / 1440]);
            Assert.IsEmpty(report.Incomplete);
        }

        [TestCase(-1, V.Unknown)]
        [TestCase(8, V.Unknown)]
        [TestCase(0, V.Incompatible)]
        [TestCase(2, V.Incompatible)]
        public void VehicleGate(int flags, V expected)
        {
            F? declared = flags == -1 ? (F?)null : (F)flags;
            var response = GlassArtReceipt.Calculate(declared, new[] { new W("a", 1, "x") },
                new[] { new A("x", 0) });
            Assert.AreEqual(expected, response.Status);
            Assert.IsNull(response.Result);
        }

        static void Invalid(W[] windows, params A[] history)
        {
            var response = GlassArtReceipt.Calculate(F.Pallets, windows, history);
            Assert.AreEqual(V.Compatible, response.Status);
            Assert.IsNull(response.Result);
        }

        [Test]
        public void SharedPaneIsAmbiguous()
        {
            Invalid(new[] { new W("a", 1, "x"), new W("b", 2, "x") });
        }

        [Test]
        public void InvalidDefinitions()
        {
            Invalid(null);
            Invalid(new[] { new W(" ", 1, "x") });
            Invalid(new[] { new W("a", -1, "x") });
            Invalid(new[] { new W("a", 1) });
            Invalid(new[] { new W("a", 1, null) });
            Invalid(new[] { new W("a", 1, "") });
            Invalid(new[] { new W("a", 1, "x", "x") });
            Invalid(new[] { new W("a", 1, "x"), new W("a", 1, "y") });
        }

        [Test]
        public void BadHistoryReturnsNoPartialReport()
        {
            var windows = new[] { new W("a", 1, "x") };
            Invalid(windows, null);
            Invalid(windows, default(A));
            Invalid(windows, new A("x", -1));
            Invalid(windows, new A("x", 1), new A("x", 0));
            Invalid(windows, new A("x", 1), new A("unknown", 2));
        }

        [Test]
        public void DailyOverflowInvalidatesReport()
        {
            Invalid(new[] { new W("a", long.MaxValue, "x"), new W("b", 1, "y") },
                new A("x", 0), new A("y", 1));
        }
    }
}
