using System.Collections.Generic;
using NUnit.Framework;
using Game.Core;
using static Game.Core.SaveCohort;

namespace Game.Tests.EditMode
{
    public sealed class S24SaveCohortTests
    {
        // WORKING_VALUE: all profile IDs, generations and file revisions are synthetic.
        private static List<Header> Complete(long generation, string profile = "A") =>
            new List<Header>
            {
                new Header(profile, generation, Part.Drive, "drive-" + generation),
                new Header(profile, generation, Part.Tractor, "tractor-" + generation),
                new Header(profile, generation, Part.Ledger, "ledger-" + generation)
            };

        private static void CheckBothOrders(List<Header> input, long? generation,
            Failure expected = Failure.None)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var before = input.ToArray();
                var ok = SaveCohort.TrySelect("A", input, out var result, out var reason);
                TestContext.WriteLine($"pass={pass} count={input.Count} selected={result?.Drive.Generation} reason={reason}");
                CollectionAssert.AreEqual(before, input);
                Assert.AreEqual(expected, reason);
                Assert.AreEqual(generation.HasValue, ok);
                if (generation.HasValue)
                    CollectionAssert.AreEqual(Complete(generation.Value),
                        new[] { result.Drive, result.Tractor, result.Ledger });
                else
                    Assert.IsNull(result);
                input.Reverse();
            }
        }

        [Test]
        public void NewestCompleteWinsWithIdenticalDuplicate()
        {
            var input = Complete(7);
            input.Add(input[0]);
            input.AddRange(Complete(3));
            input.AddRange(Complete(9, "B"));
            CheckBothOrders(input, 7);
        }

        [TestCase(Part.Drive)]
        [TestCase(Part.Tractor)]
        [TestCase(Part.Ledger)]
        public void MissingMemberCannotComeFromAnotherProfileOrGeneration(Part missing)
        {
            var input = Complete(8);
            input.RemoveAll(h => h.Member == missing);
            input.AddRange(Complete(8, "a"));
            input.Add(new Header("A", 6, missing, "older"));
            CheckBothOrders(input, null, Failure.Incomplete);
            input.AddRange(Complete(4));
            input.AddRange(Complete(2));
            CheckBothOrders(input, 4);
        }

        [TestCase(Part.Drive)]
        [TestCase(Part.Tractor)]
        [TestCase(Part.Ledger)]
        public void ConflictingDuplicateRejectsWholeGeneration(Part duplicate)
        {
            var input = Complete(8);
            input.Add(new Header("A", 8, duplicate, "different"));
            CheckBothOrders(input, null, Failure.Conflict);
            input.AddRange(Complete(7));
            CheckBothOrders(input, 7);
        }

        [Test]
        public void ForeignCompanyAloneCannotResume()
        {
            CheckBothOrders(Complete(5, "B"), null, Failure.NoMatchingHeaders);
        }
    }
}
