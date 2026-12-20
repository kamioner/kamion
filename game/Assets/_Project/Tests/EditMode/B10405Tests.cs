using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueLaneSpanFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lane and beam dimensions in mm.
    public class B10405Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReportsPairsAndShortagesInLengthOrder()
        {
            var lanes = new[] { new Lane("D", 15000), new Lane("C", 13000),
                new Lane("B", 12000), new Lane("A", 10000) };
            var beams = new[] { new Beam("old", 8000, 9000), new Beam("X", 12000, 14000),
                new Beam("Y", 15000, 15000) };
            var result = Assign(Pallets, lanes, beams);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("B", "X"), ("D", "Y") }, result.Allocation.Pairs);
            Assert.AreEqual(new[] { "A", "C" }, result.Allocation.MissingLaneIds);
        }

        [Test]
        public void SavesUniversalBeamForLongerLane()
        {
            var result = Assign(Pallets, new[] { new Lane("L", 15000), new Lane("S", 12000) },
                new[] { new Beam("A", 10000, 15000), new Beam("Z", 12000, 13000) });
            Assert.AreEqual(new[] { ("S", "Z"), ("L", "A") }, result.Allocation.Pairs);
            Assert.IsEmpty(result.Allocation.MissingLaneIds);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInputs()
        {
            var lanes = new[] { new Lane("a", int.MaxValue), new Lane("Z", int.MaxValue) };
            var beams = new[] { new Beam("b", 1, int.MaxValue), new Beam("Y", 2, int.MaxValue) };
            var originalLanes = (Lane[])lanes.Clone();
            var originalBeams = (Beam[])beams.Clone();
            var expected = new[] { ("Z", "Y"), ("a", "b") };
            Assert.AreEqual(expected, Assign(Pallets, lanes, beams).Allocation.Pairs);
            Assert.AreEqual(expected, Assign(Pallets, lanes, beams).Allocation.Pairs);
            Assert.AreEqual(originalLanes, lanes);
            Assert.AreEqual(originalBeams, beams);
            Array.Reverse(lanes);
            Array.Reverse(beams);
            Assert.AreEqual(expected, Assign(Pallets, lanes, beams).Allocation.Pairs);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var incompatible = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Allocation);
        }

        [Test]
        public void RejectsInvalidDataEvenWithoutDemandOrSupply()
        {
            var lanes = Array.Empty<Lane>();
            var beams = Array.Empty<Beam>();
            var lane = new Lane("L", 1);
            var beam = new Beam("B", 1, 2);
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, beams));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, lanes, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { lane, lane }, beams));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, lanes, new[] { beam, beam }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Lane(" ", 1) }, beams));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, lanes, new[] { new Beam(null, 1, 2) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Lane("L", 0) }, beams));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, lanes, new[] { new Beam("B", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, lanes, new[] { new Beam("B", 2, 1) }));
        }
    }
}
