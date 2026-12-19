using NUnit.Framework;
using Game.Gameplay;
using Rack = Game.Gameplay.CragPanelRack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional contract dimensions in mm.
    public class B9204Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void NarrowestFitAndRepeatability()
        {
            var panels = new[] { ("a", 10), ("Z", 10), ("T", 20) };
            var slots = new[] { ("wide", 40), ("a", 14), ("Z", 14), ("fit", 24) };
            for (int i = 0; i < 2; i++)
            {
                var r = Rack.Plan(Pallets, panels, slots, 2);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Verdict);
                Assert.AreEqual(Rack.Outcome.Complete, r.Status);
                Assert.AreEqual("fit", r.SlotByPanel["T"]);
                Assert.AreEqual("Z", r.SlotByPanel["Z"]);
                Assert.AreEqual("a", r.SlotByPanel["a"]);
                Assert.AreEqual(0, r.Missing.Count);
                Assert.AreEqual(("a", 10), panels[0]);
                Assert.AreEqual(("wide", 40), slots[0]);
            }
        }

        [Test]
        public void SecondGuardExcludesPanelButLeavesSlotForThinnerOne()
        {
            var panels = new[] { ("thin", 19), ("thick", 20) };
            var slots = new[] { ("S", 23) };
            var bare = Rack.Plan(Pallets, panels, slots, 0);
            Assert.AreEqual("S", bare.SlotByPanel["thick"]);
            Assert.AreEqual("thin", bare.Missing[0]);
            var r = Rack.Plan(Pallets, panels, slots, 2);
            Assert.AreEqual(Rack.Outcome.Shortage, r.Status);
            Assert.AreEqual("S", r.SlotByPanel["thin"]);
            Assert.AreEqual(1, r.SlotByPanel.Count);
            Assert.AreEqual(1, r.Missing.Count);
            Assert.AreEqual("thick", r.Missing[0]);
        }

        [Test]
        public void LargeDimensionsCannotWrap()
        {
            var r = Rack.Plan(Pallets, new[] { ("P", int.MaxValue) },
                new[] { ("S", int.MaxValue) }, int.MaxValue);
            Assert.AreEqual(Rack.Outcome.Shortage, r.Status);
            Assert.AreEqual(0, r.SlotByPanel.Count);
            Assert.AreEqual("P", r.Missing[0]);
        }

        [Test]
        public void InvalidDefinitionsHaveNoPlan()
        {
            var valid = new[] { ("A", 10) };
            var duplicate = new[] { ("A", 10), ("A", 11) };
            foreach (var r in new[] {
                Rack.Plan(Pallets, null, valid, 0),
                Rack.Plan(Pallets, valid, null, 0),
                Rack.Plan(Pallets, valid, valid, -1),
                Rack.Plan(Pallets, duplicate, valid, 0),
                Rack.Plan(Pallets, valid, duplicate, 0),
                Rack.Plan(Pallets, new[] { (" ", 1) }, valid, 0),
                Rack.Plan(Pallets, valid, new[] { ((string)null, 1) }, 0),
                Rack.Plan(Pallets, new[] { ("P", 0) }, valid, 0),
                Rack.Plan(Pallets, valid, new[] { ("S", -1) }, 0) })
            {
                Assert.AreEqual(Rack.Outcome.InvalidData, r.Status);
                Assert.IsNull(r.SlotByPanel);
                Assert.IsNull(r.Missing);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Rack.Plan(null, null, null, -1);
            var incompatible = Rack.Plan(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            foreach (var r in new[] { unknown, incompatible })
            {
                Assert.AreEqual(Rack.Outcome.Blocked, r.Status);
                Assert.IsNull(r.SlotByPanel);
                Assert.IsNull(r.Missing);
            }
        }
    }
}
