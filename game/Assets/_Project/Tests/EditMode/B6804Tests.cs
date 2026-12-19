using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryPickupOrder;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional simulation minutes.
    public class B6804Tests
    {
        private const F Both = F.Pallets | F.Refrigeration;
        private static Stop A => new Stop("A", 110, 3, 113);
        private static Stop B => new Stop("B", 0, 5, 122);
        private static Stop S => new Stop("S", 0, 2, 130);
        private static long?[,] Roads() => new long?[,]
        {
            { 0, 2, 1, null },
            { null, 0, 4, 7 },
            { null, 2, 0, 6 },
            { null, null, null, 0 }
        };

        [Test]
        public void EarlierUnloadWithWaitingAndInclusiveFinish()
        {
            var r = Compare(Both, "D", 100, A, B, S, Roads());
            Assert.AreEqual(Outcome.Selected, r.Status);
            Assert.AreEqual(0, r.Missing.Count);
            Assert.AreEqual(true, r.AB.Feasible);
            Assert.AreEqual(102L, r.AB.Visits[0].ArrivalMinute);
            Assert.AreEqual(8L, r.AB.Visits[0].WaitMinutes);
            Assert.AreEqual(113L, r.AB.Visits[0].FinishMinute);
            Assert.AreEqual(122L, r.AB.Visits[1].FinishMinute);
            Assert.AreEqual(130L, r.AB.UnloadedMinute);
            Assert.AreEqual(2L, r.BA.Visits[1].WaitMinutes);
            Assert.AreEqual(122L, r.BA.UnloadedMinute);
            Assert.AreEqual(r.BA, r.Best);
        }

        [Test]
        public void FasterRouteMissesPickup()
        {
            var m = Roads();
            m[2, 1] = 5;
            var r = Compare(Both, "D", 100, A, B, S, m);
            Assert.AreEqual(1L, r.BA.Visits[1].LateMinutes);
            Assert.AreEqual(123L, r.BA.UnloadedMinute);
            Assert.AreEqual(r.AB, r.Best);
        }

        [Test]
        public void BothLateAtSorting()
        {
            var r = Compare(Both, "D", 100, A, B, new Stop("S", 0, 2, 121), Roads());
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual(null, r.Best);
            Assert.AreEqual(9L, r.AB.Visits[2].LateMinutes);
            Assert.AreEqual(1L, r.BA.Visits[2].LateMinutes);
        }

        [Test]
        public void MissingDirectedLegKeepsPrefix()
        {
            var m = Roads();
            m[2, 1] = null;
            var r = Compare(Both, "D", 100, A, B, S, m);
            Assert.AreEqual(("B", "A"), r.BA.MissingLeg);
            Assert.AreEqual(1, r.BA.Visits.Count);
            Assert.AreEqual(null, r.BA.UnloadedMinute);
            Assert.AreEqual(r.AB, r.Best);
            m[2, 3] = null;
            Assert.AreEqual(Outcome.Infeasible, Compare(Both, "D", 100, A, B, S, m).Status);
        }

        [Test]
        public void OrdinalTieAfterMidnightIsRepeatable()
        {
            var m = Roads();
            var a = new Stop("a", 0, 1, 1500);
            var b = new Stop("Z", 0, 1, 1500);
            var s = new Stop("S", 1500, 1, 1501);
            for (int i = 0; i < 2; i++)
            {
                var r = Compare(Both | F.LooseBulk, "D", 1439, a, b, s, m);
                Assert.AreEqual(1501L, r.AB.UnloadedMinute);
                Assert.AreEqual(1501L, r.BA.UnloadedMinute);
                Assert.AreEqual("Z", r.Best.FirstId);
                Assert.AreEqual("a", r.Best.SecondId);
                Assert.AreEqual(1440L, r.Best.Visits[0].ArrivalMinute);
            }
            CollectionAssert.AreEqual(Roads(), m);
        }

        private static void Blocked(F? declared, Outcome expected, params F[] missing)
        {
            var r = Compare(declared, null, -1, default, default, default, null);
            Assert.AreEqual(expected, r.Status);
            CollectionAssert.AreEqual(missing, r.Missing);
            Assert.AreEqual(null, r.AB);
            Assert.AreEqual(null, r.BA);
            Assert.AreEqual(null, r.Best);
        }

        [Test]
        public void UnknownDeclaration()
        {
            Blocked(null, Outcome.Unknown);
            Blocked((F)8, Outcome.Unknown);
        }

        [Test]
        public void MissingRefrigeration() => Blocked(F.Pallets, Outcome.Incompatible, F.Refrigeration);

        [Test]
        public void MissingPallets() => Blocked(F.Refrigeration, Outcome.Incompatible, F.Pallets);

        [Test]
        public void EmptyDeclaration() => Blocked(F.None, Outcome.Incompatible, F.Pallets, F.Refrigeration);

        private static void Invalid(Result r)
        {
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.AreEqual(null, r.AB);
            Assert.AreEqual(null, r.BA);
            Assert.AreEqual(null, r.Best);
        }

        [Test]
        public void InvalidIdsAndWindows()
        {
            foreach (string id in new[] { null, " ", " A", "A\nA", "B", "D", "S" })
                Invalid(Compare(Both, "D", 100, new Stop(id, 0, 1, 120), B, S, Roads()));
            Invalid(Compare(Both, "D", -1, A, B, S, Roads()));
            Invalid(Compare(Both, "D", 0, new Stop("A", -1, 1, 1), B, S, Roads()));
            Invalid(Compare(Both, "D", 0, new Stop("A", 0, 0, 1), B, S, Roads()));
            Invalid(Compare(Both, "D", 0, new Stop("A", 1, 1, 1), B, S, Roads()));
        }

        [Test]
        public void InvalidMatrixAndOverflow()
        {
            Invalid(Compare(Both, "D", 0, A, B, S, null));
            Invalid(Compare(Both, "D", 0, A, B, S, new long?[4, 3]));
            var m = Roads();
            m[2, 1] = -1;
            Invalid(Compare(Both, "D", 100, A, B, S, m));
            m[2, 1] = long.MaxValue;
            Invalid(Compare(Both, "D", 100, A, B, S, m));
            Invalid(Compare(Both, "D", 100, A, B, new Stop("S", 0, long.MaxValue, long.MaxValue), Roads()));
        }
    }
}
