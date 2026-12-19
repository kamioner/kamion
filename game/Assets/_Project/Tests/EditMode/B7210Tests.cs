using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsDetour;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic quantities and continuous simulation minutes.
    public class B7210Tests
    {
        private static readonly Part A = new Part("A", 3);
        private static readonly Part B = new Part("B", 2);
        private static readonly Part C = new Part("C", 1);
        private static Part[] Needs => new[] { A, B, C };

        private static Detour Via(string id, long last, params Part[] stock) => new Detour
        {
            Id = id, ToWarehouseMinutes = 4, OpenMinute = 1441, CloseMinute = 1446,
            ServiceMinutes = 5, ToWorkshopMinutes = last, Stock = stock
        };

        private static void CheckState(Status expected, params Detour[] routes)
        {
            var r = Choose(Feature.Pallets, 1435, 1450, Needs, routes);
            Assert.AreEqual(expected, r.State);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void WaitAcrossMidnightAndMeetBothLimits()
        {
            var options = new[] { Via("late", 5, A, B, C), Via("fast", 1, new Part("A", 999)),
                Via("exact", 4, B, C) };
            var r = Choose(Feature.Pallets | Feature.LooseBulk, 1435, 1450, Needs, options);
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(Status.Selected, r.State);
            Assert.AreEqual("exact", r.Result.Id);
            Assert.AreEqual(2, r.Result.CompletedLines);
            Assert.AreEqual(1439L, r.Result.WarehouseArrival);
            Assert.AreEqual(1441L, r.Result.ServiceStart);
            Assert.AreEqual(1446L, r.Result.ServiceEnd);
            Assert.AreEqual(1450L, r.Result.WorkshopArrival);
        }

        [Test]
        public void EarlierThenOrdinalRepeatableWithoutSortingInputs()
        {
            var routes = new[] { Via("A", 4, A), Via("a", 3, C), Via("Z", 3, B, new Part("A", 1)) };
            var needs = Needs;
            for (int i = 0; i < 2; i++)
            {
                var r = Choose(Feature.Pallets, 1435, 1450, needs, routes);
                Assert.AreEqual("Z", r.Result.Id);
                Assert.AreEqual(1449L, r.Result.WorkshopArrival);
                Assert.AreEqual("a", routes[1].Id);
                Assert.AreEqual("B", routes[2].Stock[0].Id);
                Assert.AreEqual(2L, needs[1].Units);
            }
            Assert.AreEqual("Z", Choose(Feature.Pallets, 1435, 1450, needs,
                new[] { routes[2], routes[1], routes[0] }).Result.Id);
        }

        [Test]
        public void LateOrClosedOrEmpty()
        {
            var closed = Via("closed", 0, A);
            closed.CloseMinute--;
            CheckState(Status.Infeasible, closed);
            CheckState(Status.Infeasible, Via("late", 5, A, B, C));
            CheckState(Status.Infeasible);
            closed.CloseMinute = 1450;
            Assert.AreEqual(1448L, Choose(Feature.Pallets, 1439, 1450, Needs,
                new[] { closed }).Result.WorkshopArrival);
        }

        [Test]
        public void PartialStocksNeverCombine()
        {
            CheckState(Status.NoBenefit, Via("one", 0, new Part("A", 2), new Part("X", 99)),
                Via("two", 0, new Part("A", 1), new Part("B", 0)));
            CheckState(Status.NoBenefit, Via("empty", 1));
            Assert.AreEqual(Status.NoBenefit, Choose(Feature.Pallets, 0, 1450,
                new Part[0], new[] { Via("full", 0, A) }).State);
        }

        [Test]
        public void CargoBeforeValidation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.Refrigeration })
            {
                var r = Choose(declaration, -1, -1, null, null);
                Assert.AreEqual(declaration == Feature.None || declaration == Feature.Refrigeration
                    ? Verdict.Incompatible : Verdict.Unknown, r.Fit);
                Assert.AreEqual(Status.CargoBlocked, r.State);
                Assert.IsNull(r.Result);
            }
        }

        [Test]
        public void InvalidDefinitionsEvenAfterWinner()
        {
            var good = Via("ok", 1, A);
            CheckState(Status.InvalidData, good, good);
            CheckState(Status.InvalidData, good, Via("late", 10, A, A));
            CheckState(Status.InvalidData, good, null);
            CheckState(Status.InvalidData, Via(" ", 1, A));
            CheckState(Status.InvalidData, Via("x", 1, new Part(null, 1)));
            CheckState(Status.InvalidData, Via("x", 1, new Part("A", -1)));
            CheckState(Status.InvalidData, Via("x", 1, null));
            foreach (var needs in new Part[][] { null, new[] { A, A }, new[] { new Part(" A", 1) },
                new[] { new Part("A", 0) } })
                Assert.AreEqual(Status.InvalidData, Choose(Feature.Pallets, 0, 1450, needs, new[] { good }).State);
            Assert.AreEqual(Status.InvalidData, Choose(Feature.Pallets, 0, 1450, Needs, null).State);
        }

        [Test]
        public void InvalidMinutesAndOverflowAtEveryLeg()
        {
            CheckState(Status.InvalidData, Via("x", -1, A));
            var d = Via("x", 0, A);
            d.OpenMinute = 1447;
            CheckState(Status.InvalidData, d);
            d.OpenMinute = -1;
            CheckState(Status.InvalidData, d);
            d.OpenMinute = 0;
            d.ServiceMinutes = -1;
            CheckState(Status.InvalidData, d);
            d.ServiceMinutes = long.MaxValue;
            CheckState(Status.InvalidData, d);
            d.ServiceMinutes = 0;
            d.ToWarehouseMinutes = -1;
            CheckState(Status.InvalidData, d);
            d.ToWarehouseMinutes = long.MaxValue;
            CheckState(Status.InvalidData, d);
            CheckState(Status.InvalidData, Via("x", long.MaxValue, A));
            Assert.AreEqual(Status.InvalidData, Choose(Feature.Pallets, -1, 0, Needs, new Detour[0]).State);
            Assert.AreEqual(Status.InvalidData, Choose(Feature.Pallets, 0, -1, Needs, new Detour[0]).State);
        }
    }
}
