using Game.Gameplay;
using static Game.Gameplay.ExhibitLoan;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2913Tests
    {
        // WORKING_VALUE
        private const CargoFit.Feature p = CargoFit.Feature.Pallets;

        [Test]
        public void MissingDeclaration()
        {
            var result = Evaluate(null, null, -1);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(result.Status, Is.EqualTo(Outcome.Skipped));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void NoPallets()
        {
            var result = Evaluate(CargoFit.Feature.None, null, -1);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Skipped));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void ExtendedDeadline()
        {
            var result = Evaluate(p, new[] { new Loan("A", 100, 140, new Extension(140, true)) }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.NoOverdue));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void ExactDelays()
        {
            var result = Evaluate(p, new[]
            {
                new Loan("a", 160, null, new Extension(120, true)),
                new Loan("Z", 100, 170, new Extension(130, true), new Extension(120, true), new Extension(190, false)),
                new Loan("B", 140, null),
                new Loan("C", 200, null)
            }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.Overdue.Count, Is.EqualTo(3));
            Assert.That(result.Overdue[0], Is.EqualTo(("B", 60L)));
            Assert.That(result.Overdue[1], Is.EqualTo(("Z", 40L)));
            Assert.That(result.Overdue[2], Is.EqualTo(("a", 40L)));
        }

        [Test]
        public void FullRange()
        {
            var result = Evaluate(p, new[] { new Loan("A", 0, null) }, long.MaxValue);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.Overdue.Count, Is.EqualTo(1));
            Assert.That(result.Overdue[0], Is.EqualTo(("A", long.MaxValue)));
        }

        [Test]
        public void Blank()
        {
            var result = Evaluate(p, new[] { new Loan("A", 0, null), new Loan(" ", 0, null) }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void Duplicate()
        {
            var result = Evaluate(p, new[] { new Loan("A", 0, null), new Loan("A", 0, null) }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeDue()
        {
            var result = Evaluate(p, new[] { new Loan("A", 0, null), new Loan("X", -1, null) }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeReturn()
        {
            var result = Evaluate(p, new[] { new Loan("A", 0, null), new Loan("X", 0, -1) }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeExtension()
        {
            var result = Evaluate(p, new[] { new Loan("A", 0, null), new Loan("X", 0, null, new Extension(-1, false)) }, 200);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.Overdue.Count, Is.EqualTo(0));
        }
    }
}
