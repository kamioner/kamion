using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FossilTourLoans;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and simulation minutes.
    public class B6101Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Stay[] Visit => new[] { new Stay("Z", "Hall", 10, 30) };

        private static Consent Permit(string id, long from, long until, string host = "Hall")
            => new Consent(id, "Z", host, from, until);

        [Test]
        public void TouchingNestedAndOverlappingPeriodsCrossMidnight()
        {
            var stays = new[] { new Stay("Z", "Hall", 1430, 1460) };
            var grants = new[] { Permit("d", 1440, 1455), Permit("a", 1400, 1440),
                Permit("b", 1400, 1431), Permit("c", 1450, 1470) };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, stays, grants);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Results[0].Covered);
            Assert.IsNull(result.Results[0].FirstGap);
        }

        [Test]
        public void OnlyMatchingHallCanCloseFirstGap()
        {
            var grants = new[] { Permit("a", 10, 15), Permit("b", 15, 16, "hall"),
                Permit("c", 16, 20), Permit("d", 25, 30) };
            Assert.AreEqual((15L, 16L), Check(Pallets, Visit, grants).Results[0].FirstGap);
            grants[1] = Permit("b", 15, 16);
            Assert.AreEqual((20L, 25L), Check(Pallets, Visit, grants).Results[0].FirstGap);
        }

        [TestCase(0, 10, 10, 30)]
        [TestCase(30, 40, 10, 30)]
        [TestCase(35, 40, 10, 30)]
        [TestCase(11, 30, 10, 11)]
        [TestCase(10, 29, 29, 30)]
        public void ClipsGapToStay(long from, long until, long start, long end)
        {
            var row = Check(Pallets, Visit, new[] { Permit("a", from, until) }).Results[0];
            Assert.IsFalse(row.Covered);
            Assert.AreEqual((start, end), row.FirstGap);
        }

        [Test]
        public void EmptyPermitsLeaveEntireStayUncovered()
        {
            Assert.AreEqual((10L, 30L), Check(Pallets, Visit, Array.Empty<Consent>()).Results[0].FirstGap);
        }

        [Test]
        public void PreservesOrderAndSeparatesSpecimensOnRepeat()
        {
            var stays = new[] { Visit[0], new Stay("A", "Hall", 10, 30) };
            var grants = new[] { Permit("z", 20, 30), Permit("a", 10, 20) };
            for (int i = 0; i < 2; i++)
            {
                var rows = Check(Pallets, stays, grants).Results;
                Assert.AreEqual(2, rows.Count);
                Assert.AreEqual("Z", rows[0].SpecimenId);
                Assert.IsTrue(rows[0].Covered);
                Assert.AreEqual("A", rows[1].SpecimenId);
                Assert.AreEqual((10L, 30L), rows[1].FirstGap);
                Assert.AreEqual("z", grants[0].Id);
                Assert.AreEqual("Z", stays[0].SpecimenId);
            }
        }

        [Test]
        public void HandlesMaximumMinuteWithoutOverflow()
        {
            var stays = new[] { new Stay("Z", "Hall", 0, long.MaxValue) };
            var grants = new[] { Permit("b", long.MaxValue - 1, long.MaxValue),
                Permit("a", 0, long.MaxValue - 1) };
            Assert.IsTrue(Check(Pallets, stays, grants).Results[0].Covered);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = Check(declared, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Results);
            }
            var incompatible = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Results);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var empty = Array.Empty<Consent>();
            var grant = Permit("a", 10, 30);
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Visit, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Array.Empty<Stay>(), empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { Visit[0], Visit[0] }, empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Visit, new[] { grant, grant }));
            foreach (var bad in new[] { Permit(null, 1, 2), Permit("a", 1, 2, " "),
                new Consent("a", "", "Hall", 1, 2), new Consent("a", "z", "Hall", 1, 2) })
                Assert.Throws<ArgumentException>(() => Check(Pallets, Visit, new[] { bad }));
            foreach (var bad in new[] { new Stay(null, "Hall", 1, 2), new Stay("Z", " ", 1, 2) })
                Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { bad }, empty));
        }

        [TestCase(-1, 1)]
        [TestCase(10, 10)]
        [TestCase(20, 10)]
        [TestCase(1, long.MinValue)]
        public void RejectsInvalidIntervals(long from, long until)
        {
            var stays = new[] { new Stay("Z", "Hall", from, until) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, stays, Array.Empty<Consent>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Visit, new[] { Permit("a", from, until) }));
        }
    }
}
