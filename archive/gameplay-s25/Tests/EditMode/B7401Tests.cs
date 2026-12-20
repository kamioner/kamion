using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayCartons;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // All example IDs and dimensions are WORKING_VALUE.
    public sealed class B7401Tests
    {
        private static Branch Books(string id, params Volume[] books) => new Branch(id, books);

        [Test]
        public void KeepsCatalogueOrderWithoutBackfillingAndSeparatesBranches()
        {
            var input = new[] {
                Books("a", new Volume("v", 1)),
                Books("Z", new Volume("z", 6), new Volume("b", 7), new Volume("a", 3))
            };
            var result = Pack(Feature.Pallets | Feature.Refrigeration, 10, input);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.OversizedVolumeId);
            var boxes = result.Cartons;
            Assert.AreEqual(3, boxes.Count);
            Assert.AreEqual("Z", boxes[0].BranchId);
            Assert.AreEqual(6, boxes[0].UsedMm);
            Assert.AreEqual(new[] { "z" }, boxes[0].VolumeIds);
            Assert.AreEqual(new[] { "b", "a" }, boxes[1].VolumeIds);
            Assert.AreEqual(10, boxes[1].UsedMm);
            Assert.AreEqual("a", boxes[2].BranchId);
            Assert.AreEqual(1, boxes[2].UsedMm);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("z", input[1].Catalogue[0].Id);
        }

        [Test]
        public void ExactFillThenOneMoreDoesNotOverflow()
        {
            var boxes = Pack(Feature.Pallets, int.MaxValue, new[] {
                Books("A", new Volume("x", int.MaxValue - 1), new Volume("y", 1), new Volume("z", 1))
            }).Cartons;
            Assert.AreEqual(2, boxes.Count);
            Assert.AreEqual(int.MaxValue, boxes[0].UsedMm);
            Assert.AreEqual(1, boxes[1].UsedMm);
        }

        [Test]
        public void OversizedCopyRejectsWholePlan()
        {
            var result = Pack(Feature.Pallets, 10, new[] {
                Books("A", new Volume("x", 10)), Books("B", new Volume("y", 11))
            });
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual("y", result.OversizedVolumeId);
            Assert.IsNull(result.Cartons);
        }

        [Test]
        public void EmptyBranchNeedsNoBox()
        {
            Assert.AreEqual(0, Pack(Feature.Pallets, 10, new[] { Books("A") }).Cartons.Count);
        }

        [Test]
        public void UnknownDeclarationStopsBeforeValidation()
        {
            var result = Pack(null, 0, null);
            Assert.AreEqual(Verdict.Unknown, result.Verdict);
            Assert.IsNull(result.Cartons);
            Assert.IsNull(result.OversizedVolumeId);
            Assert.AreEqual(Verdict.Unknown, Pack((Feature)8, 10, null).Verdict);
        }

        [Test]
        public void MissingPalletsGivesNoPlan()
        {
            var result = Pack(Feature.None, 10, new[] { Books("A", new Volume("x", 11)) });
            Assert.AreEqual(Verdict.Incompatible, result.Verdict);
            Assert.IsNull(result.Cartons);
            Assert.IsNull(result.OversizedVolumeId);
        }

        [Test]
        public void RejectsMissingAndDuplicateIdsEvenAfterOversizedCopy()
        {
            var x = new Volume("x", 11);
            Assert.Throws<ArgumentException>(() => Pack(Feature.Pallets, 10, new[] { Books(" ") }));
            Assert.Throws<ArgumentException>(() => Pack(Feature.Pallets, 10, new[] { Books("A"), Books("A") }));
            Assert.Throws<ArgumentException>(() => Pack(Feature.Pallets, 10, new[] { Books("A", new Volume(null, 1)) }));
            Assert.Throws<ArgumentException>(() => Pack(Feature.Pallets, 10, new[] { Books("A", x), Books("B", x) }));
        }

        [Test]
        public void RejectsInvalidDimensionsAndMissingCollections()
        {
            Assert.Throws<ArgumentNullException>(() => Pack(Feature.Pallets, 10, null));
            Assert.Throws<ArgumentException>(() => Pack(Feature.Pallets, 10, new[] { new Branch("A", null) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Feature.Pallets, 0, Array.Empty<Branch>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Feature.Pallets, 10, new[] { Books("A", new Volume("x", 0)) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Feature.Pallets, 10, new[] { Books("A", new Volume("x", -1)) }));
        }

        [Test]
        public void RepeatedPlansAreStableAndIndependentOfSource()
        {
            var books = new[] { new Volume("B", 2), new Volume("b", 3) };
            var input = new[] { Books("A", books), Books("a", new Volume("c", 1)) };
            var first = Pack(Feature.Pallets, 10, input).Cartons;
            var second = Pack(Feature.Pallets, 10, input).Cartons;
            books[0] = default;
            Assert.AreEqual(2, first.Count);
            Assert.AreEqual(first.Count, second.Count);
            Assert.AreEqual(new[] { "B", "b" }, first[0].VolumeIds);
            Assert.AreEqual(first[0].VolumeIds, second[0].VolumeIds);
            Assert.AreEqual(first[1].BranchId, second[1].BranchId);
            Assert.AreEqual(first[0].UsedMm, second[0].UsedMm);
        }
    }
}
