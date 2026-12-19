using System;
using Game.Gameplay;
using NUnit.Framework;
using V = Game.Gameplay.DomeDetour.Variant;
using F = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic distances in mm and continuous simulation minutes.
    public class B6614Tests
    {
        private static DomeDetour.Plan? Pick(params V[] routes) =>
            DomeDetour.Choose(F.Pallets, routes, 1430, 1440, 1450, 5, 1460).Choice;

        [Test]
        public void RejectsShorterMissesAndWaitsAcrossMidnight()
        {
            var result = DomeDetour.Choose(F.Pallets | F.Refrigeration, new[]
            {
                new V("closed", 1000, 20, 0), new V("unfinished", 2000, 16, 0),
                new V("late", 3000, 2, 16), new V("ok", 4000, 3, 15),
                new V("faster", 4001, 10, 0)
            }, 1430, 1440, 1450, 5, 1460);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var plan = result.Choice.Value;
            Assert.AreEqual("ok", plan.Route.Id);
            Assert.AreEqual(4000, plan.Route.ExtraMm);
            Assert.AreEqual(1433, plan.ArrivalMinute);
            Assert.AreEqual(7, plan.WaitMinutes);
            Assert.AreEqual(1440, plan.PickupMinute);
            Assert.AreEqual(1445, plan.FinishedMinute);
            Assert.AreEqual(1460, plan.ReturnMinute);
        }

        [Test]
        public void MayFinishButCannotStartAtClosing()
        {
            Assert.AreEqual(1450, Pick(new V("edge", 0, 15, 10)).Value.FinishedMinute);
            Assert.IsNull(DomeDetour.Choose(F.Pallets, new[] { new V("x", 0, 10, 0) },
                0, 0, 10, 0, 10).Choice);
        }

        [Test]
        public void NoSolution()
        {
            Assert.IsNull(Pick());
            Assert.IsNull(Pick(new V("late", 0, 10, 16), new V("miss", 1, 16, 0)));
        }

        [Test]
        public void EarlierReturnThenOrdinalWithoutReordering()
        {
            var routes = new[] { new V("A", 5, 11, 0), new V("a", 5, 10, 0), new V("Z", 5, 10, 0) };
            var original = (V[])routes.Clone();
            Assert.AreEqual("Z", Pick(routes).Value.Route.Id);
            Assert.AreEqual("Z", Pick(routes).Value.Route.Id);
            CollectionAssert.AreEqual(original, routes);
            Array.Reverse(routes);
            Assert.AreEqual("Z", Pick(routes).Value.Route.Id);
        }

        [Test]
        public void CargoGatePrecedesRouting()
        {
            var missing = DomeDetour.Choose(null, null, 0, 0, 1, 0, 1);
            Assert.AreEqual(Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Choice);
            var unknown = DomeDetour.Choose((F)8, null, 0, 0, 1, 0, 1);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Choice);
            var empty = DomeDetour.Choose(F.None, null, 0, 0, 1, 0, 1);
            Assert.AreEqual(Verdict.Incompatible, empty.Status);
            Assert.IsNull(empty.Choice);
        }

        [Test]
        public void RejectsBadDefinitionsEvenAfterValidRoute()
        {
            var ok = new V("x", 0, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Pick(null));
            Assert.Throws<ArgumentException>(() => Pick(ok, new V("x", 1, 20, 0)));
            Assert.Throws<ArgumentException>(() => Pick(default(V)));
            Assert.Throws<ArgumentException>(() => Pick(new V(" ", 0, 0, 0)));
            Assert.Throws<ArgumentException>(() => Pick(new V("x", -1, 0, 0)));
            Assert.Throws<ArgumentException>(() => Pick(new V("x", 0, -1, 0)));
            Assert.Throws<ArgumentException>(() => Pick(new V("x", 0, 0, -1)));
            Assert.Throws<ArgumentException>(() => DomeDetour.Choose(F.Pallets, new[] { ok }, 0, 1, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => DomeDetour.Choose(F.Pallets, new[] { ok }, 0, 0, 1, -1, 1));
        }

        [Test]
        public void RejectsOverflowOnEachLegAndService()
        {
            Assert.Throws<ArgumentException>(() => Pick(new V("x", 0, long.MaxValue, 0)));
            Assert.Throws<ArgumentException>(() => Pick(new V("x", 0, long.MaxValue - 1430, 0)));
            Assert.Throws<ArgumentException>(() => Pick(new V("x", 0, 0, long.MaxValue)));
        }
    }
}
