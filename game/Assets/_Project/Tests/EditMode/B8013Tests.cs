using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrienteerSeals;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs and seal numbers.
    public class B8013Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchingSealsClearAllCrates()
        {
            var result = Inspect(Pallets | CargoFit.Feature.Refrigeration,
                new[] { ("A", "01", "01"), ("a", "1", "1") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(0, result.Checks.Count);
        }

        [Test]
        public void ReuseIncludesFirstReadingAndCombinesReasons()
        {
            var rows = new[] { ("z", "01", "01"), ("b", "02", "01"), ("A", "03", "01"),
                ("d", "04", "4"), ("c", "05", "05") };
            var original = rows.Clone();
            var checks = Inspect(Pallets, rows).Checks;
            Assert.AreEqual(4, checks.Count);
            Assert.AreEqual(("A", Reason.Changed | Reason.Reused), checks[0]);
            Assert.AreEqual(("b", Reason.Changed | Reason.Reused), checks[1]);
            Assert.AreEqual(("d", Reason.Changed), checks[2]);
            Assert.AreEqual(("z", Reason.Reused), checks[3]);
            Assert.AreEqual(checks, Inspect(Pallets, rows).Checks);
            Assert.AreEqual(original, rows);
        }

        [Test]
        public void EmptyReadingsNeverFormGroups()
        {
            var checks = Inspect(Pallets, new[] { ("a", "1", ""), ("b", "2", ""),
                ("c", "3", " "), ("d", "4", (string)null) }).Checks;
            Assert.AreEqual(4, checks.Count);
            foreach (var check in checks) Assert.AreEqual(Reason.Missing, check.Reasons);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128,
                         CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var result = Inspect(feature, null);
                Assert.AreEqual(feature == null || feature == (CargoFit.Feature)128
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, result.Fit);
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.IsNull(result.Checks);
            }
        }

        [Test]
        public void RejectsMalformedOrRepeatedDefinitions()
        {
            Assert.AreEqual(Outcome.InvalidData, Inspect(Pallets, null).Status);
            foreach (var bad in new[] { (" ", "2", "2"), ("B", "", "2"), ("A", "2", "2"),
                         ("B", "1", "2"), (null, "2", "2"), ("B", null, "2") })
            {
                var result = Inspect(Pallets, new[] { ("A", "1", "X"), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Checks);
            }
        }

        [Test]
        public void EmptyManifestCannotBeInspected()
        {
            var result = Inspect(Pallets, System.Array.Empty<(string, string, string)>());
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Checks);
        }
    }
}
