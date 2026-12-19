using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CycleStageBagRelay;

namespace Game.Tests.EditMode
{
    public class B8910Tests
    {
        // WORKING_VALUE: fixture IDs and simulation minutes.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Bag A = new Bag("A", "S", "V", "F", "R");
        static readonly Bag B = new Bag("B", "S", "V", "F", "Q");
        static readonly Scan Load = new Scan(1439, "A", "S", "V", "R");
        static readonly Scan Unload = new Scan(1440, "A", "V", "F", "R");
        static readonly Scan Give = new Scan(1440, "A", "F", "R", "R");

        [Test]
        public void CompletesInterleavedRoutesInInputOrder()
        {
            var result = Replay(Pallets, new[] { B, A }, new[] {
                Load, new Scan(1439, "B", "S", "V", "Q"), Unload, Give,
                new Scan(1440, "B", "V", "F", "Q"), new Scan(long.MaxValue, "B", "F", "Q", "Q")
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(null, result.RejectedIndex);
            Assert.AreEqual(2, result.States.Count);
            Assert.AreEqual(A, result.States[0].Bag);
            Assert.AreEqual(Give, result.States[0].History[2]);
            Assert.AreEqual("Q", result.States[1].Holder);
        }

        [Test]
        public void ReissueStopsBeforeLaterInvalidScan()
        {
            var result = Replay(Pallets, new[] { A }, new[] { Load, Unload, Give, Give, null });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(3, result.RejectedIndex);
            Assert.AreEqual(Give, result.Rejected);
            Assert.AreEqual(true, result.States[0].Delivered);
            Assert.AreEqual(3, result.States[0].History.Count);
            Assert.AreEqual("R", result.States[0].Holder);
        }

        [Test]
        public void ChecksSenderDestinationAndFinalRecipientIndependently()
        {
            foreach (var bad in new[] {
                new Scan(1440, "A", "S", "F", "R"),
                new Scan(1440, "A", "V", "R", "R"),
                new Scan(1440, "A", "V", "F", "Q") })
            {
                var result = Replay(Pallets, new[] { A, B }, new[] { Load, bad, Unload });
                Assert.AreEqual(Outcome.Infeasible, result.Status);
                Assert.AreEqual(1, result.RejectedIndex);
                Assert.AreEqual("V", result.States[0].Holder);
                Assert.AreEqual("S", result.States[1].Holder);
            }
        }

        [Test]
        public void RejectsBadDefinitions()
        {
            foreach (var bags in new[] { new Bag[0], new[] { A, A }, new[] { A, null },
                new[] { new Bag(" ", "S", "V", "F", "R") },
                new[] { new Bag("A", "S", "V", "V", "R") } })
            {
                var result = Replay(Pallets, bags, new Scan[0]);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.States);
            }
        }

        [Test]
        public void InvalidScanPreservesPrefix()
        {
            foreach (var bad in new[] { null, new Scan(1438, "A", "V", "F", "R"),
                new Scan(1440, "a", "V", "F", "R"), new Scan(1440, "A", "V", "?", "R") })
            {
                var result = Replay(Pallets, new[] { A }, new[] { Load, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.RejectedIndex);
                Assert.AreEqual(Load, result.States[0].History[0]);
            }
        }

        [Test]
        public void GatesBeforeInputValidation()
        {
            var unknown = Replay(null, null, null);
            var incompatible = Replay(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.AreEqual(null, unknown.States);
            Assert.AreEqual(null, incompatible.States);
        }

        [Test]
        public void ReplayIsRepeatableAndLeavesInputsIntact()
        {
            var bags = new[] { B, A };
            var scans = new[] { Load, Unload };
            var first = Replay(Pallets, bags, scans);
            var second = Replay(Pallets, bags, scans);
            Assert.AreEqual(Outcome.InProgress, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual("F", first.States[0].Holder);
            Assert.AreEqual(first.States[0].Holder, second.States[0].Holder);
            Assert.AreEqual(B, bags[0]);
            Assert.AreEqual(Load, scans[0]);
            Assert.AreEqual(Unload, scans[1]);
        }
    }
}
