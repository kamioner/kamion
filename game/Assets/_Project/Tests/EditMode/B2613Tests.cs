using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DairyRefusal;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample delivery and decision data.
    public class B2613Tests
    {
        private const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        private static readonly (string, int)[] Delivery = { ("ser", 4), ("mleko", 12) };
        private static readonly (string, int, int, string)[] Decisions =
        {
            ("mleko", 6, 1, "wyciek"),
            ("mleko", 1, 1, "wyciek"),
            ("mleko", 0, 1, "termin")
        };

        [Test]
        public void EquipmentGatesReconciliation()
        {
            foreach (var sample in new (CargoFit.Feature? declared, CargoFit.Verdict fit, Outcome status)[]
            {
                (null, CargoFit.Verdict.Unknown, Outcome.Unknown),
                (CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible, Outcome.Incompatible),
                (Full, CargoFit.Verdict.Compatible, Outcome.Reconciled)
            })
            {
                Assert.AreEqual(sample.fit, CargoFit.Check(Full, sample.declared).Status);
                var result = Reconcile(sample.declared, Delivery, Decisions);
                Assert.AreEqual(sample.status, result.Status);
                Assert.AreEqual(sample.status == Outcome.Reconciled ? 2 : 0, result.Lines.Count);
            }
        }

        [Test]
        public void PartialDecisionKeepsReasonsSeparateFromUndecided()
        {
            var result = Reconcile(Full, Delivery, Decisions);
            Assert.AreEqual(Outcome.Reconciled, result.Status);
            var milk = result.Lines[0];
            Assert.AreEqual(("mleko", 7, 3, 2), (milk.Id, milk.Accepted, milk.Returned, milk.Undecided));
            Assert.AreEqual(2, milk.ReturnsByReason.Count);
            Assert.AreEqual(2, milk.ReturnsByReason["wyciek"]);
            Assert.AreEqual(1, milk.ReturnsByReason["termin"]);
            var cheese = result.Lines[1];
            Assert.AreEqual(("ser", 0, 0, 4), (cheese.Id, cheese.Accepted, cheese.Returned, cheese.Undecided));
            Assert.AreEqual(0, cheese.ReturnsByReason.Count);
        }

        [Test]
        public void InvalidDataNeverProducesPartialResults()
        {
            Assert.AreEqual(Outcome.InvalidInput, Reconcile(Full, null, Decisions).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reconcile(Full, Delivery, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reconcile(Full, new[] { ("mleko", 0) }, Decisions).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reconcile(Full, new[] { ("mleko", 12), ("mleko", 2) }, Decisions).Status);
            foreach (var bad in new (string, int, int, string)[]
            {
                ("Ser", 1, 0, null), ("ser", -1, 0, null), ("ser", 0, -1, "termin"),
                ("ser", 0, 1, " "), ("ser", 1, 0, "termin"), ("ser", 2, 2, "termin")
            })
            {
                var result = Reconcile(Full, Delivery, new[] { ("ser", 1, 0, (string)null), bad });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.AreEqual(0, result.Lines.Count);
            }
        }

        [Test]
        public void MaximumQuantityCannotWrap()
        {
            var delivery = new[] { ("ser", int.MaxValue) };
            var exact = Reconcile(Full, delivery, new[] { ("ser", int.MaxValue - 1, 1, "termin") });
            Assert.AreEqual(Outcome.Reconciled, exact.Status);
            Assert.AreEqual(0, exact.Lines[0].Undecided);
            Assert.AreEqual(Outcome.InvalidInput,
                Reconcile(Full, delivery, new[] { ("ser", int.MaxValue, 1, "termin") }).Status);
        }
    }
}
