using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FossilTourBases;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses and capacities in grams.
    public class B6104Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Base Single(long mass, long mount, long limit) =>
            new Base("A", new[] { new Specimen("S", mass, mount) }, new[] { new Support("P", limit) });

        [Test]
        public void IndependentBasesAndExactLimit()
        {
            var stand = new Base("Z", new[] { new Specimen("a", 9, 1), new Specimen("A", 8, 2) },
                new[] { new Support("P", 10), new Support("Q", 11) });
            var r = Check(Pallets | CargoFit.Feature.LooseBulk, new[] { stand, Single(7, 0, 7) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Feasible, r.Status);
            Assert.AreEqual(2, r.Loads.Count);
            Assert.AreEqual("Z", r.Loads[0].BaseId);
            Assert.AreEqual(20L, r.Loads[0].TotalG);
            Assert.AreEqual(2, r.Loads[0].SupportCount);
            Assert.AreEqual(0, r.Loads[0].OverloadedIds.Count);
            Assert.AreEqual(7L, r.Loads[1].TotalG);
        }

        [Test]
        public void OneThirdOverAndRepeatableOrder()
        {
            var points = new[] { new Support("Z", 10), new Support("B", 11), new Support("A", 9) };
            var items = new[] { new Specimen("F", 30, 1) };
            var input = new[] { new Base("Z", items, points), Single(2, 0, 2) };
            for (int i = 0; i < 2; i++)
            {
                var r = Check(Pallets, input);
                Assert.AreEqual(Outcome.Overloaded, r.Status);
                Assert.AreEqual(31L, r.Loads[0].TotalG);
                Assert.AreEqual(3, r.Loads[0].SupportCount);
                Assert.AreEqual(2, r.Loads[0].OverloadedIds.Count);
                Assert.AreEqual("Z", r.Loads[0].OverloadedIds[0]);
                Assert.AreEqual("A", r.Loads[0].OverloadedIds[1]);
                Assert.AreEqual(0, r.Loads[1].OverloadedIds.Count);
            }
            Assert.AreEqual("Z", input[0].Id);
            Assert.AreEqual("Z", points[0].Id);
            Assert.AreEqual(1L, items[0].MountG);
        }

        [Test]
        public void ExtremeFractionWithoutLimitMultiplication()
        {
            var stand = new Base("A", new[] { new Specimen("S", long.MaxValue, 0) },
                new[] { new Support("P", long.MaxValue / 2), new Support("Q", long.MaxValue) });
            var r = Check(Pallets, new[] { stand });
            Assert.AreEqual(Outcome.Overloaded, r.Status);
            Assert.AreEqual(1, r.Loads[0].OverloadedIds.Count);
            Assert.AreEqual("P", r.Loads[0].OverloadedIds[0]);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var r = Check(feature, null);
                var unknown = feature == null || feature == (CargoFit.Feature)8;
                Assert.AreEqual(unknown ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, r.Fit);
                Assert.IsNull(r.Status);
                Assert.IsNull(r.Loads);
            }
        }

        static void Invalid(params Base[] bases)
        {
            var r = Check(Pallets, bases);
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.IsNull(r.Loads);
        }

        [Test]
        public void MissingAndDuplicateDefinitions()
        {
            var a = Single(1, 0, 0);
            Invalid(null);
            Invalid();
            Invalid(new Base(" ", a.Specimens, a.Supports));
            Invalid(new Base("A", null, a.Supports));
            Invalid(new Base("A", a.Specimens, null));
            Invalid(new Base("A", a.Specimens, new Support[0]));
            Invalid(new Base("A", new[] { new Specimen(null, 1, 0) }, a.Supports));
            Invalid(new Base("A", a.Specimens, new[] { new Support("", 1) }));
            Invalid(a, new Base("A", new Specimen[0], a.Supports));
            Invalid(a, new Base("B", a.Specimens, a.Supports));
            Invalid(new Base("A", a.Specimens, new[] { new Support("P", 1), new Support("P", 2) }));
        }

        [Test]
        public void RangesAndOverflow()
        {
            Invalid(Single(0, 0, 1));
            Invalid(Single(-1, 0, 1));
            Invalid(Single(1, -1, 1));
            Invalid(Single(1, 0, -1));
            Invalid(Single(long.MaxValue, 1, long.MaxValue));
            Invalid(new Base("A", new[] { new Specimen("S", long.MaxValue, 0), new Specimen("T", 1, 0) },
                new[] { new Support("P", 1) }));
            Assert.AreEqual(Outcome.Overloaded, Check(Pallets, new[] { Single(1, 0, 0) }).Status);
            Assert.AreEqual(Outcome.Feasible, Check(Pallets, new[] { Single(long.MaxValue, 0, long.MaxValue) }).Status);
        }
    }
}
