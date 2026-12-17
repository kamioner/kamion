using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CrateGradeGate;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1903Tests
    {
        [Test]
        public void ChecksDeclarationBeforeReadingScenario()
        {
            var unknown = Check(null, null, null, null);
            var incompatible = Check(F.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsEmpty(unknown.Items);
            Assert.IsEmpty(incompatible.Items);
        }

        [Test]
        public void AppliesPriorityAndReportsAllDefectsInOrdinalOrder()
        {
            var crates = new[] {
                ("e", "t", Array.Empty<string>()), ("d", "T", Array.Empty<string>()),
                ("c", "T", new[]{"r"}), ("b", "T", new[]{"x","r"}),
                ("a", "T", new[]{"x","r","n"})
            };
            var tables = new[]{("P", "T", new[]{("r", Grade.Repair), ("n", Grade.Reject)})};
            var result = Check(F.Pallets, "P", crates, tables);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            CollectionAssert.AreEqual(new[]{"a","b","c","d","e"}, result.Items.Select(i => i.Id));
            CollectionAssert.AreEqual(new[]{Grade.Reject, Grade.Unknown, Grade.Repair,
                Grade.Accept, Grade.Unknown}, result.Items.Select(i => i.Decision));
            CollectionAssert.AreEqual(new[]{("n", Grade.Reject), ("r", Grade.Repair),
                ("x", Grade.Unknown)}, result.Items[0].Details);
            Assert.AreEqual(Basis.NoDefects, result.Items[3].Reason);
            Assert.AreEqual(Basis.MissingTable, result.Items[4].Reason);
            Assert.IsTrue(Check(F.Pallets, "p", crates, tables).Items.All(i => i.Reason == Basis.MissingTable));
            Assert.AreEqual("e", crates[0].Item1);
            Assert.AreEqual("x", crates[4].Item3[0]);
        }

        [Test]
        public void RejectsAmbiguousOrMalformedInputs()
        {
            var crate = ("a", "T", new[]{"r"});
            var table = ("P", "T", new[]{("r", Grade.Repair)});
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, "P", new[]{crate, crate}, new[]{table}));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, "P", new[]{crate}, new[]{table, table}));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, "P", new[]{crate},
                new[]{("P", "T", new[]{("r", (Grade)int.MaxValue)})}));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, "P",
                new[]{("a", "T", new[]{" "})}, new[]{table}));
        }
    }
}
