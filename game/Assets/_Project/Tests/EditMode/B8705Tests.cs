using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairyHaulDock;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny scenariusz ramp chłodni na Podlasiu.
    public class B8705Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        static Ramp Ramp(string id, long open, long close, params Blockade[] blocks)
            => new Ramp(id, new Window(open, close), blocks);

        [Test]
        public void TypicalEarliestWindowAcrossRamps()
        {
            var r1 = Ramp("R1", 360, 720,
                new Blockade("B2", 420, 470),
                new Blockade("B1", 400, 430), // nakłada się z B2 -> scalone [400, 470)
                new Blockade("B3", 600, 640));
            var r2 = Ramp("R2", 300, 500);
            var result = Find(Both, 390, 40, new[] { r1, r2 });
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.IsTrue(result.Slot.HasValue);
            Assert.AreEqual("R2", result.Slot.Value.RampId);
            Assert.AreEqual(390L, result.Slot.Value.Start);
            Assert.AreEqual(430L, result.Slot.Value.End);

            // Sama R1: start 390, 390+40=430 > 400 -> skok za scaloną blokadę na 470.
            var onlyR1 = Find(Both, 390, 40, new[] { r1 });
            Assert.AreEqual(Outcome.Found, onlyR1.Status);
            Assert.AreEqual("R1", onlyR1.Slot.Value.RampId);
            Assert.AreEqual(470L, onlyR1.Slot.Value.Start);
            Assert.AreEqual(510L, onlyR1.Slot.Value.End);
        }

        [Test]
        public void BoundaryServiceEndsExactlyAtBlockadeStart()
        {
            var ramp = Ramp("A", 0, 100, new Blockade("B", 50, 80));
            var result = Find(Both, 10, 40, new[] { ramp });
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual("A", result.Slot.Value.RampId);
            Assert.AreEqual(10L, result.Slot.Value.Start);
            Assert.AreEqual(50L, result.Slot.Value.End);
        }

        [Test]
        public void BoundaryServiceEndsExactlyAtWindowClose()
        {
            var ramp = Ramp("A", 0, 100, new Blockade("B", 20, 50));
            var result = Find(Both, 60, 40, new[] { ramp });
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(60L, result.Slot.Value.Start);
            Assert.AreEqual(100L, result.Slot.Value.End);
        }

        [Test]
        public void OrdinalTieBreakOnEqualStart()
        {
            var ramps = new[] { Ramp("b", 0, 200), Ramp("A", 0, 200) };
            var result = Find(Both, 10, 30, ramps);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual("A", result.Slot.Value.RampId);
            Assert.AreEqual(10L, result.Slot.Value.Start);
            Assert.AreEqual(40L, result.Slot.Value.End);
        }

        [Test]
        public void CargoFitVerdictsPrecedeValidation()
        {
            var unknownNull = Find(null, -1, -1, null);
            Assert.AreEqual(Outcome.Unknown, unknownNull.Status);
            Assert.IsFalse(unknownNull.Slot.HasValue);
            Assert.AreEqual(Outcome.Unknown, Find((Feature)8, -1, -1, null).Status);
            var incompatible = Find(Feature.None, -1, -1, null);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.IsFalse(incompatible.Slot.HasValue);
            Assert.AreEqual(Outcome.Incompatible, Find(Feature.Pallets, -1, -1, null).Status);
            // Compatible przechodzi dalej, do walidacji danych.
            Assert.AreEqual(Outcome.InvalidData, Find(Both, -1, -1, null).Status);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromInfeasible()
        {
            var ok = Ramp("A", 0, 100);
            Assert.AreEqual(Outcome.InvalidData, Find(Both, -1, 10, new[] { ok }).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Both, 0, 0, new[] { ok }).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Both, 0, -5, new[] { ok }).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Both, 0, 10, null).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Find(Both, 0, 10, new[] { new Ramp("C", 0, 100, null) }).Status);
            foreach (var bad in new[]
            {
                Ramp(" ", 0, 100),
                Ramp("A", 0, 100), // duplikat ID obok ok
                Ramp("B", -1, 100),
                Ramp("B", 100, 100),
                Ramp("B", 200, 100),
                Ramp("B", 0, 100, new Blockade("X", 10, 10)),
                Ramp("B", 0, 100, new Blockade("X", -1, 10)),
                Ramp("B", 0, 100, new Blockade(" ", 5, 10)),
                Ramp("B", 0, 100, new Blockade("X", 5, 10), new Blockade("X", 20, 30)),
            })
                Assert.AreEqual(Outcome.InvalidData, Find(Both, 0, 10, new[] { ok, bad }).Status);

            var blocked = Find(Both, 0, 50, new[] { Ramp("A", 0, 60, new Blockade("B", 0, 60)) });
            Assert.AreEqual(Outcome.NoSlot, blocked.Status);
            Assert.IsFalse(blocked.Slot.HasValue);
            Assert.AreEqual(Outcome.NoSlot, Find(Both, 0, 101, new[] { Ramp("A", 0, 100) }).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Both, 0, 10, Array.Empty<Ramp>()).Status);
        }

        [Test]
        public void OverflowOfSlotEndIsInfeasibleNotInvalid()
        {
            var ramp = Ramp("A", 0, long.MaxValue);
            var overflow = Find(Both, long.MaxValue - 1, 2, new[] { ramp });
            Assert.AreEqual(Outcome.NoSlot, overflow.Status);
            Assert.IsFalse(overflow.Slot.HasValue);
            var edge = Find(Both, long.MaxValue - 1, 1, new[] { ramp });
            Assert.AreEqual(Outcome.Found, edge.Status);
            Assert.AreEqual(long.MaxValue - 1L, edge.Slot.Value.Start);
            Assert.AreEqual(long.MaxValue, edge.Slot.Value.End);
        }

        [Test]
        public void RepeatableAndDoesNotMutateInput()
        {
            var blocks = new[]
            {
                new Blockade("B2", 420, 470),
                new Blockade("B1", 400, 430),
            };
            var ramps = new[] { Ramp("R1", 360, 720, blocks), Ramp("R2", 300, 500) };
            var first = Find(Both, 390, 40, ramps);
            var second = Find(Both, 390, 40, ramps);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Slot, second.Slot);
            Assert.AreEqual("B2", blocks[0].Id);
            Assert.AreEqual(420L, blocks[0].Start);
            Assert.AreEqual(470L, blocks[0].End);
            Assert.AreEqual("B1", blocks[1].Id);
            Assert.AreEqual("R1", ramps[0].Id);
            Assert.AreEqual(360L, ramps[0].Hours.Open);
            Assert.AreEqual(720L, ramps[0].Hours.Close);
        }
    }
}
