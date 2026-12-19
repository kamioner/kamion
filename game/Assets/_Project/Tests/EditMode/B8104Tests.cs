using Game.Gameplay;
using NUnit.Framework;
using C = Game.Gameplay.OrchardCrownClearance;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE synthetic contract dimensions in mm.
    public sealed class B8104Tests
    {
        static readonly (string, long, long, long)[] Roof = { ("roof", 0, 10, 100) };
        static readonly (string, long, long, long, long)[] Load = { ("p", 0, 10, 10, 80) };

        [Test]
        public void GatePrecedesValidation()
        {
            foreach (F? f in new F?[] { null, (F)128, F.None, F.Refrigeration })
            {
                var r = C.Evaluate(f, null, null);
                Assert.IsTrue(r.Status == (f == F.None || f == F.Refrigeration
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
                Assert.IsTrue(r.Result == null && r.Pallets == null);
            }
        }

        [Test]
        public void MiddleBeamAndTouchingNeighbours()
        {
            var roof = new[] { ("left", 0L, 4L, 100L), ("beam", 4L, 6L, 85L), ("right", 6L, 10L, 110L) };
            var r = C.Evaluate(F.Pallets | F.Refrigeration, roof,
                new[] { ("z", 0L, 4L, 10L, 80L), ("a", 6L, 10L, 10L, 80L), ("m", 1L, 9L, 10L, 80L) });
            Assert.IsTrue(r.Status == CargoFit.Verdict.Compatible && r.Result == C.Outcome.Blocked);
            Assert.IsTrue(r.Pallets.Count == 3);
            Assert.IsTrue(r.Pallets[0].PalletId == "z" && r.Pallets[0].MarginMm == 10);
            Assert.IsTrue(r.Pallets[1].PalletId == "a" && r.Pallets[1].MarginMm == 20);
            Assert.IsTrue(r.Pallets[2].MarginMm == -5 && r.Pallets[2].LimitingSegmentId == "beam");
        }

        [Test]
        public void ZeroFitsAndOrdinalTieRepeatsWithoutMutation()
        {
            var roof = new[] { ("Z", 5L, 10L, 90L), ("a", 0L, 5L, 90L) };
            for (int i = 0; i < 2; i++)
            {
                var r = C.Evaluate(F.Pallets, roof, Load);
                Assert.IsTrue(r.Result == C.Outcome.Fits);
                Assert.IsTrue(r.Pallets[0].MarginMm == 0 && r.Pallets[0].LimitingSegmentId == "Z");
                Assert.IsTrue(roof[0].Item1 == "Z" && Load[0].Item4 == 10);
            }
        }

        [Test]
        public void GapIsLocal()
        {
            var r = C.Evaluate(F.Pallets, new[] { ("l", 0L, 4L, 100L), ("r", 5L, 10L, 100L) },
                new[] { Load[0], ("q", 5L, 10L, 10L, 80L) });
            Assert.IsTrue(r.Result == C.Outcome.MissingProfile);
            Assert.IsTrue(r.Pallets[0].MarginMm == null && r.Pallets[0].LimitingSegmentId == null);
            Assert.IsTrue(r.Pallets[1].MarginMm == 10);
            Assert.IsTrue(C.Evaluate(F.Pallets, new[] { ("s", 10L, 11L, 100L) }, Load).Result == C.Outcome.MissingProfile);
            Assert.IsTrue(C.Evaluate(F.Pallets, new[] { ("s", 0L, 9L, 100L) }, Load).Result == C.Outcome.MissingProfile);
        }

        [Test]
        public void InvalidDefinitions()
        {
            const C.Outcome bad = C.Outcome.InvalidData;
            Assert.IsTrue(C.Evaluate(F.Pallets, null, Load).Result == bad);
            Assert.IsTrue(C.Evaluate(F.Pallets, Roof, null).Result == bad);
            Assert.IsTrue(C.Evaluate(F.Pallets, Roof, new[] { Load[0], Load[0] }).Result == bad);
            foreach (var s in new[] { ("roof", 10L, 11L, 1L), ("x", 9L, 11L, 1L),
                (" ", 10L, 11L, 1L), ("x", 10L, 10L, 1L), ("x", 10L, 11L, 0L) })
                Assert.IsTrue(C.Evaluate(F.Pallets, new[] { Roof[0], s }, Load).Result == bad);
            foreach (var p in new[] { ("", 0L, 1L, 0L, 1L), ("q", -1L, 1L, 0L, 1L),
                ("q", 1L, 1L, 0L, 1L), ("q", 0L, 1L, -1L, 1L), ("q", 0L, 1L, 0L, 0L),
                ("q", 0L, 1L, long.MaxValue, 1L) })
            {
                var r = C.Evaluate(F.Pallets, Roof, new[] { Load[0], p });
                Assert.IsTrue(r.Result == bad && r.Pallets == null);
            }
        }

        [Test]
        public void MaximumHeightIsValid()
        {
            var r = C.Evaluate(F.Pallets, new[] { ("top", 0L, long.MaxValue, long.MaxValue) }, Load);
            Assert.IsTrue(r.Pallets[0].MarginMm == long.MaxValue - 90);
            Assert.IsTrue(r.Pallets[0].LimitingSegmentId == "top");
        }
    }
}
