using NUnit.Framework;
using static Game.Gameplay.GlazingRackGate;

namespace Game.Tests
{
    // WORKING_VALUE — fikcyjne wymiary w mm.
    public sealed class B9007Tests
    {
        private static void Expect(Result result, Status state, string id, long width, long height)
        {
            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.GateId, Is.EqualTo(id));
            Assert.That(result.MissingWidthMm, Is.EqualTo(width));
            Assert.That(result.MissingHeightMm, Is.EqualTo(height));
        }

        [Test]
        public void FirstBlockedGateInRouteOrderReportsBothDeficits()
        {
            var route = new[] { new Gate("B", 2700, 4000), new Gate("Z", 2560, 3870), new Gate("A", 2000, 3000) };
            Expect(Check(route, 2400, 3800, 100, 150), Status.Blocked, "Z", 40, 80);
        }

        [Test]
        public void ExactFitOnBothAxesIsClear()
        {
            Expect(Check(new[] { new Gate("G", 2600, 3950) }, 2400, 3800, 100, 150), Status.Clear, null, 0, 0);
        }

        [TestCase(2599, 4000, 1, 0)]
        [TestCase(2700, 3949, 0, 1)]
        public void SurplusOnOtherAxisDoesNotOffsetDeficit(int width, int height, int dx, int dy)
        {
            Expect(Check(new[] { new Gate("G", width, height) }, 2400, 3800, 100, 150), Status.Blocked, "G", dx, dy);
        }

        [Test]
        public void InvalidRouteOverridesEarlierBlockage()
        {
            var first = new Gate("G", 1, 1);
            Expect(Check(null, 2, 2, 0, 0), Status.InvalidInput, null, 0, 0);
            Expect(Check(new Gate[0], 2, 2, 0, 0), Status.InvalidInput, null, 0, 0);
            foreach (var bad in new[] { first, new Gate(null, 2, 2), new Gate(" ", 2, 2),
                         new Gate(" G", 2, 2), new Gate("X", 0, 2), new Gate("Y", 2, -1) })
                Expect(Check(new[] { first, bad }, 2, 2, 0, 0), Status.InvalidInput, null, 0, 0);
        }

        [TestCase(0, 1, 0, 0)]
        [TestCase(1, -1, 0, 0)]
        [TestCase(1, 1, -1, 0)]
        [TestCase(1, 1, 0, -1)]
        public void RejectsInvalidLoadOrClearance(int width, int height, int side, int top)
        {
            Expect(Check(new[] { new Gate("G", 2, 2) }, width, height, side, top), Status.InvalidInput, null, 0, 0);
        }

        [Test]
        public void MaximumInputsDoNotWrap()
        {
            const int m = int.MaxValue;
            Expect(Check(new[] { new Gate("G", 1, 1) }, m, m, m, m), Status.Blocked, "G", 6442450940L, 4294967293L);
        }

        [Test]
        public void RepeatedChecksPreserveRouteAndOrdinalIds()
        {
            var route = new[] { new Gate("z", 3, 3), new Gate("Z", 2, 1) };
            var before = (Gate[])route.Clone();
            for (int i = 0; i < 2; i++)
            {
                Expect(Check(route, 2, 2, 0, 0), Status.Blocked, "Z", 0, 1);
                Assert.That(route, Is.EqualTo(before));
            }
        }
    }
}
