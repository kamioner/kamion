using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandSectionReady;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fixture IDs and simulation minutes.
    public class B5610Tests
    {
        const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [Test]
        public void FirstScansDetermineReleaseAcrossMidnight()
        {
            var pallets = new[] { "Q", "P" };
            var sections = new[] {
                new Section("a", pallets), new Section("Z", new[] { "Q" }),
                new Section("z", new[] { "P" }), new Section("B", new[] { "R", "P", "A" })
            };
            var scans = new[] { new Scan("P", 1439), new Scan("Q", 1440), new Scan("P", 1500) };
            var before = (Scan[])scans.Clone();
            var result = Evaluate(Load | CargoFit.Feature.Refrigeration, sections, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("z", 1439L), ("Z", 1440L), ("a", 1440L) }, result.Output.Ready);
            Assert.AreEqual(1, result.Output.Pending.Count);
            Assert.AreEqual("B", result.Output.Pending[0].Id);
            Assert.AreEqual(new[] { "R", "A" }, result.Output.Pending[0].Missing);

            var again = Evaluate(Load | CargoFit.Feature.Refrigeration, sections, scans).Output;
            Assert.AreEqual(result.Output.Ready, again.Ready);
            Assert.AreEqual(result.Output.Pending[0].Missing, again.Pending[0].Missing);
            Assert.AreEqual(before, scans);
            Assert.AreEqual("a", sections[0].Id);
            Assert.AreEqual(new[] { "Q", "P" }, pallets);
        }

        [Test]
        public void MinuteBoundsAndSimultaneousScans()
        {
            var sections = new[] { new Section("A", new[] { "p", "q" }), new Section("B", new[] { "P" }) };
            var scans = new[] { new Scan("P", 0), new Scan("p", long.MaxValue), new Scan("q", long.MaxValue) };
            Assert.AreEqual(new[] { ("B", 0L), ("A", long.MaxValue) }, Evaluate(Load, sections, scans).Output.Ready);
        }

        [Test]
        public void NoScansLeavesAllSectionsPending()
        {
            var sections = new[] { new Section("a", new[] { "p" }), new Section("Z", new[] { "q" }) };
            var output = Evaluate(Load, sections, Array.Empty<Scan>()).Output;
            Assert.IsEmpty(output.Ready);
            Assert.AreEqual(2, output.Pending.Count);
            Assert.AreEqual("Z", output.Pending[0].Id);
            Assert.AreEqual(new[] { "q" }, output.Pending[0].Missing);
            Assert.AreEqual(new[] { "p" }, output.Pending[1].Missing);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void CargoGateRunsBeforeValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Evaluate(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Output);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var scans = Array.Empty<Scan>();
            var valid = new Section("S", new[] { "P" });
            Assert.Throws<ArgumentNullException>(() => Evaluate(Load, null, scans));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Load, new[] { valid }, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Load, new[] { valid, valid }, scans));
            foreach (var invalid in new[] {
                new Section(null, new[] { "P" }), new Section(" ", new[] { "P" }),
                new Section("S", null), new Section("S", Array.Empty<string>()),
                new Section("S", new[] { "P", "P" }), new Section("S", new[] { " " }),
                new Section("S", new string[] { null })
            })
                Assert.Throws<ArgumentException>(() => Evaluate(Load, new[] { invalid }, scans));
        }

        [Test]
        public void ValidatesEveryScanIncludingRepeats()
        {
            var sections = new[] { new Section("S", new[] { "P" }) };
            foreach (var invalid in new[] { new Scan(null, 0), new Scan(" ", 0), new Scan("P", -1) })
                Assert.Throws<ArgumentException>(() => Evaluate(Load, sections, new[] { invalid }));
            Assert.Throws<ArgumentException>(() => Evaluate(Load, sections, new[] { new Scan("P", 2), new Scan("P", 1) }));
        }
    }
}
