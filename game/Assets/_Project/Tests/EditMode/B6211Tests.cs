using System;
using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.GelatoReroute;
using W = Game.Gameplay.GelatoReroute.Warehouse;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample times and energy amounts are test fixtures.
    public class B6211Tests
    {
        private const F Both = F.Pallets | F.Refrigeration;
        private static readonly W Valid = new W("A", 1439, 1441, 1446, 70, 10);

        [Test]
        public void WaitAcrossMidnightUsesExactReserveAndEndsAtClosing()
        {
            var result = R.Choose(Both, 100, 20, 5, new[] { Valid });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(R.Outcome.Selected, result.Status);
            var choice = result.Choice.Value;
            Assert.AreEqual("A", choice.Id);
            Assert.AreEqual(1441L, choice.Start);
            Assert.AreEqual(1446L, choice.End);
            Assert.AreEqual(20L, choice.RemainingWh);
        }

        [Test]
        public void EarliestFeasibleStartWinsEvenWithLaterArrival()
        {
            var result = R.Choose(Both, 100, 20, 5, new[] {
                new W("late", 1, 25, 30, 1, 1),
                new W("drive", 2, 0, 30, 81, 0),
                new W("wait", 3, 5, 30, 70, 11),
                new W("short", 6, 0, 10, 1, 0),
                new W("best", 10, 0, 20, 75, 0)
            });
            Assert.AreEqual("best", result.Choice.Value.Id);
            Assert.AreEqual(10L, result.Choice.Value.Start);
            Assert.AreEqual(25L, result.Choice.Value.RemainingWh);
        }

        [Test]
        public void TieIsOrdinalRepeatableAndLeavesInputInPlace()
        {
            var a = new W("a", 1, 5, 20, 1, 1);
            var z = new W("Z", 5, 0, 10, 80, 0);
            var input = new[] { a, z };
            Assert.AreEqual("Z", R.Choose(Both, 100, 20, 5, input).Choice.Value.Id);
            Assert.AreEqual("Z", R.Choose(Both, 100, 20, 5, input).Choice.Value.Id);
            Assert.AreEqual("Z", R.Choose(Both, 100, 20, 5, new[] { z, a }).Choice.Value.Id);
            Assert.AreEqual(a, input[0]);
            Assert.AreEqual(z, input[1]);
        }

        [Test]
        public void NoWarehouseOrInsufficientTimeOrEnergy()
        {
            foreach (var input in new[] {
                Array.Empty<W>(), new[] { Valid },
                new[] { new W("closed", 10, 0, 10, 0, 0) },
                new[] { new W("short", 6, 0, 10, 0, 0) }
            })
            {
                var result = R.Choose(Both, 99, 20, 5, input);
                Assert.AreEqual(R.Outcome.Unreachable, result.Status);
                Assert.AreEqual(false, result.Choice.HasValue);
            }
            Assert.AreEqual(R.Outcome.Unreachable, R.Choose(Both, 1, 2, 5, new[] { Valid }).Status);
        }

        [Test]
        public void InvalidRequest()
        {
            Assert.AreEqual(R.Outcome.InvalidInput, R.Choose(Both, 0, 0, 1, null).Status);
            Assert.AreEqual(R.Outcome.InvalidInput, R.Choose(Both, -1, 0, 1, new[] { Valid }).Status);
            Assert.AreEqual(R.Outcome.InvalidInput, R.Choose(Both, 0, -1, 1, new[] { Valid }).Status);
            Assert.AreEqual(R.Outcome.InvalidInput, R.Choose(Both, 0, 0, 0, new[] { Valid }).Status);
        }

        [Test]
        public void InvalidCandidateAfterValidOneRejectsWholeRequest()
        {
            foreach (var bad in new[] {
                Valid, default(W), new W(" ", 0, 0, 5, 0, 0), new W(" B", 0, 0, 5, 0, 0),
                new W("B", -1, 0, 5, 0, 0), new W("B", 0, -1, 5, 0, 0),
                new W("B", 0, 5, 5, 0, 0), new W("B", 0, 6, 5, 0, 0),
                new W("B", 0, 0, 5, -1, 0), new W("B", 0, 0, 5, 0, -1),
                new W("B", 0, 1, 6, long.MaxValue, 1),
                new W("B", long.MaxValue - 1, 0, long.MaxValue, 0, 0)
            })
            {
                var result = R.Choose(Both, 100, 20, 5, new[] { Valid, bad });
                Assert.AreEqual(R.Outcome.InvalidInput, result.Status);
                Assert.AreEqual(false, result.Choice.HasValue);
            }
        }

        [Test]
        public void MaximumRepresentableTotalsAreValid()
        {
            var w = new W("B", 0, long.MaxValue - 1, long.MaxValue, 1, long.MaxValue - 1);
            var choice = R.Choose(Both, long.MaxValue, 0, 1, new[] { w }).Choice.Value;
            Assert.AreEqual(long.MaxValue, choice.End);
            Assert.AreEqual(0L, choice.RemainingWh);
        }

        private static void CheckBlocked(F? declared, CargoFit.Verdict expected)
        {
            var result = R.Choose(declared, -1, -1, 0, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(R.Outcome.Blocked, result.Status);
            Assert.AreEqual(false, result.Choice.HasValue);
        }

        [Test]
        public void MissingDeclaration() => CheckBlocked(null, CargoFit.Verdict.Unknown);

        [Test]
        public void OnlyPallets() => CheckBlocked(F.Pallets, CargoFit.Verdict.Incompatible);

        [Test]
        public void OnlyRefrigeration() => CheckBlocked(F.Refrigeration, CargoFit.Verdict.Incompatible);
    }
}
