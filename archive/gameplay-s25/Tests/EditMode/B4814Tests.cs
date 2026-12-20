using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CandleCrates;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs and PLN deposits in grosze.
    public class B4814Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Scan Issue(string id, long amount) => new Scan(id, Operation.Issue, amount);
        static Scan Return(string id) => new Scan(id, Operation.Return);
        static Settlement Run(params Scan[] scans) => Replay(Pallets, new[] { "A", "B" }, scans).Result;

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Replay(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var missing = Replay(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
            var invalid = Replay((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
        }

        [Test]
        public void EmptyCourseIsValid()
        {
            var course = Replay(Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<string>(), Array.Empty<Scan>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, course.Status);
            Assert.AreEqual(0L, course.Result.FrozenGr);
            Assert.AreEqual(0L, course.Result.RefundedGr);
            Assert.AreEqual(0, course.Result.History.Count);
            Assert.AreEqual(0, course.Result.Outstanding.Count);
        }

        [Test]
        public void ReissueUsesNewRateAndDuplicatesPayNothing()
        {
            var result = Run(Issue("A", 125), Issue("B", 300), Return("A"), Return("A"),
                Issue("A", 175), Return("A"), Return("A"));
            Assert.AreEqual(7, result.History.Count);
            Assert.AreEqual(("A", Outcome.Issued, 0L), result.History[0]);
            Assert.AreEqual(("B", Outcome.Issued, 0L), result.History[1]);
            Assert.AreEqual(("A", Outcome.Refunded, 125L), result.History[2]);
            Assert.AreEqual(("A", Outcome.DuplicateReturn, 0L), result.History[3]);
            Assert.AreEqual(("A", Outcome.Issued, 0L), result.History[4]);
            Assert.AreEqual(("A", Outcome.Refunded, 175L), result.History[5]);
            Assert.AreEqual(("A", Outcome.DuplicateReturn, 0L), result.History[6]);
            Assert.AreEqual(300L, result.RefundedGr);
            Assert.AreEqual(300L, result.FrozenGr);
            Assert.AreEqual(1, result.Outstanding.Count);
            Assert.AreEqual(("B", 300L), result.Outstanding[0]);
        }

        [Test]
        public void OutstandingUsesOrdinalOrderWithoutSortingInputs()
        {
            var ids = new[] { "a", "B", "A" };
            var scans = new[] { Issue("a", 1), Issue("B", 2) };
            var result = Replay(Pallets, ids, scans).Result;
            Assert.AreEqual(("B", 2L), result.Outstanding[0]);
            Assert.AreEqual(("a", 1L), result.Outstanding[1]);
            Assert.AreEqual(3L, result.FrozenGr);
            Assert.AreEqual("a", ids[0]);
            Assert.AreEqual(Issue("a", 1), scans[0]);
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, null, Array.Empty<Scan>()));
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, Array.Empty<string>(), null));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, new[] { " " }, Array.Empty<Scan>()));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, new[] { "A", "A" }, Array.Empty<Scan>()));
            Assert.Throws<ArgumentException>(() => Run(Issue("", 1)));
            Assert.Throws<ArgumentException>(() => Run(Return(null)));
            Assert.Throws<ArgumentException>(() => Run(Issue("a", 1)));
            Assert.Throws<ArgumentException>(() => Run(Return("C")));
        }

        [Test]
        public void InvalidTransitionsAndAmounts()
        {
            Assert.Throws<ArgumentException>(() => Run(Return("A")));
            Assert.Throws<ArgumentException>(() => Run(Issue("A", 1), Issue("A", 2)));
            Assert.Throws<ArgumentException>(() => Run(Issue("A", 1), new Scan("A", Operation.Return, 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(Issue("A", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(Issue("A", -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Scan("A", (Operation)99)));
        }

        [Test]
        public void LongLimitAndIndependentOverflows()
        {
            var result = Run(Issue("A", long.MaxValue), Return("A"), Return("A"));
            Assert.AreEqual(long.MaxValue, result.RefundedGr);
            Assert.AreEqual(0L, result.FrozenGr);
            Assert.AreEqual(0, result.Outstanding.Count);
            Assert.Throws<OverflowException>(() => Run(Issue("A", long.MaxValue), Issue("B", 1)));
            Assert.Throws<OverflowException>(() => Run(Issue("A", long.MaxValue), Return("A"),
                Issue("A", 1), Return("A")));
        }
    }
}
