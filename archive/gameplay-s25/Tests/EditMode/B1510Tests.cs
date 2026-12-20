using System;
using Game.Gameplay;
using NUnit.Framework;
using Bay = System.ValueTuple<double, double>;

namespace Game.Tests.EditMode
{
    public class B1510Tests
    {
        // WORKING_VALUE, metres
        readonly Bay[] empty = Array.Empty<Bay>();
        readonly Bay[] small = { (11, 2.99) };
        readonly Bay[] fit = { (9, 3), (11, 3) };

        [Test]
        public void LongestRunCanEndAtLastStopWithoutChangingInput()
        {
            Bay[][] route = { empty, small, null, small, empty, fit, empty, small, empty };
            var original = (Bay[][])route.Clone();
            Assert.AreEqual((3, 6, 8, false), BayRouteCoverage.Evaluate(route, 10, 2, 1));
            CollectionAssert.AreEqual(original, route);
            CollectionAssert.AreEqual(new Bay[] { (9, 3), (11, 3) }, fit);
            Assert.AreEqual((11d, 2.99), small[0]);
        }

        [Test]
        public void UnknownBreaksRunAndEarlierTieWins()
        {
            Bay[][] route = { empty, small, null, small, empty };
            Assert.AreEqual((2, 0, 1, false), BayRouteCoverage.Evaluate(route, 10, 2, 1));
        }

        [Test]
        public void ExactTotalMarginOnBothAxesFitsInSecondBay()
        {
            Assert.AreEqual((1, 0, 0, true), BayRouteCoverage.Evaluate(new[] { empty, fit, small }, 10, 2, 1));
            Assert.AreEqual((0, -1, -1, true), BayRouteCoverage.Evaluate(new[] { fit }, 10, 2, 1));
        }

        [Test]
        public void EmptyAndMissingRoutesDiffer()
        {
            Assert.AreEqual((0, -1, -1, true), BayRouteCoverage.Evaluate(Array.Empty<Bay[]>(), 10, 2, 1));
            Assert.AreEqual((0, -1, -1, false), BayRouteCoverage.Evaluate(null, 10, 2, 1));
        }

        [TestCase(10, 2, -1)]
        [TestCase(0, 2, 1)]
        [TestCase(10, double.NaN, 1)]
        [TestCase(double.MaxValue, 2, double.MaxValue)]
        public void InvalidContextCannotProveAMiss(double length, double width, double margin)
        {
            Assert.AreEqual((0, -1, -1, false),
                BayRouteCoverage.Evaluate(new[] { empty }, length, width, margin));
        }

        [Test]
        public void MalformedCatalogIsUnknownEvenAfterAMatch()
        {
            Bay[][] route = { empty, new Bay[] { (11, 3), (0, 3) }, empty };
            Assert.AreEqual((1, 0, 0, false), BayRouteCoverage.Evaluate(route, 10, 2, 1));
            Bay[][] invalid = { new Bay[] { (11, double.PositiveInfinity) } };
            Assert.AreEqual((0, -1, -1, false), BayRouteCoverage.Evaluate(invalid, 10, 2, 1));
        }
    }
}
