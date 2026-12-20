using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardPressReturns;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic serials, orchards and scans.
    public sealed class B3814Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Crate A = new Crate("A", "north");
        static readonly Crate B = new Crate("B", "south");
        static readonly Crate Wrong = new Crate("A", "south");
        static readonly Crate X = new Crate("X", "north");
        static readonly Crate[] Empty = Array.Empty<Crate>();

        [Test]
        public void CorrectionSettlesOnceWithoutReorderingInputs()
        {
            var issued = new[] { B, A };
            var scans = new[] { Wrong, X, A, A, Wrong, X, A };
            var r = Reconcile(Pallets, issued, scans);
            Assert.AreEqual(Status.Reconciled, r.State);
            CollectionAssert.AreEqual(new[] { A }, r.Returned);
            CollectionAssert.AreEqual(new[] { B }, r.Missing);
            CollectionAssert.AreEqual(new[] { Wrong }, r.Foreign);
            CollectionAssert.AreEqual(new[] { X }, r.Unknown);
            CollectionAssert.AreEqual(new[] { A, A, Wrong, X }, r.Repeated);
            CollectionAssert.AreEqual(new[] { B, A }, issued);
            CollectionAssert.AreEqual(new[] { Wrong, X, A, A, Wrong, X, A }, scans);
        }

        [Test]
        public void NoMatchStillProducesReport()
        {
            var other = new Crate("A", "North");
            var lower = new Crate("a", "north");
            var r = Reconcile(Pallets, new[] { B, A }, new[] { Wrong, lower, other });
            Assert.AreEqual(Status.Reconciled, r.State);
            CollectionAssert.AreEqual(new[] { A, B }, r.Missing);
            CollectionAssert.AreEqual(new[] { other, Wrong }, r.Foreign);
            CollectionAssert.AreEqual(new[] { lower }, r.Unknown);
            Assert.AreEqual(0, r.Returned.Count);
        }

        [Test]
        public void AllReturnedWithExtraVehicleFeatures()
        {
            var r = Reconcile(Pallets | CargoFit.Feature.Refrigeration, new[] { B, A }, new[] { B, A });
            CollectionAssert.AreEqual(new[] { A, B }, r.Returned);
            Assert.AreEqual(0, r.Missing.Count);
        }

        [Test]
        public void EmptyInputsAreValid()
        {
            Assert.AreEqual(Status.Reconciled, Reconcile(Pallets, Empty, Empty).State);
            CollectionAssert.AreEqual(new[] { A }, Reconcile(Pallets, Empty, new[] { A }).Unknown);
            CollectionAssert.AreEqual(new[] { A }, Reconcile(Pallets, new[] { A }, Empty).Missing);
        }

        [Test]
        public void VehicleGatePrecedesInputValidation()
        {
            Assert.AreEqual(Status.Unknown, Reconcile(null, null, null).State);
            Assert.AreEqual(Status.Unknown, Reconcile((CargoFit.Feature)(-1), null, null).State);
            Assert.AreEqual(Status.Incompatible, Reconcile(CargoFit.Feature.None, null, null).State);
        }

        [Test]
        public void RejectsDuplicateDefinitionsEvenAcrossOrchards()
        {
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { A, A }, Empty).State);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { A, Wrong }, Empty).State);
        }

        [Test]
        public void RejectsInvalidDataWithoutPartialResults()
        {
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, null, Empty).State);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, Empty, null).State);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { default(Crate) }, Empty).State);
            Assert.AreEqual(Status.InvalidData, Reconcile(Pallets, new[] { new Crate("", "north") }, Empty).State);
            var r = Reconcile(Pallets, new[] { A }, new[] { A, new Crate("B", " ") });
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.AreEqual(0, r.Returned.Count);
        }
    }
}
