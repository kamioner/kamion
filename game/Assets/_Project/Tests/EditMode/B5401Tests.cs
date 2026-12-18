using System;
using Game.Gameplay;
using NUnit.Framework;
using Pipe = Game.Gameplay.PipeRankManifest.Pipe;
using static Game.Gameplay.PipeRankManifest;

namespace Game.Tests.EditMode
{
    public class B5401Tests
    {
        // WORKING_VALUE: synthetic instrument, rank and scan data.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Pipe A = new Pipe("I", "R", 1);
        private static readonly Pipe B = new Pipe("I", "S", 1);
        private static readonly Pipe C = new Pipe("J", "R", 1);

        [Test]
        public void CompleteAcrossRanksAndInstruments()
        {
            var max = new Pipe("I", "R", int.MaxValue);
            var outcome = Compare(Pallets | CargoFit.Feature.LooseBulk,
                new[] { A, B, C, max }, new[] { max, B, A, C });
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
            Assert.IsEmpty(outcome.Result.Missing);
            Assert.IsEmpty(outcome.Result.Foreign);
            Assert.IsEmpty(outcome.Result.Repeated);
        }

        [Test]
        public void OrderedDiscrepanciesAreRepeatableAndIndependent()
        {
            var x = new Pipe("i", "R", 1);
            var y = new Pipe("I", "r", 1);
            var expected = new[] { C, A, B };
            var scans = new[] { y, A, x, A, y, A };
            var first = Compare(Pallets, expected, scans).Result;
            var second = Compare(Pallets, expected, scans).Result;
            CollectionAssert.AreEqual(new[] { C, A, B }, expected);
            CollectionAssert.AreEqual(new[] { y, A, x, A, y, A }, scans);
            expected[0] = A;
            scans[0] = A;
            foreach (var report in new[] { first, second })
            {
                CollectionAssert.AreEqual(new[] { C, B }, report.Missing);
                CollectionAssert.AreEqual(new[] { y, x }, report.Foreign);
                CollectionAssert.AreEqual(new[] { A, y, A }, report.Repeated);
            }
        }

        [Test]
        public void EmptyInputs()
        {
            var empty = Array.Empty<Pipe>();
            CollectionAssert.AreEqual(new[] { A }, Compare(Pallets, new[] { A }, empty).Result.Missing);
            CollectionAssert.AreEqual(new[] { B }, Compare(Pallets, empty, new[] { B }).Result.Foreign);
            Assert.IsEmpty(Compare(Pallets, empty, empty).Result.Repeated);
        }

        [Test]
        public void CargoCheckedBeforeInputs()
        {
            AssertBlocked(null, CargoFit.Verdict.Unknown);
            AssertBlocked((CargoFit.Feature)8 | Pallets, CargoFit.Verdict.Unknown);
            AssertBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            AssertBlocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void AssertBlocked(CargoFit.Feature? declared, CargoFit.Verdict verdict)
        {
            var outcome = Compare(declared, null, null);
            Assert.AreEqual(verdict, outcome.Status);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void RejectsNullAndDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, new[] { A }));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, new[] { A }, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { A, B, A }, new[] { A }));
        }

        [TestCase(null, "R", 1)]
        [TestCase("I", " ", 1)]
        [TestCase("", "R", 1)]
        [TestCase("I", "R", 0)]
        [TestCase("I", "R", int.MinValue)]
        public void RejectsInvalidPipeOnEitherSide(string instrument, string rank, int number)
        {
            var bad = new Pipe(instrument, rank, number);
            Assert.Catch<ArgumentException>(() => Compare(Pallets, new[] { bad }, new[] { A }));
            Assert.Catch<ArgumentException>(() => Compare(Pallets, new[] { A }, new[] { A, bad }));
        }
    }
}
