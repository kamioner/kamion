using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReamWrap;
using static Game.Gameplay.ReamWrap.Condition;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests and chronological readings.
    public class B6407Tests
    {
        private static readonly (string, string)[] Manifest =
            { ("b", "z"), ("a", "Z"), ("B", "z"), ("A", "Z") };
        private static readonly (string, Condition)[] Empty = Array.Empty<(string, Condition)>();

        [Test]
        public void CountsOncePerReamAndKeepsFirstDefect()
        {
            var readings = new[] { ("a", Clear), ("b", Damp), ("a", Torn), ("b", Torn),
                ("a", Damp), ("a", Clear), ("b", Damp), ("B", Clear) };
            var (status, report) = Inspect(Pallets | Refrigeration, Manifest, readings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.AreEqual((1, 1), report.ByLot["Z"]);
            Assert.AreEqual((1, 1), report.ByLot["z"]);
            Assert.AreEqual(Torn, report.FirstDefect["a"]);
            Assert.AreEqual(Damp, report.FirstDefect["b"]);
            Assert.AreEqual(Clear, report.FirstDefect["B"]);
            Assert.AreEqual(Clear, report.FirstDefect["A"]);
        }

        [Test]
        public void EmptyAndUnread()
        {
            var before = Inspect(Pallets, Manifest, Empty).Result;
            Assert.AreEqual((2, 0), before.ByLot["Z"]);
            Assert.AreEqual((2, 0), before.ByLot["z"]);
            var empty = Inspect(Pallets, Array.Empty<(string, string)>(), Empty).Result;
            Assert.AreEqual(0, empty.ByLot.Count);
            Assert.AreEqual(0, empty.FirstDefect.Count);
        }

        [Test]
        public void RepeatableOrdinalAndLeavesInputsUnchanged()
        {
            var rows = Manifest.ToArray();
            var events = new[] { ("b", Torn), ("B", Damp), ("b", Clear) };
            var snapshot = events.ToArray();
            var first = Inspect(Pallets, rows, events).Result;
            var second = Inspect(Pallets, rows, events).Result;
            Assert.IsTrue(rows.SequenceEqual(Manifest));
            Assert.IsTrue(events.SequenceEqual(snapshot));
            Assert.IsTrue(first.ByLot.Keys.SequenceEqual(new[] { "Z", "z" }));
            Assert.IsTrue(first.FirstDefect.Keys.SequenceEqual(new[] { "A", "B", "a", "b" }));
            Assert.AreEqual((0, 2), first.ByLot["z"]);
            Assert.IsTrue(first.ByLot.SequenceEqual(second.ByLot));
            Assert.IsTrue(first.FirstDefect.SequenceEqual(second.FirstDefect));
        }

        [Test]
        public void CargoGatePrecedesInspection()
        {
            var missing = Inspect(null, null, null);
            var unknown = Inspect((CargoFit.Feature)9, Manifest, Empty);
            var blocked = Inspect(LooseBulk, Manifest, Empty);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void InvalidManifest()
        {
            Assert.Throws<ArgumentNullException>(() => Inspect(Pallets, null, Empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { (" ", "Z") }, Empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { ("a", "") }, Empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { ("a", "Z"), ("a", "z") }, Empty));
        }

        [Test]
        public void InvalidReadingsEvenAfterDefect()
        {
            Assert.Throws<ArgumentNullException>(() => Inspect(Pallets, Manifest, null));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Manifest, new[] { (" ", Torn) }));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Manifest, new[] { ("a", Torn), ("x", Clear) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Inspect(Pallets, Manifest, new[] { ("a", Damp), ("a", (Condition)99) }));
        }
    }
}
