using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoTatamiDensity;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament inventory and limits.
    public class B10501Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Area Field = new Area("A", 1, 30, 40, 100, 120);

        [Test]
        public void SortsOrdinallyAndSeparatesDamageFromRangeAndSurplus()
        {
            var result = Allocate(Pallets, new[] { Field }, new[]
            {
                new Mat("a", 35, 110), new Mat("Z", 30, 100), new Mat("D", 41, 121, true),
                new Mat("4", 40, 121), new Mat("3", 35, 99), new Mat("2", 41, 100),
                new Mat("1", 29, 100), new Mat("B", 35, 110, true)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Covered, result.State);
            Assert.AreEqual(1, result.Results.Count);
            var row = result.Results[0];
            Assert.AreEqual("A", row.AreaId);
            Assert.AreEqual(0, row.Missing);
            CollectionAssert.AreEqual(new[] { "Z" }, row.Assigned);
            CollectionAssert.AreEqual(new[] { "B", "D" }, row.Damaged);
            CollectionAssert.AreEqual(new[] { "1", "2", "3", "4" }, row.OutOfRange);
        }

        [Test]
        public void UpperDensityAndThicknessCoverDemand()
        {
            var result = Allocate(Pallets, new[] { Field }, new[] { new Mat("M", 40, 120) });
            Assert.AreEqual(Status.Covered, result.State);
            CollectionAssert.AreEqual(new[] { "M" }, result.Results[0].Assigned);
            Assert.AreEqual(0, result.Results[0].Missing);
        }

        [Test]
        public void ReassignsAcrossThreeFieldsRepeatablyWithoutSortingInputs()
        {
            var areas = new[] { new Area("C", 1, 30, 30, 100, 100),
                new Area("B", 1, 40, 50, 100, 100), Field };
            var mats = new[] { new Mat("3", 50, 100), new Mat("2", 40, 100), new Mat("1", 30, 100) };
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Allocate(Pallets, areas, mats);
                Assert.AreEqual(Status.Covered, result.State);
                Assert.AreEqual("A", result.Results[0].AreaId);
                CollectionAssert.AreEqual(new[] { "2" }, result.Results[0].Assigned);
                CollectionAssert.AreEqual(new[] { "3" }, result.Results[1].Assigned);
                CollectionAssert.AreEqual(new[] { "1" }, result.Results[2].Assigned);
                CollectionAssert.AreEqual(new[] { "2", "3" }, result.Results[2].OutOfRange);
                Assert.AreEqual("C", areas[0].Id);
                Assert.AreEqual("3", mats[0].Id);
            }
        }

        [Test]
        public void ShortageDoesNotReuseMatsOrOverflow()
        {
            var result = Allocate(Pallets, new[] { Field, new Area("B", int.MaxValue, 30, 40, 100, 120) },
                new[] { new Mat("M", 35, 110), new Mat("N", 35, 110, true) });
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.AreEqual(0, result.Results[0].Missing);
            Assert.AreEqual(int.MaxValue, result.Results[1].Missing);
            Assert.AreEqual(0, result.Results[1].Assigned.Count);
            CollectionAssert.AreEqual(new[] { "N" }, result.Results[1].Damaged);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Blocked, unknown.State);
            Assert.IsNull(unknown.Results);
            var denied = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Verdict);
            Assert.AreEqual(Status.Blocked, denied.State);
            Assert.IsNull(denied.Results);
        }

        [Test]
        public void InvalidInputHasNoPartialResult()
        {
            var fields = new[] { Field };
            var mat = new Mat("M", 35, 110);
            var stock = new[] { mat };
            Invalid(null, stock);
            Invalid(fields, null);
            Invalid(new Area[0], stock);
            Invalid(new[] { Field, Field }, stock);
            Invalid(new[] { new Area(" ", 1, 30, 40, 100, 120) }, stock);
            Invalid(new[] { new Area("B", -1, 30, 40, 100, 120) }, stock);
            Invalid(new[] { new Area("B", 1, 41, 40, 100, 120) }, stock);
            Invalid(new[] { new Area("B", 1, 30, 40, 121, 120) }, stock);
            Invalid(fields, new[] { mat, mat });
            Invalid(fields, new[] { new Mat(null, 35, 110) });
            Invalid(fields, new[] { new Mat("M", 0, 110) });
            Invalid(fields, new[] { new Mat("M", 35, -1, true) });
        }

        static void Invalid(Area[] fields, Mat[] stock)
        {
            var result = Allocate(Pallets, fields, stock);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.Results);
        }
    }
}
