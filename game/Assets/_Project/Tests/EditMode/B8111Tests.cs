using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardAlleyTurn;

namespace Game.Tests.EditMode
{
    public class B8111Tests
    {
        // WORKING_VALUE: all fixture dimensions and lengths in mm.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string Id, long LengthMm, int WidthMm, int RadiusMm)[] Segments =
        {
            ("gate", 1000, 3000, 8000),
            ("bend", 2000, 3100, 7999),
            ("lane", 4000, 3200, 9000),
            ("both", 500, 2999, 7999)
        };

        static Result Run(params (string, string[])[] routes) =>
            Choose(Pallets, 3000, 8000, Segments, routes).Outcome;

        [Test]
        public void ShortTightBendLosesToShortestFeasibleRoute()
        {
            var result = Run(("short", new[] { "gate", "bend" }),
                ("long", new[] { "gate", "lane" }), ("middle", new[] { "lane" }));
            Assert.AreEqual(("middle", 4000L), result.Selected);
            Assert.AreEqual(1, result.Rejections.Count);
            Assert.AreEqual(("short", "bend", Condition.TurnRadius), result.Rejections[0]);
        }

        [Test]
        public void ExactLimitsAndOrdinalTieAreRepeatable()
        {
            var ids = new[] { "gate", "lane" };
            var routes = new[] { ("a", ids), ("Z", new[] { "lane", "gate" }) };
            var first = Run(routes);
            Assert.AreEqual(("Z", 5000L), first.Selected);
            Assert.AreEqual(0, first.Rejections.Count);
            Assert.AreEqual(first.Selected, Run(routes).Selected);
            Assert.AreEqual(first.Selected, Run(routes[1], routes[0]).Selected);
            Assert.AreEqual("a", routes[0].Item1);
            Assert.AreEqual("gate", ids[0]);
            Assert.AreEqual("lane", routes[1].Item2[0]);
        }

        [Test]
        public void NoFeasibleRouteKeepsFirstFailuresInOrder()
        {
            var result = Run(("z", new[] { "bend", "both" }), ("a", new[] { "both", "bend" }));
            Assert.IsNull(result.Selected);
            Assert.AreEqual(2, result.Rejections.Count);
            Assert.AreEqual(("z", "bend", Condition.TurnRadius), result.Rejections[0]);
            Assert.AreEqual(("a", "both", Condition.Width), result.Rejections[1]);
        }

        [Test]
        public void CargoIsCheckedBeforeGeometry()
        {
            var unknown = Choose(null, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Outcome);
            var invalid = Choose((CargoFit.Feature)9, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Outcome);
            var missing = Choose(CargoFit.Feature.Refrigeration, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Outcome);
            var ok = Choose(Pallets | CargoFit.Feature.Refrigeration, 3000, 8000, Segments,
                new[] { ("r", new[] { "gate" }) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, ok.Status);
            Assert.AreEqual(("r", 1000L), ok.Outcome.Selected);
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            var route = ("r", new[] { "gate" });
            Assert.Throws<ArgumentException>(() => Run());
            Assert.Throws<ArgumentException>(() => Run(route, route));
            Assert.Throws<ArgumentException>(() => Run((" ", route.Item2)));
            Assert.Throws<ArgumentException>(() => Run(("r", null)));
            Assert.Throws<ArgumentException>(() => Run(("r", Array.Empty<string>())));
            Assert.Throws<ArgumentException>(() => Run(("r", new[] { "both", "GATE" })));
            Assert.Throws<ArgumentException>(() => Choose(Pallets, 1, 1,
                new[] { Segments[0], Segments[0] }, new[] { route }));
            Assert.Throws<ArgumentException>(() => Choose(Pallets, 1, 1, null, new[] { route }));
            Assert.Throws<ArgumentException>(() => Choose(Pallets, 1, 1, Segments, null));
        }

        [Test]
        public void InvalidDimensions()
        {
            var routes = new[] { ("r", new[] { "gate" }) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Pallets, 0, 1, Segments, routes));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Pallets, 1, -1, Segments, routes));
            foreach (var bad in new[] { ("gate", 0L, 1, 1), ("gate", 1L, -1, 1),
                ("gate", 1L, 1, 0), (" ", 1L, 1, 1) })
                Assert.Throws<ArgumentException>(() => Choose(Pallets, 1, 1, new[] { bad }, routes));
        }

        [Test]
        public void LengthLimitAlsoCheckedAfterFailure()
        {
            var segments = new[] { ("max", long.MaxValue, 1, 1), ("extra", 1L, 1, 1) };
            Assert.AreEqual(("r", long.MaxValue), Choose(Pallets, 1, 1, segments,
                new[] { ("r", new[] { "max" }) }).Outcome.Selected);
            Assert.Throws<ArgumentException>(() => Choose(Pallets, 2, 1, segments,
                new[] { ("r", new[] { "max", "extra" }) }));
        }
    }
}
