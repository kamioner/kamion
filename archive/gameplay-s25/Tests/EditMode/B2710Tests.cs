using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GrainSeal;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2710Tests
    {
        // WORKING_VALUE
        static readonly (string, string)[] Bill = { ("B", "02"), ("A", "01") };

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = GrainSeal.Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            Assert.AreEqual(0, unknown.Differences.Count);
            var rejected = GrainSeal.Check(None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Outcome.Skipped, rejected.Status);
            Assert.AreEqual(0, rejected.Differences.Count);
        }

        [Test]
        public void MatchIgnoresRowOrder()
        {
            var result = GrainSeal.Check(LooseBulk, Bill, new[] { ("A", "01"), ("B", "02") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Match, result.Status);
            Assert.AreEqual(0, result.Differences.Count);
        }

        [Test]
        public void SameNumbersWrongChambers()
        {
            var result = GrainSeal.Check(LooseBulk, Bill, new[] { ("B", "01"), ("A", "02") });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(2, result.Differences.Count);
            Verify(result.Differences[0], Issue.Swapped, "01", "A", "B");
            Verify(result.Differences[1], Issue.Swapped, "02", "B", "A");
        }

        [Test]
        public void ReplacementAndUnsealedChamber()
        {
            var result = GrainSeal.Check(LooseBulk, Bill, new[] { ("A", "1") });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(3, result.Differences.Count);
            Verify(result.Differences[0], Issue.Missing, "01", "A", null);
            Verify(result.Differences[1], Issue.Missing, "02", "B", null);
            Verify(result.Differences[2], Issue.Foreign, "1", null, "A");
        }

        [Test]
        public void RejectMalformedRowsOnEitherSide()
        {
            foreach (var rows in new[]
            {
                new[] { ("A", "01"), ("B", "01") },
                new[] { ("A", "01"), ("A", "02") },
                new[] { (" ", "01") },
                new[] { ("A", "") }
            })
            {
                Assert.AreEqual(Outcome.InvalidInput, GrainSeal.Check(LooseBulk, rows, Bill).Status);
                Assert.AreEqual(Outcome.InvalidInput, GrainSeal.Check(LooseBulk, Bill, rows).Status);
            }
            var empty = System.Array.Empty<(string, string)>();
            Assert.AreEqual(Outcome.InvalidInput, GrainSeal.Check(LooseBulk, empty, Bill).Status);
            Assert.AreEqual(Outcome.InvalidInput, GrainSeal.Check(LooseBulk, Bill, null).Status);
            Assert.AreEqual(2, GrainSeal.Check(LooseBulk, Bill, empty).Differences.Count);
        }

        static void Verify(Difference difference, Issue kind, string number, string expected, string actual)
        {
            Assert.AreEqual(kind, difference.Kind);
            Assert.AreEqual(number, difference.Number);
            Assert.AreEqual(expected, difference.ExpectedChamber);
            Assert.AreEqual(actual, difference.ActualChamber);
        }
    }
}
