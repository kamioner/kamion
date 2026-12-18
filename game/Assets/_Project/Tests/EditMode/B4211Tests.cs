using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ApiaryBreakage;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests and damage reports.
    public class B4211Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Damage[] None = Array.Empty<Damage>();

        [Test]
        public void CountsDistinctPlacesPerCartonWithoutChangingInputs()
        {
            var boxes = new[] { new Carton("b", 4), new Carton("A", 8), new Carton("B", 3) };
            var hits = new[] { new Damage("b", 4), new Damage("B", 1),
                new Damage("b", 1), new Damage("b", 4) };
            var originalBoxes = (Carton[])boxes.Clone();
            var originalHits = (Damage[])hits.Clone();

            var result = Count(Pallets | CargoFit.Feature.Refrigeration, boxes, hits);

            Assert.AreEqual(Status.Counted, result.Status);
            Assert.AreEqual(1, result.IntactCartons);
            Assert.AreEqual(4L, result.SurvivorsInDamagedCartons);
            Assert.AreEqual(originalBoxes, boxes);
            Assert.AreEqual(originalHits, hits);
        }

        [Test]
        public void TotalLossIsAValidZero()
        {
            var result = Count(Pallets, new[] { new Carton("A", 2) },
                new[] { new Damage("A", 2), new Damage("A", 1) });
            Assert.AreEqual(Status.Counted, result.Status);
            Assert.AreEqual(0, result.IntactCartons);
            Assert.AreEqual(0L, result.SurvivorsInDamagedCartons);
        }

        [Test]
        public void IntactJarsDoNotEnterTheLooseCount()
        {
            var result = Count(Pallets, new[] { new Carton("A", 5) }, None);
            Assert.AreEqual(Status.Counted, result.Status);
            Assert.AreEqual(1, result.IntactCartons);
            Assert.AreEqual(0L, result.SurvivorsInDamagedCartons);
        }

        [Test]
        public void SumExceedsIntRange()
        {
            var result = Count(Pallets, new[] { new Carton("A", int.MaxValue),
                new Carton("B", int.MaxValue) },
                new[] { new Damage("A", int.MaxValue), new Damage("B", 1) });
            Assert.AreEqual(Status.Counted, result.Status);
            Assert.AreEqual(4294967292L, result.SurvivorsInDamagedCartons);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Count(null, null, null).Status);
            Assert.AreEqual(Status.Unknown, Count((CargoFit.Feature)8, null, null).Status);
            Assert.AreEqual(Status.Incompatible, Count(CargoFit.Feature.None, null, null).Status);
            Assert.AreEqual(Status.InvalidData, Count(Pallets, null, None).Status);
            Assert.AreEqual(Status.InvalidData, Count(Pallets, Array.Empty<Carton>(), null).Status);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var a = new Carton("A", 1);
            Assert.AreEqual(Status.InvalidData, Count(Pallets, new[] { a, a }, None).Status);
            Assert.AreEqual(Status.InvalidData, Count(Pallets, new[] { new Carton(" ", 1) }, None).Status);
            Assert.AreEqual(Status.InvalidData, Count(Pallets, new[] { new Carton("A", 0) }, None).Status);
            Assert.AreEqual(Status.InvalidData, Count(Pallets, new[] { new Carton("A", -1) }, None).Status);
        }

        [TestCase("A", 0)]
        [TestCase("A", 3)]
        [TestCase("a", 1)]
        [TestCase("", 1)]
        [TestCase(null, 1)]
        public void RejectsInvalidReportAfterValidHit(string id, int position)
        {
            var result = Count(Pallets, new[] { new Carton("A", 2) },
                new[] { new Damage("A", 1), new Damage(id, position) });
            Assert.AreEqual(Status.InvalidData, result.Status);
        }
    }
}
