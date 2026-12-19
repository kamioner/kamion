using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoCircuit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional module layouts.
    public class B8510Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RingIsAccepted()
        {
            var (status, report) = Check(Pallets | CargoFit.Feature.LooseBulk,
                new[] { "C", "B", "A" }, new[] { ("A", "B"), ("C", "B"), ("A", "C") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.IsTrue(report.IsSingleCircuit);
            Assert.AreEqual(new[] { "A", "B", "C" }, report.Components[0]);
            Assert.AreEqual(0, report.NonDegreeTwoIds.Count);
        }

        [Test]
        public void TwoRingsHaveCorrectDegreesButFailConnectivity()
        {
            var report = Check(Pallets, new[] { "F", "A", "E", "B", "D", "C" },
                new[] { ("D", "E"), ("E", "F"), ("F", "D"),
                        ("A", "B"), ("B", "C"), ("C", "A") }).Result;
            Assert.IsFalse(report.IsSingleCircuit);
            Assert.AreEqual(0, report.NonDegreeTwoIds.Count);
            Assert.AreEqual(2, report.Components.Count);
            Assert.AreEqual(new[] { "A", "B", "C" }, report.Components[0]);
            Assert.AreEqual(new[] { "D", "E", "F" }, report.Components[1]);
        }

        [Test]
        public void ConnectedBranchFails()
        {
            var report = Check(Pallets, new[] { "A", "B", "C", "D" },
                new[] { ("A", "B"), ("B", "C"), ("C", "A"), ("D", "B") }).Result;
            Assert.IsFalse(report.IsSingleCircuit);
            Assert.AreEqual(1, report.Components.Count);
            Assert.AreEqual(new[] { "B", "D" }, report.NonDegreeTwoIds);
        }

        [Test]
        public void StableOrdinalOrderIncludesIsolatedModules()
        {
            var ids = new[] { "a", "Z", "B", "A" };
            var edges = new[] { ("a", "B"), ("Z", "B") };
            var first = Check(Pallets, ids, edges).Result;
            var again = Check(Pallets, ids, edges).Result;
            var reversed = Check(Pallets, new[] { "A", "B", "Z", "a" },
                new[] { ("B", "Z"), ("B", "a") }).Result;
            Assert.AreEqual(new[] { "A" }, first.Components[0]);
            Assert.AreEqual(new[] { "B", "Z", "a" }, first.Components[1]);
            Assert.AreEqual(new[] { "A", "Z", "a" }, first.NonDegreeTwoIds);
            Assert.AreEqual(first.Components, again.Components);
            Assert.AreEqual(first.Components, reversed.Components);
            Assert.AreEqual(first.NonDegreeTwoIds, reversed.NonDegreeTwoIds);
            Assert.AreEqual(new[] { "a", "Z", "B", "A" }, ids);
            Assert.AreEqual(new[] { ("a", "B"), ("Z", "B") }, edges);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, null, null);
            var unsupported = Check((CargoFit.Feature)8, null, null);
            var incompatible = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void InvalidDefinitionsAreRejected()
        {
            var ids = new[] { "A", "B" };
            var empty = Array.Empty<(string, string)>();
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, ids, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Array.Empty<string>(), empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { "A", "A" }, empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { ("A", "C") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { ("B", "B") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { ("A", "B"), ("A", "B") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { ("A", "B"), ("B", "A") }));
        }
    }
}
