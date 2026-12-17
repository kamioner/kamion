using System;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PickupDelay;

using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2312Tests
    {
        [Test]
        public void WaitingAcrossMidnight()
        {
            // WORKING_VALUE: synthetic simulation minutes.
            var direct = Array.Empty<Stop>();
            var route = new[] { new Stop(10, 1445, 5), new Stop(5, 1460, 5) };
            Check(Calculate(Feature.Pallets, 1420, 20, route, 10), Status.Calculated, 1475, 1475, 0, 20);
            Check(Calculate(Feature.Pallets, 1420, 30, route, 10), Status.Calculated, 1475, 1485, 10, 20);
            Check(Calculate(Feature.Pallets, 1420, 0, route, 10), Status.Calculated, 1475, 1475, 0, 0);
        }

        [Test]
        public void DeclarationsZeroMissingInvalidAndOverflow()
        {
            // WORKING_VALUE
            var direct = Array.Empty<Stop>();
            Check(Calculate(null, 0, 0, direct, 0), Status.Unknown);
            Check(Calculate(Feature.None, 0, 0, direct, 0), Status.Incompatible);
            Check(Calculate(Feature.Pallets, 0, 0, direct, 0), Status.Calculated, 0, 0, 0, 0);
            Check(Calculate(Feature.Pallets, 0, 5, direct, 10), Status.Calculated, 10, 15, 5, 0);
            Check(Calculate(Feature.Pallets, 0, null, direct, 0), Status.Unknown);
            Check(Calculate(Feature.Pallets, 0, 0, null, 0), Status.Unknown);
            Check(Calculate(Feature.Pallets, 0, 0, new[] { new Stop(0, null, 0) }, 0), Status.Unknown);
            Check(Calculate(Feature.Pallets, 0, -1, direct, 0), Status.Invalid);
            Check(Calculate(Feature.Pallets, 0, 0, new[] { new Stop(-1, 0, 0) }, 0), Status.Invalid);
            Check(Calculate(Feature.Pallets, long.MaxValue, 1, direct, 0), Status.Overflow);
            Check(Calculate(Feature.Pallets, 0, 0, new[] { new Stop(0, long.MaxValue, 1) }, 0), Status.Overflow);
            Check(Calculate(Feature.Pallets, 0, 1, direct, long.MaxValue), Status.Overflow);
        }

        private static void Check(Result result, Status expected, long? planned = null,
            long? delayed = null, long? remaining = null, long? absorbed = null)
        {
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.PlannedArrival, Is.EqualTo(planned));
            Assert.That(result.DelayedArrival, Is.EqualTo(delayed));
            Assert.That(result.RemainingMinutes, Is.EqualTo(remaining));
            Assert.That(result.AbsorbedMinutes, Is.EqualTo(absorbed));
        }
    }
}
