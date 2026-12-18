using NUnit.Framework;
using Game.Gameplay;
using R = Game.Gameplay.GlassArtReturn;
using Move = Game.Gameplay.GlassArtReturn.Movement;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional racks, points and simulation minutes.
    public class B5514Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly (string, string)[] racks = { ("a", "Home"), ("Z", "Depot") };
        readonly string[] points = { "P", "Q" };

        R.Report At(long minute, params Move[] moves)
        {
            var check = R.Check(Pallets, racks, points, moves, minute);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.IsNotNull(check.Result);
            return check.Result;
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = R.Check(null, null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var missing = R.Check(CargoFit.Feature.Refrigeration, racks, points, new Move[0], 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void ForeignReturnAndSecondIssueKeepOriginalDeadline()
        {
            var report = At(11, new Move("a", "P", R.Action.Issue, 1, 10),
                new Move("a", "Q", R.Action.Return, 2), new Move("a", "Q", R.Action.Issue, 3, 20));
            Assert.AreEqual((1, R.Fault.WrongPoint), report.Rejected[0]);
            Assert.AreEqual((2, R.Fault.AlreadyIssued), report.Rejected[1]);
            Assert.AreEqual("P", report.Holders["a"]);
            Assert.AreEqual("a", report.Overdue[0]);
        }

        [Test]
        public void ReturnRestoresOwnBaseAndClearsDebt()
        {
            var report = At(20, new Move("Z", "Q", R.Action.Issue, 0, 5),
                new Move("Z", "Q", R.Action.Return, 8), new Move("Z", "Q", R.Action.Return, 9));
            Assert.AreEqual("Depot", report.Holders["Z"]);
            Assert.AreEqual("Home", report.Holders["a"]);
            Assert.AreEqual(0, report.Overdue.Count);
            Assert.AreEqual((2, R.Fault.AtBase), report.Rejected[0]);
        }

        [Test]
        public void ReissueInSameMinuteUsesNewDeadline()
        {
            var report = At(10, new Move("a", "Q", R.Action.Issue, 1, 4),
                new Move("a", "Q", R.Action.Return, 5), new Move("a", "P", R.Action.Issue, 5, 10),
                new Move("a", "P", R.Action.Return, 11), new Move("?", null, R.Action.Return, 12));
            Assert.AreEqual("P", report.Holders["a"]);
            Assert.AreEqual(0, report.Overdue.Count);
            Assert.AreEqual(0, report.Rejected.Count);
        }

        [Test]
        public void RepeatableOrdinalReportAtLongBoundary()
        {
            var moves = new[] { new Move("a", "P", R.Action.Issue, 0, long.MaxValue - 1),
                new Move("Z", "Q", R.Action.Issue, 0, long.MaxValue - 1) };
            for (int i = 0; i < 2; i++)
            {
                var report = At(long.MaxValue, moves);
                Assert.AreEqual(2, report.Overdue.Count);
                Assert.AreEqual("Z", report.Overdue[0]);
                Assert.AreEqual("a", report.Overdue[1]);
                Assert.AreEqual("a", moves[0].RackId);
                Assert.AreEqual("a", racks[0].Item1);
            }
        }

        [Test]
        public void InvalidDefinitionsHaveNoReport()
        {
            var empty = new Move[0];
            var duplicate = R.Check(Pallets, new[] { racks[0], racks[0] }, points, empty, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, duplicate.Status);
            Assert.IsNull(duplicate.Result);
            Assert.IsNull(R.Check(Pallets, racks, new[] { "P", "P" }, empty, 0).Result);
            Assert.IsNull(R.Check(Pallets, new[] { ("a", " ") }, points, empty, 0).Result);
            Assert.IsNull(R.Check(Pallets, racks, points, empty, -1).Result);
        }

        [Test]
        public void InvalidJournalHasNoPartialReport()
        {
            var first = new Move("a", "P", R.Action.Issue, 2, 4);
            foreach (var bad in new[] {
                new Move("?", "P", R.Action.Return, 3), new Move("a", "?", R.Action.Return, 3),
                new Move("a", "P", R.Action.Return, 1), new Move("a", "P", R.Action.Return, 3, 4),
                new Move("Z", "P", R.Action.Issue, 3, 2), new Move("Z", "P", R.Action.Issue, 3),
                new Move("Z", "P", (R.Action)99, 3) })
                Assert.IsNull(R.Check(Pallets, racks, points, new[] { first, bad }, 5).Result);
        }
    }
}
