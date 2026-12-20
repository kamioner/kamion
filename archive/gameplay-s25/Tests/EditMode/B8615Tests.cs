using System;
using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.LibraryRunReceipt.Crate;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.LibraryRunReceipt.Outcome;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie branch crates and grosz rates.
    public sealed class B8615Tests
    {
        private const Feature Pallets = Feature.Pallets;

        private static Crate[] Manifest() => new[]
        {
            new Crate("skrz-b", "filia-b", 800),
            new Crate("skrz-a", "filia-a", 1250),
            new Crate("skrz-c", "filia-a", 1250),
            new Crate("skrz-d", "filia-s", 950)
        };

        [Test]
        public void TypicalExactResult()
        {
            var manifest = Manifest();
            var confirmations = new[] { "skrz-b", "skrz-a", "obca-x", "skrz-a", "skrz-c" };
            var result = LibraryRunReceipt.Settle(Pallets, manifest, confirmations);

            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(Outcome.Success, result.Result);
            Assert.AreEqual(3300L, result.Receipt.TotalGrosze);
            Assert.AreEqual(2, result.Receipt.Branches.Count);
            Assert.AreEqual("filia-a", result.Receipt.Branches[0].BranchId);
            Assert.AreEqual(2500L, result.Receipt.Branches[0].Grosze);
            CollectionAssert.AreEqual(new[] { "skrz-a", "skrz-c" }, result.Receipt.Branches[0].CrateIds);
            Assert.AreEqual("filia-b", result.Receipt.Branches[1].BranchId);
            Assert.AreEqual(800L, result.Receipt.Branches[1].Grosze);
            CollectionAssert.AreEqual(new[] { "skrz-b" }, result.Receipt.Branches[1].CrateIds);
            CollectionAssert.AreEqual(new[] { "skrz-b", "skrz-a", "skrz-c" }, result.Receipt.Confirmed);
            CollectionAssert.AreEqual(new[] { "skrz-d" }, result.Receipt.Unsettled);
            CollectionAssert.AreEqual(new[] { "obca-x" }, result.Receipt.Foreign);
            Assert.AreEqual(1, result.Receipt.Duplicates);
        }

        [Test]
        public void LastConfirmationDuplicateIsIgnored()
        {
            var confirmations = new[] { "skrz-b", "skrz-a", "obca-x", "skrz-a", "skrz-c", "skrz-c" };
            var receipt = LibraryRunReceipt.Settle(Pallets, Manifest(), confirmations).Receipt;

            Assert.AreEqual(3300L, receipt.TotalGrosze);
            CollectionAssert.AreEqual(new[] { "skrz-b", "skrz-a", "skrz-c" }, receipt.Confirmed);
            CollectionAssert.AreEqual(new[] { "skrz-d" }, receipt.Unsettled);
            CollectionAssert.AreEqual(new[] { "obca-x" }, receipt.Foreign);
            Assert.AreEqual(2, receipt.Duplicates);
            Assert.AreEqual(2500L, receipt.Branches[0].Grosze);
            Assert.AreEqual(800L, receipt.Branches[1].Grosze);
        }

        [Test]
        public void UnsettledUseOrdinalAndEmptyConfirmationsPostNothing()
        {
            var manifest = new[]
            {
                new Crate("z", "filia-z", 10),
                new Crate("A", "filia-a", 20),
                new Crate("a", "filia-a", 30)
            };
            var receipt = LibraryRunReceipt.Settle(Pallets, manifest, Array.Empty<string>()).Receipt;
            Assert.AreEqual(0L, receipt.TotalGrosze);
            Assert.AreEqual(0, receipt.Branches.Count);
            CollectionAssert.AreEqual(Array.Empty<string>(), receipt.Confirmed);
            CollectionAssert.AreEqual(new[] { "A", "a", "z" }, receipt.Unsettled);
            Assert.AreEqual(0, receipt.Duplicates);
        }

        [Test]
        public void EmptyManifestIsNoSolution()
        {
            var result = LibraryRunReceipt.Settle(Pallets, Array.Empty<Crate>(), new[] { "obca-x" });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(Outcome.NoSolution, result.Result);
            Assert.IsNull(result.Receipt);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = LibraryRunReceipt.Settle(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Result);
            Assert.IsNull(unknown.Receipt);

            var blocked = LibraryRunReceipt.Settle(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.AreEqual(Outcome.NotEvaluated, blocked.Result);
            Assert.IsNull(blocked.Receipt);

            var unknownBits = LibraryRunReceipt.Settle((Feature)8, null, null);
            Assert.AreEqual(Verdict.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Receipt);

            var extra = LibraryRunReceipt.Settle(Pallets | Feature.Refrigeration,
                Array.Empty<Crate>(), Array.Empty<string>());
            Assert.AreEqual(Verdict.Compatible, extra.Status);
            Assert.AreEqual(Outcome.NoSolution, extra.Result);
        }

        [Test]
        public void InvalidInputThrows()
        {
            var emptyCrates = Array.Empty<Crate>();
            var emptyIds = Array.Empty<string>();
            var one = new[] { new Crate("skrz-a", "filia-a", 1) };

            Assert.Throws<ArgumentNullException>(() => LibraryRunReceipt.Settle(Pallets, null, emptyIds));
            Assert.Throws<ArgumentNullException>(() => LibraryRunReceipt.Settle(Pallets, emptyCrates, null));
            Assert.Throws<ArgumentException>(() => LibraryRunReceipt.Settle(Pallets,
                new[] { new Crate("skrz-a", "filia-a", 1), new Crate("skrz-a", "filia-b", 2) }, emptyIds));
            Assert.Throws<ArgumentException>(() => LibraryRunReceipt.Settle(Pallets,
                new[] { new Crate(" ", "filia-a", 1) }, emptyIds));
            Assert.Throws<ArgumentException>(() => LibraryRunReceipt.Settle(Pallets,
                new[] { new Crate("skrz-a", " filia-a", 1) }, emptyIds));
            Assert.Throws<ArgumentOutOfRangeException>(() => LibraryRunReceipt.Settle(Pallets,
                new[] { new Crate("skrz-a", "filia-a", -1) }, emptyIds));
            Assert.Throws<ArgumentException>(() => LibraryRunReceipt.Settle(Pallets, one, new[] { "skrz-a", "" }));
            Assert.Throws<ArgumentException>(() => LibraryRunReceipt.Settle(Pallets, one, new[] { " skrz-a" }));
            Assert.Throws<OverflowException>(() => LibraryRunReceipt.Settle(Pallets,
                new[]
                {
                    new Crate("skrz-a", "filia-a", long.MaxValue),
                    new Crate("skrz-b", "filia-a", 1)
                },
                new[] { "skrz-a", "skrz-b" }));
        }

        [Test]
        public void RepeatableWithoutMutation()
        {
            var manifest = Manifest();
            var confirmations = new[] { "skrz-b", "skrz-a", "obca-x", "skrz-a", "skrz-c", "skrz-c" };
            var first = LibraryRunReceipt.Settle(Pallets, manifest, confirmations).Receipt;
            var again = LibraryRunReceipt.Settle(Pallets, manifest, confirmations).Receipt;

            CollectionAssert.AreEqual(new[] { "skrz-b", "skrz-a", "skrz-c", "skrz-d" },
                new[] { manifest[0].Id, manifest[1].Id, manifest[2].Id, manifest[3].Id });
            CollectionAssert.AreEqual(new[] { "skrz-b", "skrz-a", "obca-x", "skrz-a", "skrz-c", "skrz-c" },
                confirmations);
            Assert.AreEqual(first.TotalGrosze, again.TotalGrosze);
            CollectionAssert.AreEqual(first.Confirmed, again.Confirmed);
            CollectionAssert.AreEqual(first.Unsettled, again.Unsettled);
            CollectionAssert.AreEqual(first.Foreign, again.Foreign);
            Assert.AreEqual(first.Duplicates, again.Duplicates);
            Assert.AreEqual(first.Branches[0].Grosze, again.Branches[0].Grosze);
            Assert.AreEqual(first.Branches[1].BranchId, again.Branches[1].BranchId);
        }
    }
}
