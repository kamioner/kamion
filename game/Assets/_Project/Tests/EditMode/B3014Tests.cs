using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BikeCustodyTrail;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3014Tests
    {
        private static readonly (string, string)[] Initial = { ("R", "Baza"), ("r", "Punkt") };

        [Test]
        public void ReplaysInNumericOrder()
        {
            var result = Replay(Pallets, Initial, new[]
            {
                (long.MaxValue, "R", "Bus", "Port"),
                (0L, "R", "Baza", "Bus")
            });
            Assert.IsTrue(result.Fit == CargoFit.Verdict.Compatible && result.Status == Outcome.Success);
            Assert.IsTrue(result.FailedEvent == null && result.Custodians.Count == 2);
            Assert.IsTrue(result.Custodians["R"] == "Port" && result.Custodians["r"] == "Punkt");
        }

        [Test]
        public void DoubleIssueStopsBeforeSecondIssue()
        {
            var result = Replay(Pallets, Initial, new[]
            {
                (40L, "r", "Punkt", "Port"),
                (30L, "R", "Baza", "Port"),
                (10L, "R", "Baza", "Bus"),
                (20L, "R", "Baza", "Punkt")
            });
            Assert.IsTrue(result.Fit == CargoFit.Verdict.Compatible && result.Status == Outcome.NoSolution);
            Assert.IsTrue(result.FailedEvent == 20 && result.Custodians.Count == 2);
            Assert.IsTrue(result.Custodians["R"] == "Bus" && result.Custodians["r"] == "Punkt");
        }

        [Test]
        public void RejectsMalformedData()
        {
            Invalid(Replay(Pallets, Initial, new[] { (1L, "R", "Baza", "Bus"), (1L, "r", "Punkt", "Bus") }));
            Invalid(Replay(Pallets, Initial, new[] { (-1L, "R", "Baza", "Bus") }));
            Invalid(Replay(Pallets, Initial, new[] { (1L, "R", "Baza", " ") }));
            Invalid(Replay(Pallets, Initial, new[] { (1L, "X", "Baza", "Bus") }));
            Invalid(Replay(Pallets, new[] { ("R", "A"), ("R", "B") }, new[] { (1L, "R", "A", "B") }));
            Invalid(Replay(Pallets, null, null));
        }

        private static void Invalid(Result result)
        {
            Assert.IsTrue(result.Fit == CargoFit.Verdict.Compatible && result.Status == Outcome.InvalidInput);
            Assert.IsTrue(result.FailedEvent == null && result.Custodians == null);
        }

        [Test]
        public void ChecksFitBeforeValidation()
        {
            var unknown = Replay(null, null, null);
            var missing = Replay(None, null, null);
            Assert.IsTrue(unknown.Fit == CargoFit.Verdict.Unknown && unknown.Status == Outcome.NotEvaluated);
            Assert.IsTrue(missing.Fit == CargoFit.Verdict.Incompatible && missing.Status == Outcome.NotEvaluated);
            Assert.IsTrue(unknown.Custodians == null && missing.Custodians == null);
            Assert.IsTrue(unknown.FailedEvent == null && missing.FailedEvent == null);
        }
    }
}
