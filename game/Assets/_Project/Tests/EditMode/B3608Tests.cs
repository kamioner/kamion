using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CableReelMeterAudit;

namespace Game.Tests.EditMode
{
    // All scenario inputs are WORKING_VALUE.
    public class B3608Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Expect(Result result, Outcome status, string id = null,
            int? step = null, long? delta = null, CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.ReelId);
            Assert.AreEqual(step, result.Step);
            Assert.AreEqual(delta, result.DeviationM);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Expect(Check(null, null, -1), Outcome.Skipped, fit: CargoFit.Verdict.Unknown);
            Expect(Check((CargoFit.Feature)9, null, -1), Outcome.Skipped, fit: CargoFit.Verdict.Unknown);
            Expect(Check(CargoFit.Feature.None, null, -1), Outcome.Skipped, fit: CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void BothToleranceLimitsAndDescendingNumbersPass()
        {
            var up = new Reel("a", Direction.Increasing, new[] { 0, 9, 20 }, new[] { 10, 10 });
            var down = new Reel("A", Direction.Decreasing, new[] { 20, 10, 0 }, new[] { 10, 10 });
            Expect(Check(Pallets, new[] { up, down }, 1), Outcome.Passed);
        }

        [Test]
        public void BackwardsAtToleranceStillFails()
        {
            var reel = new Reel("B", Direction.Decreasing, new[] { 50, 40, 41, 5 }, new[] { 10, 1, 0 });
            Expect(Check(Pallets, new[] { reel }, 2), Outcome.Mismatch, "B", 2, -2);
        }

        [Test]
        public void EarliestStepThenOrdinalIdWithoutSortingInput()
        {
            var marks = new[] { 5, 12 };
            var issues = new[] { 4 };
            var reels = new[]
            {
                new Reel("A", Direction.Increasing, new[] { 0, 1, 4 }, new[] { 1, 0 }),
                new Reel("a", Direction.Increasing, new[] { 0, 1 }, new[] { 5 }),
                new Reel("Z", Direction.Increasing, marks, issues)
            };
            Expect(Check(Pallets, reels, 0), Outcome.Mismatch, "Z", 1, 3);
            Assert.AreEqual("a", reels[1].Id);
            Assert.AreEqual(12, marks[1]);
            Assert.AreEqual(4, issues[0]);
        }

        [Test]
        public void DescendingShortageIsNegative()
        {
            var reel = new Reel("D", Direction.Decreasing, new[] { 15, 12 }, new[] { 7 });
            Expect(Check(Pallets, new[] { reel }, 3), Outcome.Mismatch, "D", 1, -4);
        }

        [Test]
        public void DifferenceExceedsInt32()
        {
            var reel = new Reel("X", Direction.Increasing, new[] { int.MaxValue, 0 }, new[] { int.MaxValue });
            Expect(Check(Pallets, new[] { reel }, int.MaxValue), Outcome.Mismatch, "X", 1, -4294967294L);
        }

        [Test]
        public void MissingIntervalsCannotBeAudited()
        {
            Expect(Check(Pallets, new Reel[0], 0), Outcome.NoSolution);
            var one = new Reel("B", Direction.Increasing, new[] { 6 }, new int[0]);
            Expect(Check(Pallets, new[] { one }, 0), Outcome.NoSolution);
        }

        [Test]
        public void InvalidDataOverridesEarlierMismatch()
        {
            var marks = new[] { 0, 2 };
            var issues = new[] { 1 };
            var up = Direction.Increasing;
            var reel = new Reel("R", up, marks, issues);
            Expect(Check(Pallets, null, 0), Outcome.InvalidData);
            Expect(Check(Pallets, new[] { reel }, -1), Outcome.InvalidData);
            foreach (var bad in new[]
            {
                reel, new Reel(" ", up, marks, issues), new Reel("S", (Direction)9, marks, issues),
                new Reel("S", up, null, issues), new Reel("S", up, marks, null),
                new Reel("S", up, marks, new int[0]), new Reel("S", up, marks, new[] { -1 }),
                new Reel("S", up, new[] { -1, 2 }, issues),
                new Reel("S", up, new[] { 1, 2, -1 }, new[] { 0, 0 })
            })
                Expect(Check(Pallets, new[] { reel, bad }, 0), Outcome.InvalidData);
        }
    }
}
