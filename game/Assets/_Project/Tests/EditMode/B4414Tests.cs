using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CeramicCredit;

namespace Game.Tests.EditMode
{
    public class B4414Tests
    {
        // WORKING_VALUE: synthetic invoice and approvals, amounts in PLN grosze.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Check(Status state, long? amount, Line[] invoice, params string[] ids)
        {
            var result = Quote(Pallets, invoice, ids);
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(amount, result.CreditGrosze);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual((Status.Unknown, (long?)null), Quote(null, null, null));
            Assert.AreEqual((Status.Incompatible, (long?)null), Quote(CargoFit.Feature.None, null, null));
            Check(Status.InvalidData, null, null);
        }

        [Test]
        public void RemainderUsesAllCartonsInOrdinalOrder()
        {
            var ids = new[] { "a", "Z", "A" };
            var invoice = new[] { new Line("1", 100, 5, ids) };
            Check(Status.Quoted, 98, invoice, "Z");
            Check(Status.Quoted, 98, invoice, "A");
            Check(Status.Quoted, 99, invoice, "a");
            CollectionAssert.AreEqual(new[] { "a", "Z", "A" }, ids);
        }

        [Test]
        public void PermutationsAndRepeatedApprovalsPreserveCredit()
        {
            var first = new Line("1", 100, 5, new[] { "a", "Z", "A" });
            var second = new Line("2", 70, 1, new[] { "y", "x" });
            var invoice = new[] { first, second };
            var approvals = new[] { "x", "a", "x" };
            Check(Status.Quoted, 168, invoice, approvals);
            Check(Status.Quoted, 168, new[] { second, new Line("1", 100, 5, new[] { "A", "a", "Z" }) }, "a", "x");
            Check(Status.Quoted, 3 * 100 - 5 + 2 * 70 - 1, invoice, "Z", "x", "A", "y", "a");
            CollectionAssert.AreEqual(new[] { "x", "a", "x" }, approvals);
            Assert.AreEqual("1", invoice[0].Id);
        }

        [Test]
        public void MissingCartonIsDistinctFromZeroAndInvalidInput()
        {
            var invoice = new[] { new Line("1", 50, 50, new[] { "x" }) };
            Check(Status.Quoted, 0, invoice);
            Check(Status.Quoted, 0, invoice, "x");
            Check(Status.NoMatch, null, invoice, "x", "X");
            Check(Status.InvalidData, null, invoice, " ");
            Check(Status.InvalidData, null, invoice, (string[])null);
        }

        [Test]
        public void RejectsDuplicateDefinitionsAndEmptyIds()
        {
            var line = new Line("1", 10, 0, new[] { "x" });
            Check(Status.InvalidData, null, new[] { line, new Line("1", 10, 0, new[] { "y" }) });
            Check(Status.InvalidData, null, new[] { line, new Line("2", 10, 0, new[] { "x" }) });
            Check(Status.InvalidData, null, new[] { new Line("1", 10, 0, new[] { "x", "x" }) });
            Check(Status.InvalidData, null, new[] { new Line("", 10, 0, new[] { "x" }) });
            Check(Status.InvalidData, null, new[] { new Line("1", 10, 0, new[] { " " }) });
        }

        [Test]
        public void RejectsInvalidAmountsAndMissingDefinitions()
        {
            var ids = new[] { "x", "y" };
            Check(Status.InvalidData, null, new Line[0]);
            Check(Status.InvalidData, null, new[] { new Line("1", 1, 0, null) });
            Check(Status.InvalidData, null, new[] { new Line("1", 1, 0, new string[0]) });
            Check(Status.InvalidData, null, new[] { new Line("1", -1, 0, ids) });
            Check(Status.InvalidData, null, new[] { new Line("1", 1, -1, ids) });
            Check(Status.InvalidData, null, new[] { new Line("1", 1, 3, ids) });
        }

        [Test]
        public void ChecksNetInvoiceEvenForPartialReturns()
        {
            var ids = new[] { "x", "y" };
            Check(Status.InvalidData, null, new[] { new Line("1", long.MaxValue, 0, ids) }, "x");
            Check(Status.Quoted, long.MaxValue, new[] { new Line("1", long.MaxValue, long.MaxValue, ids) }, ids);
        }
    }
}
