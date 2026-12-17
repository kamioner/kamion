using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.FerryDischarge;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2211Tests
    {
        private const Feature P = Feature.Pallets;

        private static void Check(long? dock, long? ramp, Rig[] lane, string id, Feature? declared,
            Status expected, long? start = null, long? end = null)
        {
            var result = Calculate(dock, ramp, lane, id, P, declared);
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.StartMinute, Is.EqualTo(start));
            Assert.That(result.EndMinute, Is.EqualTo(end));
        }

        [Test]
        public void SingleLaneIntervalsAndRejectedInputs()
        {
            // WORKING_VALUE
            var lane = new[] { new Rig("a", 1, 5), new Rig("Z", 1, 3), new Rig("X", 0, 2) };
            Check(10, 15, lane, "X", P, Status.Scheduled, 15, 17);
            Check(10, 15, lane, "Z", P, Status.Scheduled, 17, 20);
            Check(10, 15, lane, "a", P, Status.Scheduled, 20, 25);
            Check(15, 10, lane, "a", P, Status.Scheduled, 20, 25);
            Check(10, 15, lane, "A", P, Status.NotFound);
            Check(10, 15, lane, null, P, Status.MissingData);
            Check(10, 15, lane, "X", null, Status.Unknown);
            Check(10, 15, lane, "X", Feature.None, Status.Incompatible);
            Check(10, 15, lane, "X", (Feature)8, Status.Unknown);
            Check(null, 0, lane, "X", P, Status.MissingData);
            Check(0, -1, lane, "X", P, Status.InvalidData);
            Check(0, 0, new[] { new Rig("X", 0, 0) }, "X", P, Status.Scheduled, 0, 0);
            Check(0, 0, new[] { new Rig("X", 0, null) }, "X", P, Status.MissingData);
            Check(0, 0, new[] { new Rig("X", 0, -1) }, "X", P, Status.InvalidData);
            Check(0, 0, new[] { lane[0], lane[0] }, "a", P, Status.InvalidData);
            Check(long.MaxValue, 0, lane, "X", P, Status.Overflow);
            Check(long.MaxValue, 0, lane, "a", P, Status.Overflow);
        }
    }
}
