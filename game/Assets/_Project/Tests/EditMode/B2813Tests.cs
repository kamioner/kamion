using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B2813Tests
    {
        [Test]
        public void Overlap()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A", "B", "C", "D", "E" }, new[] { "A", "B" }, new[] { "B", "C" });
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.Success, 3, 1, 2)));
        }

        [Test]
        public void RepeatedObservation()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A", "a" }, new[] { "A", "A" }, new[] { "A", "A" });
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.Success, 1, 1, 1)));
        }

        [Test]
        public void AllRejected()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A" }, new[] { "A" }, new[] { "A" });
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.Success, 1, 1, 0)));
        }

        [Test]
        public void Healthy()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A", "B" }, Array.Empty<string>(), Array.Empty<string>());
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.Success, 0, 0, 2)));
        }

        [Test]
        public void Empty()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.NoSolution, 0, 0, 0)));
        }

        [Test]
        public void Duplicate()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A", "A" }, Array.Empty<string>(), Array.Empty<string>());
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.InvalidInput, 0, 0, 0)));
        }

        [Test]
        public void Foreign()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A" }, Array.Empty<string>(), new[] { "B" });
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.InvalidInput, 0, 0, 0)));
        }

        [Test]
        public void Blank()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { " " }, Array.Empty<string>(), Array.Empty<string>());
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.InvalidInput, 0, 0, 0)));
        }

        [Test]
        public void Missing()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.Pallets, new[] { "A" }, null, Array.Empty<string>());
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.InvalidInput, 0, 0, 0)));
        }

        [Test]
        public void Unknown()
        {
            var result = NurseryRootLoss.Evaluate(null, null, null, null);
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.Unknown, 0, 0, 0)));
        }

        [Test]
        public void Incompatible()
        {
            var result = NurseryRootLoss.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.That(result, Is.EqualTo((NurseryRootLoss.Status.Incompatible, 0, 0, 0)));
        }
    }
}
