using System;
using Game.Gameplay;
using NUnit.Framework;
using Scan = Game.Gameplay.GlazingRackReceipt.Scan;
using Condition = Game.Gameplay.GlazingRackReceipt.Condition;
using Status = Game.Gameplay.GlazingRackReceipt.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Lomza pane IDs, conditions and simulation minutes.
    public sealed class B9011Tests
    {
        private static readonly string[] TypicalManifest = { "LOM-04", "LOM-02", "LOM-01", "LOM-03" };

        private static Scan[] TypicalScans() => new[]
        {
            new Scan("LOM-02", Condition.Intact, 40),
            new Scan("OBC-9", Condition.Damaged, 41),
            new Scan("LOM-01", Condition.Damaged, 42),
            new Scan("LOM-02", Condition.Intact, 42),
            new Scan("LOM-03", Condition.Intact, 50)
        };

        private static void AssertSettled(GlazingRackReceipt.Result result,
            string[] accepted, string[] damaged, string[] missing, string[] foreign)
        {
            Assert.AreEqual(Status.Settled, result.State);
            CollectionAssert.AreEqual(accepted, result.Accepted);
            CollectionAssert.AreEqual(damaged, result.Damaged);
            CollectionAssert.AreEqual(missing, result.Missing);
            CollectionAssert.AreEqual(foreign, result.Foreign);
            Assert.AreEqual(0, result.Conflicts.Count);
        }

        private static void AssertEmpty(GlazingRackReceipt.Result result, Status status)
        {
            Assert.AreEqual(status, result.State);
            Assert.AreEqual(0, result.Accepted.Count);
            Assert.AreEqual(0, result.Damaged.Count);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(0, result.Foreign.Count);
            if (status != Status.NoSolution)
                Assert.AreEqual(0, result.Conflicts.Count);
        }

        [Test]
        public void TypicalReceiptSeparatesAcceptedDamagedMissingAndForeign()
        {
            var result = GlazingRackReceipt.Evaluate(TypicalManifest, TypicalScans());
            AssertSettled(result,
                new[] { "LOM-02", "LOM-03" },
                new[] { "LOM-01" },
                new[] { "LOM-04" },
                new[] { "OBC-9" });
        }

        [Test]
        public void IdenticalScanRepeatIsSkippedAndDoesNotDuplicate()
        {
            var scans = new[]
            {
                new Scan("LOM-02", Condition.Intact, 40),
                new Scan("LOM-02", Condition.Intact, 40),
                new Scan("LOM-02", Condition.Intact, 55)
            };
            var result = GlazingRackReceipt.Evaluate(new[] { "LOM-02", "LOM-04" }, scans);
            AssertSettled(result, new[] { "LOM-02" }, Array.Empty<string>(),
                new[] { "LOM-04" }, Array.Empty<string>());
        }

        [Test]
        public void ContradictoryAssessmentsInvalidateTheReceipt()
        {
            var scans = TypicalScans();
            var contradicted = new Scan[scans.Length + 1];
            Array.Copy(scans, contradicted, scans.Length);
            contradicted[scans.Length] = new Scan("LOM-01", Condition.Intact, 55);

            var result = GlazingRackReceipt.Evaluate(TypicalManifest, contradicted);
            AssertEmpty(result, Status.NoSolution);
            CollectionAssert.AreEqual(new[] { "LOM-01" }, result.Conflicts);

            var foreignClash = GlazingRackReceipt.Evaluate(TypicalManifest, new[]
            {
                new Scan("OBC-9", Condition.Damaged, 10),
                new Scan("LOM-02", Condition.Intact, 11),
                new Scan("OBC-9", Condition.Intact, 12)
            });
            AssertEmpty(foreignClash, Status.NoSolution);
            CollectionAssert.AreEqual(new[] { "OBC-9" }, foreignClash.Conflicts);
        }

        [Test]
        public void EmptyManifestOrScansStaySettledWithoutContradiction()
        {
            AssertSettled(GlazingRackReceipt.Evaluate(Array.Empty<string>(), Array.Empty<Scan>()),
                Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            AssertSettled(GlazingRackReceipt.Evaluate(TypicalManifest, Array.Empty<Scan>()),
                Array.Empty<string>(), Array.Empty<string>(),
                new[] { "LOM-01", "LOM-02", "LOM-03", "LOM-04" }, Array.Empty<string>());
            AssertSettled(GlazingRackReceipt.Evaluate(Array.Empty<string>(),
                    new[] { new Scan("OBC-9", Condition.Intact, 0) }),
                Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), new[] { "OBC-9" });
        }

        [Test]
        public void InvalidInputNeverReturnsPartialLists()
        {
            var manifest = TypicalManifest;
            var scans = TypicalScans();
            AssertEmpty(GlazingRackReceipt.Evaluate(null, scans), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(manifest, null), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(new[] { "LOM-01", "LOM-01" }, scans), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(new[] { " " }, scans), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(new[] { " LOM-01" }, scans), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(manifest,
                new[] { new Scan("LOM-01", Condition.Intact, -1) }), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(manifest,
                new[] { new Scan("LOM-01", (Condition)0, 1) }), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(manifest,
                new[] { new Scan("LOM-01", Condition.Intact, 8), new Scan("LOM-02", Condition.Intact, 7) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(manifest,
                new[] { new Scan(" ", Condition.Intact, 1) }), Status.InvalidInput);
            AssertEmpty(GlazingRackReceipt.Evaluate(manifest,
                new[] { new Scan("LOM-01 ", Condition.Damaged, 1) }), Status.InvalidInput);
        }

        [Test]
        public void RepeatKeepsEventOrderAndLeavesInputsUnchanged()
        {
            var manifest = (string[])TypicalManifest.Clone();
            var scans = TypicalScans();
            var manifestCopy = (string[])manifest.Clone();
            var scanCopy = (Scan[])scans.Clone();
            var first = GlazingRackReceipt.Evaluate(manifest, scans);
            var second = GlazingRackReceipt.Evaluate(manifest, scans);
            AssertSettled(first,
                new[] { "LOM-02", "LOM-03" },
                new[] { "LOM-01" },
                new[] { "LOM-04" },
                new[] { "OBC-9" });
            AssertSettled(second,
                new[] { "LOM-02", "LOM-03" },
                new[] { "LOM-01" },
                new[] { "LOM-04" },
                new[] { "OBC-9" });
            CollectionAssert.AreEqual(manifestCopy, manifest);
            CollectionAssert.AreEqual(scanCopy, scans);
            Assert.AreEqual("LOM-04", manifest[0]);
            Assert.AreEqual("LOM-02", scans[0].PaneId);
            Assert.AreEqual(40L, scans[0].Minute);
        }

        [Test]
        public void MaximumMinuteAndOrdinalMissingStayExact()
        {
            var result = GlazingRackReceipt.Evaluate(
                new[] { "z", "A" },
                new[] { new Scan("z", Condition.Damaged, long.MaxValue) });
            AssertSettled(result, Array.Empty<string>(), new[] { "z" }, new[] { "A" }, Array.Empty<string>());
        }
    }
}
