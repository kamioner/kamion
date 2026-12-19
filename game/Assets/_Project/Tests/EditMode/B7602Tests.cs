using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotRevision;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic order, revisions and sheet dimensions in mm.
    public class B7602Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Sheet Original = new Sheet("A", "D", 600, 400);
        private static readonly Sheet Swapped = new Sheet("A", "D", 400, 600);
        private static readonly (Sheet, bool)[] Rules =
            { (Original, false), (new Sheet("B", "E", 600, 400), true) };

        [Test]
        public void RejectsForeignRevisionsAndMixedPairsInOrdinalOrder()
        {
            var batches = new[]
            {
                ("z", new Sheet("A", "d", 600, 400)),
                ("ok", Original),
                ("a", new Sheet("a", "D", 600, 400)),
                ("Z", new Sheet("A", "E", 600, 400)),
                ("b", new Sheet("A", "D", 601, 400))
            };
            var result = Check(Pallets, Rules, batches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(4, result.Rejected.Count);
            Assert.AreEqual(("Z", Reason.RevisionPair), result.Rejected[0]);
            Assert.AreEqual(("a", Reason.ArtworkRevision), result.Rejected[1]);
            Assert.AreEqual(("b", Reason.SheetSize), result.Rejected[2]);
            Assert.AreEqual(("z", Reason.DieRevision), result.Rejected[3]);
            Assert.AreEqual("z", batches[0].Item1);
        }

        [Test]
        public void RotationPermissionIsLocal()
        {
            var result = Check(Pallets, Rules, new[]
                { ("x", Swapped), ("y", new Sheet("B", "E", 400, 600)) });
            Assert.AreEqual(1, result.Rejected.Count);
            Assert.AreEqual(("x", Reason.RotationForbidden), result.Rejected[0]);
        }

        [Test]
        public void ExactOrientationWinsAndLargeSheetsNeedNoAreaCalculation()
        {
            var large = new Sheet("A", "D", int.MaxValue, int.MaxValue);
            var result = Check(Pallets, new[] { (Original, false), (Swapped, false), (large, false) },
                new[] { ("x", Swapped), ("X", large) });
            Assert.IsEmpty(result.Rejected);
        }

        [Test]
        public void NoApprovalsIsARejection()
        {
            var result = Check(Pallets, Array.Empty<(Sheet, bool)>(), new[] { ("x", Original) });
            Assert.AreEqual(("x", Reason.NoApprovals), result.Rejected[0]);
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            Assert.Throws<ArgumentException>(() => Check(Pallets,
                new[] { (Original, true), (Original, false) }, Array.Empty<(string, Sheet)>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Rules,
                new[] { ("x", Original), ("x", Swapped) }));
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, null));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Rules, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Rules, new[] { (" ", Original) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Rules, new[] { ("x", default(Sheet)) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Rules,
                new[] { ("x", new Sheet("A", "D", 0, 400)) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets,
                new[] { (new Sheet("A", "D", 600, -1), false) }, Array.Empty<(string, Sheet)>()));
        }

        [Test]
        public void MissingDeclarationStopsBeforeValidation()
        {
            var result = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Rejected);
        }

        [Test]
        public void MissingPalletSupportStopsBeforeValidation()
        {
            var result = Check(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Rejected);
        }
    }
}
