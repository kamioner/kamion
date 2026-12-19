using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerCodes;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and codes are synthetic.
    public class B8002Tests
    {
        private static readonly (string, string)[] Empty = Array.Empty<(string, string)>();

        [Test]
        public void MatchesByIdRegardlessOfOrder()
        {
            var result = Check(Feature.Pallets | Feature.Refrigeration,
                new[] { ("A", "01"), ("B", "02") }, new[] { ("B", "02"), ("A", "01") });
            Assert.That(result.Status, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Differences, Is.Empty);
            Assert.That(Check(Feature.Pallets, Empty, Empty).Differences, Is.Empty);
        }

        [Test]
        public void SwapRequiresTwoReplacementsEvenWithSameCount()
        {
            var plan = new[] { ("B", "02"), ("A", "01") };
            var packed = new[] { ("B", "01"), ("A", "02") };
            for (int run = 0; run < 2; run++)
            {
                var differences = Check(Feature.Pallets, plan, packed).Differences;
                Assert.That(differences.Count, Is.EqualTo(2));
                Verify(differences[0], Kind.Replacement, "A", "01", "02");
                Verify(differences[1], Kind.Replacement, "B", "02", "01");
            }
            Assert.That(plan, Is.EqualTo(new[] { ("B", "02"), ("A", "01") }));
            Assert.That(packed, Is.EqualTo(new[] { ("B", "01"), ("A", "02") }));
        }

        [Test]
        public void MixedDifferencesUseOrdinalIdsAndExactCodes()
        {
            var differences = Check(Feature.Pallets,
                new[] { ("a", "01"), ("Z", "02") },
                new[] { ("a", "1"), ("A", "02") }).Differences;
            Assert.That(differences.Count, Is.EqualTo(3));
            Verify(differences[0], Kind.Extra, "A", null, "02");
            Verify(differences[1], Kind.Missing, "Z", "02", null);
            Verify(differences[2], Kind.Replacement, "a", "01", "1");
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)(-1), Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void RejectsMissingListsAndInvalidFields()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Feature.Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(Feature.Pallets, Empty, null));
            foreach (string value in new[] { null, "", " " })
            {
                Assert.Throws<ArgumentException>(() => Check(Feature.Pallets, new[] { (value, "01") }, Empty));
                Assert.Throws<ArgumentException>(() => Check(Feature.Pallets, Empty, new[] { ("A", value) }));
            }
        }

        [Test]
        public void RejectsRepeatedPointOnEitherSide()
        {
            var duplicate = new[] { ("A", "01"), ("A", "02") };
            Assert.Throws<ArgumentException>(() => Check(Feature.Pallets, duplicate, Empty));
            Assert.Throws<ArgumentException>(() => Check(Feature.Pallets, Empty, duplicate));
        }

        private static void Blocked(Feature? declared, Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Differences, Is.Null);
        }

        private static void Verify(Difference difference, Kind kind, string id, string expected, string actual)
        {
            Assert.That(difference.Type, Is.EqualTo(kind));
            Assert.That(difference.PointId, Is.EqualTo(id));
            Assert.That(difference.Expected, Is.EqualTo(expected));
            Assert.That(difference.Actual, Is.EqualTo(actual));
        }
    }
}
