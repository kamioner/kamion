using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashBallDotMatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B10601Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Court A = new Court("A", "X", 22, 24, 1);

        [Test]
        public void MatchesEachCourtAndReportsEveryRejection()
        {
            var courts = new[] { new Court("B", "Y", 25, 25, 1), A };
            var balls = new[]
            {
                new Ball("z", "A", "X", 23), new Ball("b", "B", "Y", 25),
                new Ball("D", "A", "X", 25), new Ball("C", "A", "X", 21),
                new Ball("B", "A", "x", 23), new Ball("A", "A", "X", 22),
                new Ball("E", "A", "Y", 26, true)
            };
            var match = Match(Pallets, courts, balls);
            Assert.AreEqual(CargoFit.Verdict.Compatible, match.Fit);
            Assert.AreEqual(Outcome.Covered, match.Status);
            Assert.AreEqual(2, match.Results.Count);
            var first = match.Results[0];
            Assert.AreEqual("A", first.CourtId);
            Assert.AreEqual(0, first.Missing);
            Assert.AreEqual(1, first.Selected.Count);
            Assert.AreEqual("A", first.Selected[0]);
            Assert.AreEqual(4, first.Rejected.Count);
            Assert.AreEqual(("B", Reason.WrongDot), first.Rejected[0]);
            Assert.AreEqual(("C", Reason.OutsideMass), first.Rejected[1]);
            Assert.AreEqual(("D", Reason.OutsideMass), first.Rejected[2]);
            Assert.AreEqual(("E", Reason.Damaged), first.Rejected[3]);
            var second = match.Results[1];
            Assert.AreEqual("B", second.CourtId);
            Assert.AreEqual(1, second.Selected.Count);
            Assert.AreEqual("b", second.Selected[0]);
            Assert.AreEqual(0, second.Rejected.Count);
            Assert.AreEqual(0, second.Missing);
        }

        [Test]
        public void UpperLimitCoversDemand()
        {
            var match = Match(Pallets, new[] { A }, new[] { new Ball("p", "A", "X", 24) });
            Assert.AreEqual(Outcome.Covered, match.Status);
            Assert.AreEqual("p", match.Results[0].Selected[0]);
            Assert.AreEqual(0, match.Results[0].Missing);
        }

        [Test]
        public void InvalidDataHasNoAllocation()
        {
            var ball = new Ball("p", "A", "X", 23);
            void Invalid(Court[] courts, params Ball[] balls)
            {
                var match = Match(Pallets, courts, balls);
                Assert.AreEqual(Outcome.InvalidData, match.Status);
                Assert.IsNull(match.Results);
            }
            Invalid(null);
            Invalid(new[] { A }, null);
            Invalid(new[] { A, A });
            Invalid(new[] { new Court("A", "X", 25, 24, 1) });
            Invalid(new[] { new Court("A", "X", 22, 24, -1) });
            Invalid(new[] { A }, ball, ball);
            Invalid(new[] { A }, new Ball(" ", "A", "X", 23));
            Invalid(new[] { A }, new Ball("p", "B", "X", 23));
            Invalid(new[] { A }, new Ball("p", "A", "", 23));
            Invalid(new[] { A }, new Ball("p", "A", "X", 0));
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Results);
            var incompatible = Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(incompatible.Results);
        }

        [Test]
        public void ShortagesDoNotOverflowOrReuseBalls()
        {
            var courts = new[] { A, new Court("B", "X", 22, 24, int.MaxValue) };
            var match = Match(Pallets, courts, new[] { new Ball("p", "A", "X", 23) });
            Assert.AreEqual(Outcome.Infeasible, match.Status);
            Assert.AreEqual(0, match.Results[0].Missing);
            Assert.AreEqual(int.MaxValue, match.Results[1].Missing);
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var balls = new[] { new Ball("a", "A", "X", 23), new Ball("Z", "A", "X", 23) };
            var courts = new[] { new Court("B", "X", 22, 24, 0), A };
            for (int i = 0; i < 2; i++)
            {
                var match = Match(Pallets, courts, balls);
                Assert.AreEqual(Outcome.Covered, match.Status);
                Assert.AreEqual("Z", match.Results[0].Selected[0]);
                Assert.AreEqual("a", balls[0].Id);
                Assert.AreEqual("B", courts[0].Id);
            }
        }
    }
}
