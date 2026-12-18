using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BookCartons;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic editions and carton specifications.
    public class B6410Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Carton Standard = new Carton("S", 100, 1100, 8, 3);

        [Test]
        public void GrossLimitAndPartialLastCarton()
        {
            var result = Pack(Pallets | CargoFit.Feature.Refrigeration, "E", 11, 200,
                new[] { new Carton("Light", 1, 2000, 3, 5), Standard });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Packed, result.Status);
            var plan = result.Packing.Value;
            Assert.AreEqual("S", plan.CartonId);
            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual(300L, plan.TotalTareG);
            Assert.AreEqual(300, plan.LastGrossG);
        }

        [Test]
        public void CopyLimitAndExactMultiple()
        {
            var plan = Pack(Pallets, "E", 16, 50, new[] { Standard }).Packing.Value;
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(500, plan.LastGrossG);
        }

        [Test]
        public void TareConsumesGrossLimit()
        {
            var result = Pack(Pallets, "E", 1, 1, new[] { new Carton("A", 100, 100, 1, 1) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Packing);
        }

        [Test]
        public void InsufficientStockFallsBackWithoutMixing()
        {
            var large = new Carton("L", 100, 2100, 10, 1);
            var empty = new Carton("XL", 100, 4100, 20, 0);
            var plan = Pack(Pallets, "E", 11, 200, new[] { large, empty, Standard }).Packing.Value;
            Assert.AreEqual("S", plan.CartonId);
            Assert.AreEqual(3, plan.Count);
            var result = Pack(Pallets, "E", 11, 200, new[] { large, new Carton("B", 1, 201, 1, 1) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Packing);
            Assert.AreEqual(Outcome.Infeasible, Pack(Pallets, "E", 1, 1, new Carton[0]).Status);
        }

        [Test]
        public void TareThenOrdinalIdIsRepeatable()
        {
            var lower = new Carton("a", 50, 1050, 5, 3);
            var upper = new Carton("Z", 50, 1050, 5, 3);
            var heavy = new Carton("A", 100, 1100, 5, 3);
            var input = new[] { lower, upper, heavy };
            foreach (var boxes in new[] { input, input, new[] { heavy, upper, lower } })
            {
                var plan = Pack(Pallets, "E", 11, 200, boxes).Packing.Value;
                Assert.AreEqual("Z", plan.CartonId);
                Assert.AreEqual(150L, plan.TotalTareG);
            }
            Assert.AreEqual(lower, input[0]);
            Assert.AreEqual(upper, input[1]);
            Assert.AreEqual(heavy, input[2]);
        }

        [Test]
        public void InvalidDataCannotLeaveAPartialPlan()
        {
            foreach (var bad in new[] {
                Standard, new Carton("S", 1, 2, 1, 1), default(Carton),
                new Carton(" ", 1, 2, 1, 1), new Carton("X", -1, 2, 1, 1),
                new Carton("X", 1, 0, 1, 1), new Carton("X", 1, 2, 0, 1),
                new Carton("X", 1, 2, 1, -1) })
            {
                var result = Pack(Pallets, "E", 1, 1, new[] { Standard, bad });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.IsNull(result.Packing);
            }
            var boxes = new[] { Standard };
            Assert.AreEqual(Outcome.InvalidInput, Pack(Pallets, null, 1, 1, boxes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Pack(Pallets, "E", 0, 1, boxes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Pack(Pallets, "E", 1, 0, boxes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Pack(Pallets, "E", 1, 1, null).Status);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Pack(feature, null, 0, 0, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Verdict);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Packing);
            }
        }

        [Test]
        public void MaximumCountAndWideTare()
        {
            const int max = int.MaxValue;
            var box = new Carton("M", max - 1, max, max, max);
            var plan = Pack(Pallets, "E", max, 1, new[] { box }).Packing.Value;
            Assert.AreEqual(max, plan.Count);
            Assert.AreEqual((long)max * (max - 1), plan.TotalTareG);
            Assert.AreEqual(max, plan.LastGrossG);
        }
    }
}
