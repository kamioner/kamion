using System;
using System.Collections.Generic;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.IceCreamReceipt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — wszystkie dane prób.
    public class B3113Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Compare(null, null, null).Outcome);
            foreach (var feature in new[] { Feature.None, Feature.Pallets, Feature.Refrigeration })
                Assert.AreEqual(Status.Incompatible, Compare(feature, null, null).Outcome);
            Assert.AreEqual(Status.InvalidInput, Compare(Both, null, null).Outcome);
        }

        [Test]
        public void MultipleScansKeepFlavorsSeparate()
        {
            var notice = new Dictionary<string, long> { ["W"] = 8, ["M"] = 5, ["B"] = 2 };
            var scans = new[]
            {
                new Scan("x", ("W", 2, 1), ("M", 2, 1)),
                new Scan("X", ("W", 3, 2), ("Z", 4, 0), ("A", 0, 1))
            };

            var result = Compare(Both, notice, scans);
            Assert.AreEqual(Status.Success, result.Outcome);
            CollectionAssert.AreEqual(new[] { "A", "M", "W" }, result.Refusals.Keys);
            CollectionAssert.AreEqual(new long[] { 1, 1, 3 }, result.Refusals.Values);
            CollectionAssert.AreEqual(new[] { "B", "M" }, result.Shortages.Keys);
            CollectionAssert.AreEqual(new long[] { 2, 2 }, result.Shortages.Values);
            CollectionAssert.AreEqual(new[] { "A", "Z" }, result.Surpluses.Keys);
            CollectionAssert.AreEqual(new long[] { 1, 4 }, result.Surpluses.Values);
            Assert.AreEqual(8, notice["W"]);
            Assert.AreEqual("x", scans[0].Id);
            Assert.AreEqual(("W", 2L, 1L), scans[0].Lines[0]);
        }

        [Test]
        public void FullyRefusedIsAccountedFor()
        {
            var notice = new Dictionary<string, long> { ["W"] = long.MaxValue };
            var result = Compare(Both, notice, new[] { new Scan("s", ("W", 0, long.MaxValue)) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(long.MaxValue, result.Refusals["W"]);
            Assert.IsEmpty(result.Shortages);
            Assert.IsEmpty(result.Surpluses);
        }

        [Test]
        public void MissingScansStillAllowShortageCalculation()
        {
            var notice = new Dictionary<string, long>();
            var none = Array.Empty<Scan>();
            Assert.AreEqual(Status.NoSolution, Compare(Both, notice, none).Outcome);
            notice["W"] = 8;
            Assert.AreEqual(8, Compare(Both, notice, none).Shortages["W"]);
            notice["W"] = -1;
            Assert.AreEqual(Status.InvalidInput, Compare(Both, notice, none).Outcome);
        }

        [Test]
        public void InvalidScansLeaveNoPartialResults()
        {
            Invalid(new Scan("x", ("W", 2, 1)), new Scan("x", ("M", 1, 0)));
            Invalid(new Scan(" "));
            Invalid(new Scan("s", ("", 1, 0)));
            Invalid(new Scan("s", ("W", -1, 1)));
            Invalid(new Scan("s", ("W", 1, -1)));
            Invalid(new Scan("s", ("W", long.MaxValue, 0)), new Scan("t", ("W", 0, 1)));
        }

        static void Invalid(params Scan[] scans)
        {
            var result = Compare(Both, new Dictionary<string, long>(), scans);
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.IsEmpty(result.Refusals);
            Assert.IsEmpty(result.Shortages);
            Assert.IsEmpty(result.Surpluses);
        }
    }
}
