using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveScanGap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate and checkpoint IDs.
    public class B8313Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static (string, IReadOnlyList<string>) Plan(string id, params string[] points)
            => (id, points);

        static void Check(Gap gap, string id, int prefix, string expected, string actual)
        {
            Assert.AreEqual(id, gap.CrateId);
            Assert.AreEqual(prefix, gap.PrefixLength);
            Assert.AreEqual(expected, gap.Expected);
            Assert.AreEqual(actual, gap.Actual);
        }

        [Test]
        public void InterleavedReturnToBaseIsRepeatableAndOrdinal()
        {
            var route = new[] { "base", "branch", "base" };
            var plans = new[] { Plan("a", route), Plan("Z", "branch", "base") };
            var scans = new[] { ("a", "base"), ("Z", "branch"), ("a", "branch"), ("a", "base") };
            var original = scans.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Compare(Pallets | CargoFit.Feature.LooseBulk, plans, scans);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual(2, result.Gaps.Count);
                Check(result.Gaps[0], "Z", 1, "base", null);
                Check(result.Gaps[1], "a", 3, null, null);
            }
            Assert.AreEqual(original, scans);
            Assert.AreEqual("a", plans[0].Item1);
            Assert.AreEqual(new[] { "base", "branch", "base" }, route);
        }

        [Test]
        public void FirstExtraScanSurvivesLaterEvents()
        {
            var scans = new[] { ("A", "B"), ("A", "B"), ("A", "C") };
            Check(Compare(Pallets, new[] { Plan("A", "B") }, scans).Gaps[0], "A", 1, null, "B");
        }

        [Test]
        public void LaterMatchCannotRepairFirstMismatch()
        {
            var scans = new[] { ("A", "B"), ("A", "c"), ("A", "C") };
            Check(Compare(Pallets, new[] { Plan("A", "B", "C") }, scans).Gaps[0], "A", 1, "C", "c");
        }

        [Test]
        public void EmptyLogAndEmptyRoute()
        {
            var gaps = Compare(Pallets, new[] { Plan("A"), Plan("B", "C") },
                Array.Empty<(string, string)>()).Gaps;
            Check(gaps[0], "A", 0, null, null);
            Check(gaps[1], "B", 0, "C", null);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Compare(feature, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Gaps);
            }
        }

        [Test]
        public void RejectsInvalidDefinitionsAndScansEvenAfterMismatch()
        {
            var plans = new[] { Plan("A", "B") };
            var empty = Array.Empty<(string, string)>();
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, plans, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { plans[0], plans[0] }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { Plan(" ") }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { Plan("A", null) }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { Plan("A", "B", " C") }, empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, plans, new[] { ("a", "B") }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, plans, new[] { ("A", "X"), ("A", "") }));
        }
    }
}
