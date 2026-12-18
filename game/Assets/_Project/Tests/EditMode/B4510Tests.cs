using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraRest;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orchestra schedule in simulation minutes.
    public class B4510Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarlierCaseFinishesLastAcrossMidnight()
        {
            var events = new[] {
                new Unload("Z", "early", 1430, 40),
                new Unload("A", "other", 1440, 0),
                new Unload("Z", "late", 1450, 5)
            };
            var before = (Unload[])events.Clone();
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 1460, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Plan.Count);
            Assert.AreEqual("Z", result.Plan[0].SectionId);
            Assert.AreEqual("early", result.Plan[0].LastCaseId);
            Assert.AreEqual(1470, result.Plan[0].ReadyMinute);
            Assert.AreEqual(10, result.Plan[0].LateMinutes);
            Assert.AreEqual("A", result.Plan[1].SectionId);
            Assert.AreEqual("other", result.Plan[1].LastCaseId);
            Assert.AreEqual(1440, result.Plan[1].ReadyMinute);
            Assert.AreEqual(0, result.Plan[1].LateMinutes);
            CollectionAssert.AreEqual(before, events);
        }

        [TestCase("a", "Z")]
        [TestCase("Z", "a")]
        public void TieAtRehearsalUsesOrdinalId(string first, string second)
        {
            var section = Evaluate(Pallets, 5, new[] {
                new Unload("S", first, 0, 5), new Unload("S", second, 5, 0)
            }).Plan[0];
            Assert.AreEqual("Z", section.LastCaseId);
            Assert.AreEqual(0, section.LateMinutes);
        }

        [Test]
        public void LaterMaximumCanReachMinuteLimit()
        {
            var section = Evaluate(Pallets, 0, new[] {
                new Unload("S", "a", 0, 0), new Unload("S", "b", 1, int.MaxValue - 1)
            }).Plan[0];
            Assert.AreEqual("b", section.LastCaseId);
            Assert.AreEqual(int.MaxValue, section.LateMinutes);
        }

        [Test]
        public void BlockedTripsSkipScenario()
        {
            var unknown = Evaluate(null, -1, null);
            var blocked = Evaluate(CargoFit.Feature.None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsMalformedScenario()
        {
            var one = new Unload("S", "x", 0, 0);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 0, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, Array.Empty<Unload>()));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, new[] { one, new Unload("T", "x", 1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, -1, new[] { one }));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, 0, new[] { new Unload("S", "x", int.MaxValue, 1) }));
        }

        [TestCase("", "x")]
        [TestCase("S", " ")]
        [TestCase(null, "x")]
        public void RejectsMissingId(string section, string id)
        {
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, new[] { new Unload(section, id, 0, 0) }));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        public void RejectsNegativeMinutes(int minute, int rest)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 0, new[] { new Unload("S", "x", minute, rest) }));
        }
    }
}
