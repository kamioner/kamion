using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PickupSlots;

// WORKING_VALUE: wszystkie dane scenariuszy próbnych.
namespace Game.Tests.EditMode
{
    public class B2305Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void FullBeforeLast()
        {
            var stops = new[] { new Stop("c", 30, 1), new Stop("a", 20, 3), new Stop("Z", 20, 2) };
            var r = Check(P, 8, 2, 1, stops);
            Assert.AreEqual(Status.Exceeded, r.State);
            Assert.AreEqual(5L, r.InitiallyFree.Value);
            Assert.AreEqual(3, r.AfterStops.Count);
            Assert.AreEqual("Z", r.AfterStops[0].Id);
            Assert.AreEqual(3L, r.AfterStops[0].Free);
            Assert.AreEqual("a", r.AfterStops[1].Id);
            Assert.AreEqual(0L, r.AfterStops[1].Free);
            Assert.AreEqual(0L, r.AfterStops[1].Shortage);
            Assert.AreEqual(0L, r.AfterStops[2].Free);
            Assert.AreEqual("c", r.FirstExceeded.Value.Id);
            Assert.AreEqual(1L, r.FirstExceeded.Value.Shortage);
            Assert.AreEqual("c", stops[0].Id);
        }

        [Test]
        public void FitsAndZero()
        {
            var r = Check(P, 8, 2, 1, new[] { new Stop("A", 0, 4), new Stop("B", 1, 0) });
            Assert.AreEqual(Status.Fits, r.State);
            Assert.AreEqual(1L, r.AfterStops[1].Free);
            Assert.AreEqual(false, r.FirstExceeded.HasValue);
            Assert.AreEqual(0L, Check(P, 0, 0, 0, new Stop[0]).InitiallyFree.Value);
        }

        [Test]
        public void FirstIsPreserved()
        {
            var r = Check(P, 1, 0, 0, new[] { new Stop("B", 2, 3), new Stop("A", 1, 2) });
            Assert.AreEqual("A", r.FirstExceeded.Value.Id);
            Assert.AreEqual(1L, r.FirstExceeded.Value.Shortage);
            Assert.AreEqual(4L, r.AfterStops[1].Shortage);
        }

        [Test]
        public void Declarations()
        {
            var stops = new[] { new Stop("A", 0, 1) };
            var unknown = Check(null, 1, 0, 0, stops);
            var rejected = Check(CargoFit.Feature.None, 1, 0, 0, stops);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.AreEqual(false, unknown.InitiallyFree.HasValue);
            Assert.AreEqual(Status.Incompatible, rejected.State);
            Assert.AreEqual(0, rejected.AfterStops.Count);
            Assert.AreEqual(Status.Fits, Check(P, 1, 0, 0, stops).State);
        }

        [Test]
        public void BadData()
        {
            var empty = new Stop[0];
            Assert.AreEqual(Status.Unknown, Check(P, null, 0, 0, empty).State);
            Assert.AreEqual(Status.Unknown, Check(P, 1, 0, 0, null).State);
            Assert.AreEqual(Status.Unknown, Check(P, 1, 0, 0, new[] { new Stop("A", 0, null) }).State);
            Assert.AreEqual(Status.Invalid, Check(P, 4, 3, 2, empty).State);
            Assert.AreEqual(Status.Invalid, Check(P, 4, -1, 0, empty).State);
            Assert.AreEqual(Status.Invalid, Check(P, 4, 0, 0, new[] { new Stop("A", -1, 1) }).State);
            Assert.AreEqual(Status.Invalid, Check(P, 4, 0, 0, new[] { new Stop("A", 0, -1) }).State);
            Assert.AreEqual(Status.Invalid, Check(P, 4, 0, 0, new[] { new Stop("A", 0, 1), new Stop("A", 2, 1) }).State);
            var r = Check(P, long.MaxValue, 0, 0, new[] { new Stop("A", 0, long.MaxValue), new Stop("B", 1, 1) });
            Assert.AreEqual(Status.Overflow, r.State);
            Assert.AreEqual(0, r.AfterStops.Count);
        }
    }
}
