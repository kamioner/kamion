using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyBucketReturn;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic apiary IDs, bucket labels and scans.
    public class B4115Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesOnceAndOrdersByApiaryThenNumber()
        {
            var issues = new[] { new Issue("a", "1"), new Issue("B", "3"),
                new Issue("A", "2"), new Issue("B", "4"), new Issue("A", "01") };
            var scans = new[] { "x", "2", "1", "x", "01", "4", "2", "Z" };
            var originalIssues = (Issue[])issues.Clone();
            var originalScans = (string[])scans.Clone();

            var result = Reconcile(Pallets | CargoFit.Feature.Refrigeration, issues, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var report = result.Report;
            CollectionAssert.AreEqual(new[] { new Issue("A", "01"), new Issue("A", "2"),
                new Issue("B", "4"), new Issue("a", "1") }, report.Returned);
            CollectionAssert.AreEqual(new[] { new Issue("B", "3") }, report.Missing);
            CollectionAssert.AreEqual(new[] { "Z", "x" }, report.UnknownNumbers);
            CollectionAssert.AreEqual(new[] { "A", "a" }, report.CompleteApiaryIds);
            CollectionAssert.AreEqual(originalIssues, issues);
            CollectionAssert.AreEqual(originalScans, scans);
        }

        [Test]
        public void NoMatchesStillReportsEveryMissingBucket()
        {
            var issues = new[] { new Issue("A", "1"), new Issue("A", "2") };
            var report = Reconcile(Pallets, issues, new[] { "01", "01" }).Report;
            Assert.IsEmpty(report.Returned);
            Assert.IsEmpty(report.CompleteApiaryIds);
            CollectionAssert.AreEqual(issues, report.Missing);
            CollectionAssert.AreEqual(new[] { "01" }, report.UnknownNumbers);
        }

        [Test]
        public void EmptyRegisterHasNoCompleteApiaries()
        {
            var report = Reconcile(Pallets, Array.Empty<Issue>(), new[] { "X" }).Report;
            Assert.IsEmpty(report.CompleteApiaryIds);
            Assert.IsEmpty(report.Missing);
            CollectionAssert.AreEqual(new[] { "X" }, report.UnknownNumbers);
        }

        [Test]
        public void GatePrecedesInputValidation()
        {
            var unknown = Reconcile(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Report);
            var blocked = Reconcile(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Report);
        }

        [TestCase("A")]
        [TestCase("B")]
        public void RejectsRepeatedDefinition(string owner)
        {
            var issues = new[] { new Issue("A", "1"), new Issue(owner, "1") };
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, issues, Array.Empty<string>()));
        }

        [TestCase(null, "1", "1")]
        [TestCase(" ", "1", "1")]
        [TestCase("A", "", "1")]
        [TestCase("A", "1", " ")]
        [TestCase("A", "1", null)]
        public void RejectsEmptyIdentifiers(string owner, string number, string scan)
        {
            Assert.Throws<ArgumentException>(() =>
                Reconcile(Pallets, new[] { new Issue(owner, number) }, new[] { scan }));
        }

        [Test]
        public void RejectsAbsentCollections()
        {
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, null, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, Array.Empty<Issue>(), null));
        }
    }
}
