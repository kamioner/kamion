using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PickupEntrance;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario data below.
    public class B2304Tests
    {
        static Rig Truck => new Rig
        {
            HeightMm = 4000, WidthMm = 2500, HeightMarginMm = 100, WidthMarginMm = 200
        };

        static Gate Entry(string id, int? distance, int height = 4100, int width = 2700)
            => new Gate { Id = id, DistanceToRampM = distance, ClearanceMm = height,
                WidthMm = width, OpenFrom = 60, OpenUntil = 90 };

        static void Check(Status status, Gate[] gates, string id = null, int? distance = null,
            long? minute = 60, Rig? rig = null, CargoFit.Feature? declared = CargoFit.Feature.Pallets)
        {
            var result = Plan(declared, rig ?? Truck, minute, gates);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.GateId);
            Assert.AreEqual(distance, result.DistanceToRampM);
        }

        [Test]
        public void CargoBeforeScenario()
        {
            Check(Status.Unknown, null, declared: null);
            Check(Status.Incompatible, null, declared: CargoFit.Feature.None);
            Check(Status.Unknown, null);
            Check(Status.NoEntrance, new Gate[0]);
        }

        [Test]
        public void ShortestFittingGateAtOpening()
        {
            var gates = new[] { Entry("A", 5, 4099), Entry("B", 10), Entry("C", 15),
                Entry("D", 7, width: 2699), Entry("E", 8) };
            gates[4].OpenUntil = 60;
            gates[4].OpenFrom = 0;
            var original = (Gate[])gates.Clone();
            Check(Status.Selected, gates, "B", 10);
            CollectionAssert.AreEqual(original, gates);
            Check(Status.NoEntrance, gates, minute: 90);
            Check(Status.Unknown, gates, minute: null);
        }

        [Test]
        public void OrdinalTieAndMissingDistance()
        {
            Check(Status.Selected, new[] { Entry("a", 0), Entry("Z", 0) }, "Z", 0);
            Check(Status.Selected, new[] { Entry("Z", 0), Entry("a", 0) }, "Z", 0);
            Check(Status.Unknown, new[] { Entry("A", null), Entry("B", 10) });
        }

        [Test]
        public void InvalidRangesAndOverflow()
        {
            var gate = Entry("A", 0);
            var rig = Truck;
            rig.WidthMm = int.MaxValue;
            Check(Status.InvalidInput, new[] { gate }, rig: rig);
            Check(Status.InvalidInput, new[] { gate, gate });
            Check(Status.InvalidInput, new[] { Entry("A", -1) });
            gate.OpenUntil = gate.OpenFrom;
            Check(Status.InvalidInput, new[] { gate });
        }
    }
}
