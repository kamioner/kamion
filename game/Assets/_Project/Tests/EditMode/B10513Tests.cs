using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.JudoTimerCustody;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public sealed class B10513Tests
    {
        // WORKING_VALUE: fictional tournament, including a handover at midnight.
        private static readonly string[] Places = { "auto", "A", "B", "baza" };
        private static readonly (string Id, Equipment Kind, string Location)[] Manifest =
        {
            ("z", Equipment.Timer, "baza"),
            ("T", Equipment.PenaltyBoard, "auto"),
            ("Z", Equipment.Timer, "A")
        };

        [Test]
        public void ReplayPreservesSameMinuteOrderAndInputs()
        {
            var moves = new[]
            {
                (1439L, "z", "baza", "auto"),
                (1439L, "z", "auto", "B"),
                (1440L, "T", "auto", "A"),
                (long.MaxValue, "T", "A", "baza")
            };
            var original = (string[])Places.Clone();
            var items = Manifest.Clone();
            var events = moves.Clone();
            var (fit, report) = Replay(Pallets, Places, Manifest, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Complete, report.Status);
            Assert.IsNull(report.ErrorIndex);
            CollectionAssert.AreEqual(new[] { "T", "Z", "z" }, report.Positions.Keys);
            Assert.AreEqual((Equipment.Timer, "B"), report.Positions["z"]);
            Assert.AreEqual((Equipment.Timer, "A"), report.Positions["Z"]);
            Assert.AreEqual((Equipment.PenaltyBoard, "baza"), report.Positions["T"]);
            var again = Replay(Pallets, Places, Manifest, moves).Report;
            CollectionAssert.AreEqual(report.Positions, again.Positions);
            CollectionAssert.AreEqual(original, Places);
            CollectionAssert.AreEqual((System.Array)items, Manifest);
            CollectionAssert.AreEqual((System.Array)events, moves);
        }

        [Test]
        public void HallWithoutTimerStopsBeforeFirstMismatch()
        {
            var result = Replay(Pallets, Places, Manifest, new[]
            {
                (0L, "z", "baza", "A"),
                (0L, "z", "B", "auto"),
                (0L, "T", "auto", "B"),
                (0L, "Z", "B", "auto")
            }).Report;
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual(3, result.Positions.Count);
            Assert.AreEqual((Equipment.Timer, "A"), result.Positions["z"]);
            Assert.AreEqual((Equipment.Timer, "A"), result.Positions["Z"]);
            Assert.AreEqual((Equipment.PenaltyBoard, "auto"), result.Positions["T"]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Replay(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Report);
            var rejected = Replay(None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.IsNull(rejected.Report);
        }

        [Test]
        public void InvalidManifestOrLocationCatalog()
        {
            var none = System.Array.Empty<(long, string, string, string)>();
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, Manifest, none).Report.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "A", "A", "baza", "auto" }, Manifest, none).Report.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Places, new[] { Manifest[0], Manifest[0] }, none).Report.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Places, new[] { (" ", Equipment.Timer, "A") }, none).Report.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Places, new[] { ("x", (Equipment)99, "A") }, none).Report.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Places, new[] { ("x", Equipment.Timer, "X") }, none).Report.Status);
        }

        [TestCase(-1L, "z", "baza", "A")]
        [TestCase(1L, "z", "baza", "A")]
        [TestCase(2L, "x", "baza", "A")]
        [TestCase(2L, null, "baza", "A")]
        [TestCase(2L, "z", "X", "A")]
        [TestCase(2L, "z", "baza", "X")]
        [TestCase(2L, "z", "baza", "baza")]
        public void InvalidTransfer(long minute, string id, string from, string to)
        {
            var result = Replay(Pallets, Places, Manifest,
                new[] { (2L, "T", "auto", "A"), (minute, id, from, to) }).Report;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.IsNull(result.Positions);
        }
    }
}
