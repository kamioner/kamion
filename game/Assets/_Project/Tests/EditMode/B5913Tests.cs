using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeReturnCredit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample prices, rates, times and IDs.
    public class B5913Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] None = Array.Empty<string>();

        private static Result Run(PurchaseLine[] lines, params Return[] items)
            => Calculate(Pallets, lines, None, items).Credit;

        [Test]
        public void FloorsOncePerLineAndPreservesEvents()
        {
            var lines = new[] {
                new PurchaseLine("a", 103, 5000, 1439, 1442, "X"),
                new PurchaseLine("Z", 101, 5000, 1439, 1442, "x", "y", "unused")
            };
            var items = new[] { new Return("y", 1439, false), new Return("X", 1440, false),
                new Return("x", 1441, false), new Return("y", 1441, false) };
            var first = Calculate(Pallets | CargoFit.Feature.Refrigeration, lines, None, items);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(("Z", 202L, 101L, 101L), first.Credit.Lines[0]);
            Assert.AreEqual(("a", 103L, 51L, 52L), first.Credit.Lines[1]);
            Assert.AreEqual(153L, first.Credit.CreditGrosze);
            CollectionAssert.AreEqual(new[] { ("y", Decision.Accepted), ("X", Decision.Accepted),
                ("x", Decision.Accepted), ("y", Decision.AlreadySettled) }, first.Credit.Events);
            var second = Run(lines, items);
            CollectionAssert.AreEqual(first.Credit.Events, second.Events);
            CollectionAssert.AreEqual(first.Credit.Lines, second.Lines);
            Assert.AreEqual(first.Credit.CreditGrosze, second.CreditGrosze);
            Assert.AreEqual("a", lines[0].Id);
            Assert.AreEqual("y", items[0].CartonId);
        }

        [Test]
        public void ChecksHalfOpenWindowAndReasons()
        {
            var line = new PurchaseLine("L", 57, 0, 1439, 1442, "1", "2", "3", "4");
            var settled = new[] { "4" };
            var result = Calculate(Pallets, new[] { line }, settled, new[] {
                new Return("1", 1438, false), new Return("3", 1439, true),
                new Return("4", 1440, false), new Return("5", 1440, false),
                new Return("1", 1441, false), new Return("2", 1442, false) }).Credit;
            CollectionAssert.AreEqual(new[] { ("1", Decision.TooEarly), ("3", Decision.Opened),
                ("4", Decision.AlreadySettled), ("5", Decision.NoProof),
                ("1", Decision.Accepted), ("2", Decision.Expired) }, result.Events);
            Assert.AreEqual(57L, result.CreditGrosze);
            CollectionAssert.AreEqual(new[] { "4" }, settled);
        }

        [Test]
        public void NoEligibleCartonsIsValid()
        {
            var result = Run(Array.Empty<PurchaseLine>(), new Return("a", 0, false));
            Assert.AreEqual(Decision.NoProof, result.Events[0].Decision);
            Assert.AreEqual(0, result.Lines.Count);
            Assert.AreEqual(0L, result.CreditGrosze);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Calculate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Credit);
            var badFlags = Calculate((CargoFit.Feature)9, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, badFlags.Status);
            Assert.IsNull(badFlags.Credit);
            var blocked = Calculate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Credit);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var line = new PurchaseLine("L", 1, 0, 0, 1, "x");
            var lines = new[] { line };
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentNullException>(() => Run(lines, null));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, lines, null, Array.Empty<Return>()));
            Assert.Throws<ArgumentException>(() => Run(new PurchaseLine[] { null }));
            Assert.Throws<ArgumentException>(() => Run(new[] { new PurchaseLine("", 1, 0, 0, 1, "x") }));
            Assert.Throws<ArgumentException>(() => Run(new[] { new PurchaseLine("L", 1, 0, 0, 1) }));
            Assert.Throws<ArgumentException>(() => Run(new[] { new PurchaseLine("L", 1, 0, 0, 1, " ") }));
            Assert.Throws<ArgumentException>(() => Run(lines, default(Return)));
            Assert.Throws<ArgumentException>(() => Run(new[] { line, new PurchaseLine("L", 1, 0, 0, 1, "y") }));
            Assert.Throws<ArgumentException>(() => Run(new[] { line, new PurchaseLine("M", 1, 0, 0, 1, "x") }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, lines, new[] { "x", "x" }, Array.Empty<Return>()));
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new[] { new PurchaseLine("L", -1, 0, 0, 1, "x") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new[] { new PurchaseLine("L", 1, -1, 0, 1, "x") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new[] { new PurchaseLine("L", 1, 10001, 0, 1, "x") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new[] { new PurchaseLine("L", 1, 0, -1, 1, "x") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new[] { new PurchaseLine("L", 1, 0, 1, 1, "x") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(Array.Empty<PurchaseLine>(), new Return("x", -1, false)));
        }

        [Test]
        public void ChecksBothSumsWithoutOverflowingRateProduct()
        {
            var x = new Return("x", 0, false);
            var y = new Return("y", 0, false);
            var max = new PurchaseLine("L", long.MaxValue, 0, 0, 1, "x", "y");
            var extra = new PurchaseLine("M", 1, 0, 0, 1, "z");
            var full = new PurchaseLine("F", long.MaxValue, 10000, 0, 1, "x");
            Assert.AreEqual(long.MaxValue, Run(new[] { full }, x).Lines[0].Deduction);
            Assert.AreEqual(0L, Run(new[] { full }, x).CreditGrosze);
            Assert.Throws<OverflowException>(() => Run(new[] { max }, x, y));
            Assert.Throws<OverflowException>(() => Run(new[] { max, extra }, x, new Return("z", 0, false)));
        }
    }
}
