using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CableReelReturnSwap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests and slot limits.
    public class B3607Tests
    {
        const CargoFit.Feature Fits = CargoFit.Feature.Pallets;
        static Pallet Full(string id) => new Pallet(id, Kind.Full);
        static Pallet Empty(string id) => new Pallet(id, Kind.Empty);
        static Stop Visit(string id, string delivery, params Pallet[] returns)
            => new Stop(id, delivery == null ? Array.Empty<string>() : new[] { delivery }, returns);

        [Test]
        public void UnknownSkipsInvalidInput()
        {
            var r = Simulate(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Fit);
            Assert.AreEqual(Outcome.Skipped, r.Status);
            Assert.AreEqual(Outcome.Skipped, Simulate((CargoFit.Feature)128, -1, null, null).Status);
        }

        [Test]
        public void IncompatibleSkipsInvalidInput()
        {
            var r = Simulate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Fit);
            Assert.AreEqual(Outcome.Skipped, r.Status);
        }

        [Test]
        public void DeliveryFreesSlotForSameId()
        {
            var initial = new[] { Full("a"), Full("Z") };
            var stops = new[] { Visit("1", "a", Empty("a")) };
            var r = Simulate(Fits, 2, initial, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Success, r.Status);
            Assert.AreEqual(2, r.Load.Count);
            Assert.AreEqual(Full("Z"), r.Load[0]);
            Assert.AreEqual(Empty("a"), r.Load[1]);
            Assert.AreEqual(Full("a"), initial[0]);
            Assert.AreEqual(Empty("a"), stops[0].Returns[0]);
        }

        [Test]
        public void LastReturnCancelsOnlySecondStop()
        {
            var stops = new[] { Visit("1", "A", Empty("X")),
                Visit("2", "B", Empty("Y"), Empty("Z")), Visit("3", "missing") };
            var r = Simulate(Fits, 2, new[] { Full("A"), Full("B") }, stops);
            Assert.AreEqual(Outcome.NoSolution, r.Status);
            Assert.AreEqual(Reason.NoSpace, r.Failure);
            Assert.AreEqual("2", r.StopId);
            Assert.AreEqual("Z", r.PalletId);
            Assert.AreEqual(2, r.Load.Count);
            Assert.AreEqual(Full("B"), r.Load[0]);
            Assert.AreEqual(Empty("X"), r.Load[1]);
        }

        [Test]
        public void RejectsWrongKindsAndOccupiedIds()
        {
            var load = new[] { Empty("X") };
            Assert.AreEqual(Reason.NotFull, Simulate(Fits, 2, load, new[] { Visit("1", "X") }).Failure);
            Assert.AreEqual(Reason.NotEmpty, Simulate(Fits, 2, load, new[] { Visit("1", null, Full("Y")) }).Failure);
            Assert.AreEqual(Reason.AlreadyLoaded, Simulate(Fits, 2, load, new[] { Visit("1", null, Empty("X")) }).Failure);
        }

        [Test]
        public void RepeatedDeliveryFindsMissingPallet()
        {
            var stop = new Stop("1", new[] { "A", "A" }, Array.Empty<Pallet>());
            var r = Simulate(Fits, 1, new[] { Full("A") }, new[] { stop });
            Assert.AreEqual(Reason.Missing, r.Failure);
            Assert.AreEqual(Full("A"), r.Load[0]);
        }

        [Test]
        public void InvalidObjectsAndEvents()
        {
            var stops = new[] { Visit("1", null), Visit("1", null) };
            var load = new[] { Full("A") };
            Assert.AreEqual(Outcome.InvalidData, Simulate(Fits, 2, load, stops).Status);
            Assert.AreEqual(Reason.DuplicateId, Simulate(Fits, 2, load, stops).Failure);
            Assert.AreEqual(Reason.DuplicateId, Simulate(Fits, 2, new[] { Full("A"), Empty("A") }, Array.Empty<Stop>()).Failure);
            Assert.AreEqual(Reason.InvalidId, Simulate(Fits, 2, load, new[] { Visit("1", " ") }).Failure);
            Assert.AreEqual(Reason.InvalidKind, Simulate(Fits, 2, load,
                new[] { Visit("1", null, new Pallet("X", (Kind)99)) }).Failure);
            Assert.AreEqual(Reason.InvalidList, Simulate(Fits, 2, load, null).Failure);
        }

        [Test]
        public void CapacityBounds()
        {
            var load = new[] { Full("A") };
            var stops = new[] { Visit("1", "A", Empty("B")) };
            Assert.AreEqual(Reason.InvalidLimit, Simulate(Fits, -1, load, stops).Failure);
            Assert.AreEqual(Reason.InitialOverload, Simulate(Fits, 0, load, stops).Failure);
            Assert.AreEqual(Outcome.Success, Simulate(Fits, int.MaxValue, load, stops).Status);
        }
    }
}
