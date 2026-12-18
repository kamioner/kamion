using System;
using Game.Gameplay;
using NUnit.Framework;
using Label = Game.Gameplay.LoomLabels.Label;

namespace Game.Tests.EditMode
{
    public class B5312Tests
    {
        // WORKING_VALUE
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Label A = new Label("A", "X");
        private static readonly Label B = new Label("B", "Y");

        [Test]
        public void CompletePlan()
        {
            var result = LoomLabels.Compare(Pallets | CargoFit.Feature.LooseBulk,
                new[] { A, B }, new[] { B, A });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Result.PlanFulfilled);
            Assert.IsEmpty(result.Result.Missing);
            Assert.IsEmpty(result.Result.Foreign);
            Assert.IsEmpty(result.Result.WrongAddress);
            Assert.IsEmpty(result.Result.Repeated);
        }

        [Test]
        public void SwapCannotBeRepairedByRescanning()
        {
            var first = new Label("B", "X");
            var second = new Label("A", "Y");
            var report = LoomLabels.Compare(Pallets, new[] { A, B },
                new[] { first, second, A, B, A }).Result;
            Assert.IsFalse(report.PlanFulfilled);
            CollectionAssert.AreEqual(new[] { (B, first), (A, second) }, report.WrongAddress);
            CollectionAssert.AreEqual(new[] { A, B, A }, report.Repeated);
            Assert.IsEmpty(report.Missing);
            Assert.IsEmpty(report.Foreign);
        }

        [Test]
        public void IndependentCategoriesAndStableOrder()
        {
            var extra = new Label("a", "X");
            var later = new Label("a", "Y");
            var wrong = new Label("B", "y");
            var c = new Label("C", "X");
            var plan = new[] { c, B, A };
            var scans = new[] { extra, wrong, later };
            for (int i = 0; i < 2; i++)
            {
                var report = LoomLabels.Compare(Pallets, plan, scans).Result;
                CollectionAssert.AreEqual(new[] { A, c }, report.Missing);
                CollectionAssert.AreEqual(new[] { extra }, report.Foreign);
                CollectionAssert.AreEqual(new[] { (B, wrong) }, report.WrongAddress);
                CollectionAssert.AreEqual(new[] { later }, report.Repeated);
            }
            CollectionAssert.AreEqual(new[] { c, B, A }, plan);
            CollectionAssert.AreEqual(new[] { extra, wrong, later }, scans);
        }

        [Test]
        public void NoReceipts()
        {
            var report = LoomLabels.Compare(Pallets, new[] { A }, Array.Empty<Label>()).Result;
            Assert.IsFalse(report.PlanFulfilled);
            CollectionAssert.AreEqual(new[] { A }, report.Missing);
        }

        [Test]
        public void FirstCorrectReceiptStands()
        {
            var later = new Label("A", "Y");
            var report = LoomLabels.Compare(Pallets, new[] { A }, new[] { A, later, B }).Result;
            Assert.IsTrue(report.PlanFulfilled);
            CollectionAssert.AreEqual(new[] { later }, report.Repeated);
            CollectionAssert.AreEqual(new[] { B }, report.Foreign);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (CargoFit.Feature? feature in new CargoFit.Feature?[]
                { null, (CargoFit.Feature)int.MaxValue, CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var result = LoomLabels.Compare(feature, null, null);
                var unknown = feature == null || feature == (CargoFit.Feature)int.MaxValue;
                Assert.AreEqual(unknown ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, result.Status);
                Assert.IsNull(result.Result);
            }
        }

        [Test]
        public void RejectInvalidDefinitionsAndScans()
        {
            var plan = new[] { A };
            Assert.Throws<ArgumentNullException>(() => LoomLabels.Compare(Pallets, null, plan));
            Assert.Throws<ArgumentNullException>(() => LoomLabels.Compare(Pallets, plan, null));
            Assert.Throws<ArgumentException>(() => LoomLabels.Compare(Pallets, Array.Empty<Label>(), plan));
            Assert.Throws<ArgumentException>(() => LoomLabels.Compare(Pallets, new[] { A, A }, plan));
            Assert.Throws<ArgumentException>(() => LoomLabels.Compare(Pallets, new[] { A, new Label("A", "Y") }, plan));
            foreach (var bad in new[] { default(Label), new Label("", "X"), new Label(" A", "X"),
                new Label("A", " "), new Label("A", "X ") })
            {
                Assert.Throws<ArgumentException>(() => LoomLabels.Compare(Pallets, new[] { bad }, plan));
                Assert.Throws<ArgumentException>(() => LoomLabels.Compare(Pallets, plan, new[] { A, bad }));
            }
        }
    }
}
