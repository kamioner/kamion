using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveBranchSplit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic visits, pallet IDs and slot limits.
    public sealed class B8308Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;
        static readonly string[] Empty = Array.Empty<string>();

        static Result Run(int capacity, string[] initial, params Stop[] stops)
        {
            var result = Check(P, capacity, initial, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            return result.Operation.Value;
        }

        [Test]
        public void ReplaceAtCapacityThenDeliverPickup()
        {
            var r = Run(1, new[] { "A" },
                new Stop("z", new[] { "A" }, new[] { "B" }),
                new Stop("a", new[] { "B" }, Empty));
            Assert.AreEqual(Outcome.Feasible, r.Status);
            Assert.AreEqual(1, r.Peak);
            Assert.IsNull(r.FirstOverStop);
            Assert.IsFalse(r.OverAtStart);
        }

        [Test]
        public void FirstOverloadPrecedesPeak()
        {
            var r = Run(1, Empty, new Stop("z", Empty, new[] { "A", "a" }),
                new Stop("a", Empty, new[] { "B" }));
            Assert.AreEqual(Outcome.OverCapacity, r.Status);
            Assert.AreEqual("z", r.FirstOverStop);
            Assert.AreEqual(3, r.Peak);
            Assert.IsFalse(r.OverAtStart);
        }

        [Test]
        public void StartCountsEvenAfterUnloading()
        {
            var r = Run(1, new[] { "A", "B" }, new Stop("v", new[] { "A" }, Empty));
            Assert.AreEqual(Outcome.OverCapacity, r.Status);
            Assert.IsTrue(r.OverAtStart);
            Assert.IsNull(r.FirstOverStop);
            Assert.AreEqual(2, r.Peak);
        }

        [Test]
        public void MissingDeliveryCannotUseLaterPickup()
        {
            var r = Run(2, new[] { "B" }, new Stop("v", new[] { "Z", "A" }, new[] { "Z" }));
            Assert.AreEqual(Outcome.MissingPallet, r.Status);
            Assert.AreEqual("v", r.FailureStop);
            Assert.AreEqual("Z", r.PalletId);
            Assert.AreEqual(1, r.Peak);
        }

        [Test]
        public void CannotCollectLoadedPallet()
        {
            var r = Run(2, new[] { "A" }, new Stop("v", Empty, new[] { "A" }));
            Assert.AreEqual(Outcome.AlreadyLoaded, r.Status);
            Assert.AreEqual("A", r.PalletId);
            Assert.AreEqual("v", r.FailureStop);
        }

        [Test]
        public void RejectMalformedManifestBeforeSimulation()
        {
            var duplicate = new[] { "A", "A" };
            var visit = new Stop("v", new[] { "absent" }, Empty);
            Assert.AreEqual(Outcome.InvalidData, Run(0, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(-1, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, duplicate).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, visit, visit).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, new Stop(" ", Empty, Empty)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, new Stop("v", null, Empty)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, new Stop("v", Empty, null)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, new Stop("v", duplicate, Empty)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, Empty, new Stop("v", Empty, duplicate)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(1, new string[] { null }).Status);
            Assert.IsNull(Run(1, new[] { " A" }).Peak);
        }

        [Test]
        public void FitGatesEvenInvalidInput()
        {
            var unknown = Check(null, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Operation);
            var flags = Check((CargoFit.Feature)128, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Fit);
            Assert.IsNull(flags.Operation);
            var incompatible = Check(CargoFit.Feature.None, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Operation);
        }

        [Test]
        public void RepeatWithoutChangingInputs()
        {
            var initial = new[] { "Z", "A" };
            var stops = new[] { new Stop("z", new[] { "Z", "A" }, new[] { "Y", "B" }),
                new Stop("a", new[] { "Y" }, new[] { "Z" }) };
            var first = Run(int.MaxValue, initial, stops);
            Assert.AreEqual(Outcome.Feasible, first.Status);
            Assert.AreEqual(first, Run(int.MaxValue, initial, stops));
            Assert.AreEqual("Z,A", string.Join(",", initial));
            Assert.AreEqual("z", stops[0].Id);
            Assert.AreEqual("Z,A", string.Join(",", stops[0].Deliver));
            Assert.AreEqual("Y,B", string.Join(",", stops[0].Collect));
            Assert.AreEqual(0, Run(int.MaxValue, Empty).Peak);
        }
    }
}
