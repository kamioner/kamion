using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfOpening;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and continuous simulation minutes.
    public class B7809Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SharedPackageSetsLatestArrivalForBothTracks()
        {
            var tracks = new[] {
                new Track("b", 7, new[] { "shared" }),
                new Track("A", 6, new[] { "shared", "panel" })
            };
            var scans = new[] {
                new Arrival("panel", 1400), new Arrival("shared", 1439), new Arrival("other", 1500)
            };
            var result = Evaluate(Pallets | CargoFit.Feature.LooseBulk, 1445, tracks, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Results.Count);
            var first = result.Results[0];
            var second = result.Results[1];
            Assert.AreEqual("A", first.TrackId);
            Assert.AreEqual(1439L, first.LatestArrivalMinute);
            Assert.AreEqual(1445L, first.ReadyMinute);
            Assert.IsTrue(first.OnTime);
            Assert.IsEmpty(first.MissingIds);
            Assert.AreEqual("b", second.TrackId);
            Assert.AreEqual(1439L, second.LatestArrivalMinute);
            Assert.AreEqual(1446L, second.ReadyMinute);
            Assert.IsFalse(second.OnTime);
            Assert.IsEmpty(second.MissingIds);
        }

        [Test]
        public void MissingScansDoNotBlockCompleteTrack()
        {
            var tracks = new[] {
                new Track("B", 2, new[] { "z", "x", "Z" }),
                new Track("a", 0, new[] { "x" })
            };
            var rows = Evaluate(Pallets, 10, tracks, new[] { new Arrival("x", 0) }).Results;
            Assert.AreEqual("B", rows[0].TrackId);
            CollectionAssert.AreEqual(new[] { "Z", "z" }, rows[0].MissingIds);
            Assert.IsNull(rows[0].LatestArrivalMinute);
            Assert.IsNull(rows[0].ReadyMinute);
            Assert.IsFalse(rows[0].OnTime);
            Assert.AreEqual(0L, rows[1].ReadyMinute);
            Assert.IsTrue(rows[1].OnTime);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Evaluate(null, -1, null, null);
            var unsupported = Evaluate((CargoFit.Feature)8, -1, null, null);
            var incompatible = Evaluate(CargoFit.Feature.Refrigeration, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Results);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Results);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Results);
        }

        [Test]
        public void InvalidDefinitionsAreRejected()
        {
            var scans = Array.Empty<Arrival>();
            var track = new Track("T", 1, new[] { "x" });
            void Check(params Track[] tracks) => Evaluate(Pallets, 1, tracks, scans);
            Assert.Throws<ArgumentNullException>(() => Check(null));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 0, new[] { track }, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, -1, new[] { track }, scans));
            Assert.Throws<ArgumentException>(() => Check(track, track));
            Assert.Throws<ArgumentException>(() => Check(new Track(" ", 0, new[] { "x" })));
            Assert.Throws<ArgumentException>(() => Check(new Track("T", -1, new[] { "x" })));
            Assert.Throws<ArgumentException>(() => Check(new Track("T", 0, null)));
            Assert.Throws<ArgumentException>(() => Check(new Track("T", 0, Array.Empty<string>())));
            Assert.Throws<ArgumentException>(() => Check(new Track("T", 0, new[] { " " })));
            Assert.Throws<ArgumentException>(() => Check(new Track("T", 0, new[] { "x", "x" })));
        }

        [Test]
        public void InvalidArrivalsAreRejected()
        {
            var tracks = new[] { new Track("T", 1, new[] { "x" }) };
            void Check(params Arrival[] scans) => Evaluate(Pallets, 1, tracks, scans);
            Assert.Throws<ArgumentException>(() => Check(new Arrival(null, 0)));
            Assert.Throws<ArgumentException>(() => Check(new Arrival("x", -1)));
            Assert.Throws<ArgumentException>(() => Check(new Arrival("x", 0), new Arrival("x", 1)));
        }

        [Test]
        public void FinishCannotWrap()
        {
            var tracks = new[] { new Track("T", 1, new[] { "x" }) };
            var scans = new[] { new Arrival("x", long.MaxValue) };
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, long.MaxValue, tracks, scans));
            scans[0] = new Arrival("x", long.MaxValue - 1);
            Assert.IsTrue(Evaluate(Pallets, long.MaxValue, tracks, scans).Results[0].OnTime);
        }

        [Test]
        public void RepeatLeavesCallerOrderIntact()
        {
            var ids = new[] { "z", "a" };
            var tracks = new[] { new Track("z", 1, ids), new Track("a", 2, new[] { "X" }) };
            var scans = new[] { new Arrival("x", 1), new Arrival("X", 1) };
            var first = Evaluate(Pallets, 4, tracks, scans).Results;
            var again = Evaluate(Pallets, 4, tracks, scans).Results;
            Assert.AreEqual(3L, first[0].ReadyMinute);
            Assert.AreEqual(first[0].ReadyMinute, again[0].ReadyMinute);
            CollectionAssert.AreEqual(first[1].MissingIds, again[1].MissingIds);
            CollectionAssert.AreEqual(new[] { "z", "a" }, ids);
            Assert.AreEqual("z", tracks[0].Id);
            Assert.AreEqual("x", scans[0].PackageId);
        }
    }
}
