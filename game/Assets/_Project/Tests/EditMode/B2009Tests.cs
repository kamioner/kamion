using Game.Gameplay;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.ReceiptReceiptRevision;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2009Tests
    {
        [Test]
        public void ResolvesSignedReceiptsAndRejectsAmbiguousHistory()
        {
            var a = new Revision("A", "P", true);
            var b = new Revision("B", "A", true);
            var draft = new Revision("D", "A", false);
            Check(new[] { b, a, draft }, "B");
            Check(new[] { a, draft, b }, "B", limit: 2);
            Check(new[] { draft }, "P", limit: 0);
            Check(new[] { new Revision("B", "P", true), a }, null, Issue.Fork);
            Check(new[] { new Revision("A", "B", true), b }, null, Issue.Cycle);
            Check(new[] { new Revision("A", "X", true) }, null, Issue.Orphan);
            Check(new[] { a, new Revision("C", "C", true), new Revision("X", "D", true), draft },
                null, Issue.Cycle | Issue.Orphan);
            Check(new[] { a, new Revision("a", "A", true) }, "a", limit: int.MaxValue);
            Check(new[] { a, a }, null, Issue.InvalidInput);
            Check(new[] { a }, null, Issue.InvalidInput, limit: 0);
            Check(new[] { new Revision("P", "A", true) }, null, Issue.InvalidInput);
            Check(new[] { new Revision(" ", "P", true) }, null, Issue.InvalidInput);
            Check(new[] { a }, null, declared: null, fit: Verdict.Unknown);
            Check(new[] { a }, null, declared: Feature.None, fit: Verdict.Incompatible);
            Check(null, null, declared: null, fit: Verdict.Unknown);
            Check(null, null, Issue.InvalidInput);
        }

        private static void Check(Revision[] rows, string expected, Issue issues = Issue.None,
            Feature? declared = Feature.Pallets, Verdict fit = Verdict.Compatible, int limit = 3)
        {
            var copy = rows == null ? null : (Revision[])rows.Clone();
            var result = ReceiptReceiptRevision.Resolve(declared, "P", rows, limit);
            Assert.That(result.Fit, Is.EqualTo(fit));
            Assert.That(result.Issues, Is.EqualTo(issues));
            Assert.That(result.CurrentId, Is.EqualTo(expected));
            Assert.That(rows, Is.EqualTo(copy));
        }
    }
}
