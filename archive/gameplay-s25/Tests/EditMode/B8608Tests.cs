using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using DriveTime = Game.Gameplay.LibraryRunDetour.DriveTime;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.LibraryRunDetour.Outcome;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie library run scenario (WORKING_VALUE).
    // Minutes are continuous simulation time.
    public sealed class B8608Tests
    {
        private const Feature Pallets = Feature.Pallets;

        private static DriveTime[] BuildTypicalMatrix() => new[]
        {
            new DriveTime("HUB", "F-A", 20),
            new DriveTime("HUB", "ODBIOR", 18),
            new DriveTime("ODBIOR", "F-A", 14),

            new DriveTime("F-A", "F-B", 25),
            new DriveTime("F-A", "ODBIOR", 15),
            new DriveTime("ODBIOR", "F-B", 16),

            new DriveTime("F-B", "HUB", 18),
            new DriveTime("F-B", "ODBIOR", 20),
            new DriveTime("ODBIOR", "HUB", 10),
            new DriveTime("HUB", "HUB", 0)
        };

        [Test]
        public void SelectsSmallestDetourWithinReserve()
        {
            var route = new[] { "HUB", "F-A", "F-B", "HUB" };
            var result = LibraryRunDetour.Evaluate(Pallets, route, "ODBIOR", BuildTypicalMatrix(), 10);

            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Inserted, result.Decision);
            Assert.IsTrue(result.Selected.HasValue);

            var gap = result.Selected.Value;
            Assert.AreEqual(1, gap.GapIndex);
            Assert.AreEqual("F-A", gap.AfterStopId);
            Assert.AreEqual("ODBIOR", gap.PickupId);
            Assert.AreEqual("F-B", gap.BeforeStopId);
            Assert.AreEqual(25L, gap.DirectMinutes);
            Assert.AreEqual(15L, gap.ToPickupMinutes);
            Assert.AreEqual(16L, gap.FromPickupMinutes);
            Assert.AreEqual(31L, gap.DetourMinutes);
            Assert.AreEqual(6L, gap.AddedMinutes);
            Assert.AreEqual(4L, gap.RemainingReserveMinutes);
        }

        [Test]
        public void TieBetweenTwoGapsSelectsEarliestAndRespectsReserveBoundary()
        {
            var route = new[] { "HUB", "F-1", "F-2", "F-3" };
            var matrix = new[]
            {
                // Gap 0: 12 + 13 - 10 = 15
                new DriveTime("HUB", "F-1", 10),
                new DriveTime("HUB", "P", 12),
                new DriveTime("P", "F-1", 13),
                // Gap 1: 12 + 18 - 20 = 10
                new DriveTime("F-1", "F-2", 20),
                new DriveTime("F-1", "P", 12),
                new DriveTime("P", "F-2", 18),
                // Gap 2: 11 + 14 - 15 = 10 (same added time, later gap)
                new DriveTime("F-2", "F-3", 15),
                new DriveTime("F-2", "P", 11),
                new DriveTime("P", "F-3", 14)
            };

            var exact = LibraryRunDetour.Evaluate(Pallets, route, "P", matrix, 10);
            Assert.AreEqual(Verdict.Compatible, exact.Verdict);
            Assert.AreEqual(Outcome.Inserted, exact.Decision);
            Assert.IsTrue(exact.Selected.HasValue);
            Assert.AreEqual(1, exact.Selected.Value.GapIndex);
            Assert.AreEqual("F-1", exact.Selected.Value.AfterStopId);
            Assert.AreEqual("F-2", exact.Selected.Value.BeforeStopId);
            Assert.AreEqual(10L, exact.Selected.Value.AddedMinutes);
            Assert.AreEqual(0L, exact.Selected.Value.RemainingReserveMinutes);

            var refused = LibraryRunDetour.Evaluate(Pallets, route, "P", matrix, 9);
            Assert.AreEqual(Verdict.Compatible, refused.Verdict);
            Assert.AreEqual(Outcome.Refused, refused.Decision);
            Assert.IsFalse(refused.Selected.HasValue);
        }

        [Test]
        public void HandlesAsymmetricMatrixAndNegativeDeltaWithZeroReserve()
        {
            var route = new[] { "A", "B", "C" };
            var matrix = new[]
            {
                new DriveTime("A", "B", 30),
                new DriveTime("A", "P", 12),
                new DriveTime("P", "B", 13), // delta = -5
                new DriveTime("B", "C", 10),
                new DriveTime("B", "P", 9),
                new DriveTime("P", "C", 11)  // delta = +10
            };

            var result = LibraryRunDetour.Evaluate(Pallets, route, "P", matrix, 0);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Inserted, result.Decision);
            Assert.IsTrue(result.Selected.HasValue);
            Assert.AreEqual(0, result.Selected.Value.GapIndex);
            Assert.AreEqual(-5L, result.Selected.Value.AddedMinutes);
            Assert.AreEqual(5L, result.Selected.Value.RemainingReserveMinutes);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknownNull = LibraryRunDetour.Evaluate(null, null, null, null, -1);
            Assert.AreEqual(Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Decision);
            Assert.IsFalse(unknownNull.Selected.HasValue);

            var unknownFlag = LibraryRunDetour.Evaluate((Feature)16, null, null, null, -1);
            Assert.AreEqual(Verdict.Unknown, unknownFlag.Verdict);
            Assert.AreEqual(0, unknownFlag.MissingFeatures.Count);
            Assert.IsNull(unknownFlag.Decision);
            Assert.IsFalse(unknownFlag.Selected.HasValue);

            var incompatible = LibraryRunDetour.Evaluate(Feature.None, null, null, null, -1);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatible.MissingFeatures.ToArray());
            Assert.IsNull(incompatible.Decision);
            Assert.IsFalse(incompatible.Selected.HasValue);

            var wrongFeature = LibraryRunDetour.Evaluate(Feature.Refrigeration, null, null, null, -1);
            Assert.AreEqual(Verdict.Incompatible, wrongFeature.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, wrongFeature.MissingFeatures.ToArray());
            Assert.IsNull(wrongFeature.Decision);
            Assert.IsFalse(wrongFeature.Selected.HasValue);

            var route = new[] { "HUB", "F-A", "F-B", "HUB" };
            var compatible = LibraryRunDetour.Evaluate(
                Pallets | Feature.Refrigeration, route, "ODBIOR", BuildTypicalMatrix(), 10);
            Assert.AreEqual(Verdict.Compatible, compatible.Verdict);
            Assert.AreEqual(0, compatible.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Inserted, compatible.Decision);
            Assert.AreEqual(1, compatible.Selected.Value.GapIndex);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var route = new[] { "A", "B" };
            var validMatrix = new[]
            {
                new DriveTime("A", "B", 10),
                new DriveTime("A", "P", 7),
                new DriveTime("P", "B", 8)
            };

            Assert.Throws<ArgumentNullException>(() =>
                LibraryRunDetour.Evaluate(Pallets, null, "P", validMatrix, 10));
            Assert.Throws<ArgumentNullException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P", null, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P", validMatrix, -1));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, " ", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, " P ", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "A", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, new[] { "A" }, "P", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, new[] { "A", " " }, "P", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, new[] { "A", "A" }, "P", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, new[] { "A", "B", "B" }, "P", validMatrix, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, new[] { "A", "B", "C", "B" }, "P", validMatrix, 10));

            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { new DriveTime(" ", "B", 10), validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { new DriveTime("a", "B", 10), validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { new DriveTime("A", "X", 10), validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { new DriveTime("A", "B", -1), validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { new DriveTime("A", "A", 1), validMatrix[0], validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { validMatrix[0], validMatrix[0], validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { validMatrix[1], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { validMatrix[0], validMatrix[2] }, 10));
            Assert.Throws<ArgumentException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route, "P",
                    new[] { validMatrix[0], validMatrix[1] }, 10));
        }

        [Test]
        public void RejectsArithmeticOverflow()
        {
            var route2 = new[] { "A", "B" };
            var overflowGap0 = new[]
            {
                new DriveTime("A", "B", 10),
                new DriveTime("A", "P", long.MaxValue),
                new DriveTime("P", "B", 1)
            };
            Assert.Throws<OverflowException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route2, "P", overflowGap0, 100));

            var route3 = new[] { "A", "B", "C" };
            var overflowLaterGap = new[]
            {
                new DriveTime("A", "B", 10),
                new DriveTime("A", "P", 5),
                new DriveTime("P", "B", 6),
                new DriveTime("B", "C", 10),
                new DriveTime("B", "P", long.MaxValue),
                new DriveTime("P", "C", 1)
            };
            Assert.Throws<OverflowException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route3, "P", overflowLaterGap, 100));

            var overflowRemaining = new[]
            {
                new DriveTime("A", "B", 10),
                new DriveTime("A", "P", 4),
                new DriveTime("P", "B", 5) // added = -1; long.MaxValue - (-1) overflows
            };
            Assert.Throws<OverflowException>(() =>
                LibraryRunDetour.Evaluate(Pallets, route2, "P", overflowRemaining, long.MaxValue));
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var route = new[] { "HUB", "F-A", "F-B", "HUB" };
            var matrix = BuildTypicalMatrix();
            var originalRoute = (string[])route.Clone();
            var originalMatrix = (DriveTime[])matrix.Clone();

            var first = LibraryRunDetour.Evaluate(Pallets, route, "ODBIOR", matrix, 10);
            var second = LibraryRunDetour.Evaluate(Pallets, route, "ODBIOR", matrix, 10);
            var reversedMatrix = matrix.Reverse().ToArray();
            var third = LibraryRunDetour.Evaluate(Pallets, route, "ODBIOR", reversedMatrix, 10);

            Assert.AreEqual(first.Verdict, second.Verdict);
            Assert.AreEqual(first.Decision, second.Decision);
            Assert.AreEqual(first.Selected, second.Selected);
            Assert.AreEqual(first.Verdict, third.Verdict);
            Assert.AreEqual(first.Decision, third.Decision);
            Assert.AreEqual(first.Selected, third.Selected);

            CollectionAssert.AreEqual(originalRoute, route);
            CollectionAssert.AreEqual(originalMatrix, matrix);
        }
    }
}
