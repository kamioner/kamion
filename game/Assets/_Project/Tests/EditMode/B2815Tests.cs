using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.NurseryInvoice;

// WORKING_VALUE
namespace Game.Tests.EditMode
{
    public class B2815Tests
    {
        [Test] public void MissingDeclaration() =>
            Check(null, null, Verdict.Unknown, Status.Unknown, null);

        [Test] public void NoPallets() =>
            Check(Feature.None, null, Verdict.Incompatible, Status.Incompatible, null);

        [Test] public void TwoHalves() =>
            Check(Feature.Pallets, new Line[] { new Line(1, 500), new Line(2, 250) }, Verdict.Compatible, Status.Success, 1);

        [Test] public void HalfUp() =>
            Check(Feature.Pallets, new Line[] { new Line(1, 500) }, Verdict.Compatible, Status.Success, 1);

        [Test] public void BelowHalf() =>
            Check(Feature.Pallets, new Line[] { new Line(1, 499) }, Verdict.Compatible, Status.Success, 0);

        [Test] public void Exact() =>
            Check(Feature.Pallets, new Line[] { new Line(1500, 2400), new Line(500, 220) }, Verdict.Compatible, Status.Success, 3710);

        [Test] public void NegativeUnits() =>
            Check(Feature.Pallets, new Line[] { new Line(-1, 3) }, Verdict.Compatible, Status.InvalidInput, null);

        [Test] public void NegativePrice() =>
            Check(Feature.Pallets, new Line[] { new Line(1, -3) }, Verdict.Compatible, Status.InvalidInput, null);

        [Test] public void MissingLines() =>
            Check(Feature.Pallets, null, Verdict.Compatible, Status.InvalidInput, null);

        [Test] public void Empty() =>
            Check(Feature.Pallets, new Line[] {  }, Verdict.Compatible, Status.NoSolution, null);

        [Test] public void Zero() =>
            Check(Feature.Pallets, new Line[] { new Line(0, 5) }, Verdict.Compatible, Status.Success, 0);

        [Test] public void WideProduct() =>
            Check(Feature.Pallets, new Line[] { new Line(1000, long.MaxValue) }, Verdict.Compatible, Status.Success, long.MaxValue);

        [Test] public void RoundedOverflow() =>
            Check(Feature.Pallets, new Line[] { new Line(1000, long.MaxValue), new Line(1, 500) }, Verdict.Compatible, Status.Overflow, null);

        [Test] public void ProductOverflow() =>
            Check(Feature.Pallets, new Line[] { new Line(long.MaxValue, long.MaxValue) }, Verdict.Compatible, Status.Overflow, null);

        private static void Check(Feature? declared, Line[] lines, Verdict fit, Status status, long? total)
        {
            Assert.That(CargoFit.Check(Feature.Pallets, declared).Status, Is.EqualTo(fit));
            var result = NurseryInvoice.Calculate(declared, lines);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.TotalGrosz, Is.EqualTo(total));
        }
    }
}
