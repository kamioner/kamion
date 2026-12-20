using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests.
    public class B8301Tests
    {
        [Test]
        public void PreservesOrderAndSplitsAtGapsDepartmentsAndRecipients()
        {
            var boxes = new[] {
                ("B","x",4), ("B","x",5), ("B","x",6), ("B","x",8),
                ("A","x",8), ("A","x",9), ("A","y",10), ("B","x",9)
            };
            var original = boxes.Clone();
            var result = ArchiveRuns.Split(Feature.Pallets | Feature.Refrigeration, boxes);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(5, result.Runs.Count);
            Check(result.Runs[0], "B","x",4,6,3);
            Check(result.Runs[1], "B","x",8,8,1);
            Check(result.Runs[2], "A","x",8,9,2);
            Check(result.Runs[3], "A","y",10,10,1);
            Check(result.Runs[4], "B","x",9,9,1);
            Assert.AreEqual(result.Runs, ArchiveRuns.Split(Feature.Pallets, boxes).Runs);
            Assert.AreEqual(original, boxes);
        }

        static void Check(ArchiveRuns.Run run, string department, string recipient,
            int first, int last, int count)
        {
            Assert.AreEqual((department, recipient, first, last, count),
                (run.DepartmentId, run.RecipientId, run.First, run.Last, run.BoxCount));
        }

        [Test]
        public void HandlesMaximumAndOrdinalIds()
        {
            var runs = ArchiveRuns.Split(Feature.Pallets, new[] {
                ("A","x",int.MaxValue-1), ("A","x",int.MaxValue),
                ("A","x",1), ("a","x",2)
            }).Runs;
            Assert.AreEqual(3, runs.Count);
            Check(runs[0], "A","x",int.MaxValue-1,int.MaxValue,2);
            Check(runs[1], "A","x",1,1,1);
            Check(runs[2], "a","x",2,2,1);
        }

        [Test]
        public void EmptyManifestHasNoRuns()
        {
            Assert.IsEmpty(ArchiveRuns.Split(Feature.Pallets, Array.Empty<(string,string,int)>()).Runs);
        }

        [Test]
        public void ChecksPalletsBeforeReadingManifest()
        {
            foreach (var feature in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = ArchiveRuns.Split(feature, null);
                Assert.AreEqual(feature == null || feature == (Feature)8
                    ? Verdict.Unknown : Verdict.Incompatible, result.Status);
                Assert.IsNull(result.Runs);
            }
        }

        [Test]
        public void RejectsMissingManifestAndRepeatedSignature()
        {
            Assert.Throws<ArgumentNullException>(() => ArchiveRuns.Split(Feature.Pallets, null));
            Assert.Throws<ArgumentException>(() => ArchiveRuns.Split(Feature.Pallets,
                new[] { ("A","x",1), ("B","x",1), ("A","x",1) }));
        }

        [TestCase(null, "x")]
        [TestCase("A", " ")]
        public void RejectsMissingIds(string department, string recipient)
        {
            Assert.Throws<ArgumentException>(() => ArchiveRuns.Split(Feature.Pallets,
                new[] { (department, recipient, 1) }));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void RejectsNonPositiveNumbers(int number)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ArchiveRuns.Split(Feature.Pallets,
                new[] { ("A","x",number) }));
        }
    }
}
