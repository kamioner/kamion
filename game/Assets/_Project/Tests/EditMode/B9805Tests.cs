using System;
using Game.Gameplay;
using NUnit.Framework;
using Assignment = Game.Gameplay.VolleyballRefereeStand.Assignment;
using Hall = Game.Gameplay.VolleyballRefereeStand.Hall;
using Stand = Game.Gameplay.VolleyballRefereeStand.Stand;
using Status = Game.Gameplay.VolleyballRefereeStand.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament halls and referee stands (WORKING_VALUE).
    // Heights in mm; a stand fits a hall when PlatformHeightMm >= RequiredHeightMm.
    public sealed class B9805Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Hall[] TypicalHalls() => new[]
        {
            new Hall("H-A", 1000),
            new Hall("H-B", 1500),
            new Hall("H-C", 800),
            new Hall("H-D", 1200)
        };

        private static Stand[] TypicalStands() => new[]
        {
            new Stand("S-3", 2000),
            new Stand("S-1", 1000),
            new Stand("S-4", 1200),
            new Stand("S-2", 1500),
            new Stand("S-5", 900)
        };

        [Test]
        public void TypicalAssignmentChoosesSmallestSufficientThenId()
        {
            var result = VolleyballRefereeStand.Assign(Pallets, TypicalHalls(), TypicalStands());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasInventory);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(4L, result.TotalHalls);
            Assert.AreEqual(5L, result.TotalStands);
            Assert.AreEqual(4L, result.AssignedHalls);
            Assert.AreEqual(0, result.HallsWithoutStand.Count);

            // Assignments keep the hall event (input) order.
            CollectionAssert.AreEqual(
                new[]
                {
                    new Assignment("H-A", "S-1", 1000),
                    new Assignment("H-B", "S-2", 1500),
                    new Assignment("H-C", "S-5", 900),
                    new Assignment("H-D", "S-4", 1200)
                },
                result.Assignments);
            CollectionAssert.AreEqual(new[] { "S-3" }, result.UnusedStandIds);
        }

        [Test]
        public void BoundaryExactFitKeepsHigherStandFree()
        {
            // Higher free stand stays when the lower one exactly meets the requirement.
            var exact = VolleyballRefereeStand.Assign(
                Pallets,
                new[] { new Hall("H-1", 1000) },
                new[] { new Stand("S-high", 1500), new Stand("S-exact", 1000) });

            Assert.AreEqual(Status.Complete, exact.State);
            CollectionAssert.AreEqual(
                new[] { new Assignment("H-1", "S-exact", 1000) },
                exact.Assignments);
            CollectionAssert.AreEqual(new[] { "S-high" }, exact.UnusedStandIds);

            // The higher stand is still usable for a later hall that needs it.
            var two = VolleyballRefereeStand.Assign(
                Pallets,
                new[] { new Hall("H-1", 1000), new Hall("H-2", 1500) },
                new[] { new Stand("S-high", 1500), new Stand("S-exact", 1000) });

            Assert.AreEqual(Status.Complete, two.State);
            CollectionAssert.AreEqual(
                new[]
                {
                    new Assignment("H-1", "S-exact", 1000),
                    new Assignment("H-2", "S-high", 1500)
                },
                two.Assignments);
            Assert.AreEqual(0, two.UnusedStandIds.Count);
        }

        [Test]
        public void HallsWithoutSufficientStandAreListedInEventOrder()
        {
            var result = VolleyballRefereeStand.Assign(
                Pallets,
                new[]
                {
                    new Hall("H-x", 5000),
                    new Hall("H-y", 1000),
                    new Hall("H-z", 2000)
                },
                new[] { new Stand("S-1", 1000) });

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasInventory);
            Assert.AreEqual(3L, result.TotalHalls);
            Assert.AreEqual(1L, result.TotalStands);
            Assert.AreEqual(1L, result.AssignedHalls);
            CollectionAssert.AreEqual(
                new[] { new Assignment("H-y", "S-1", 1000) },
                result.Assignments);
            CollectionAssert.AreEqual(new[] { "H-x", "H-z" }, result.HallsWithoutStand);
            Assert.AreEqual(0, result.UnusedStandIds.Count);

            var empty = VolleyballRefereeStand.Assign(
                Pallets, new Hall[0], new[] { new Stand("S-1", 1000) });
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasInventory);
            Assert.AreEqual(0L, empty.TotalHalls);
            Assert.AreEqual(0, empty.Assignments.Count);
            Assert.AreEqual(0, empty.HallsWithoutStand.Count);
            CollectionAssert.AreEqual(new[] { "S-1" }, empty.UnusedStandIds);
        }

        [Test]
        public void RejectsInvalidIdentifiersRangesAndOverflow()
        {
            var halls = TypicalHalls();
            var stands = TypicalStands();

            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, null, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, halls, null).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets,
                    new[] { new Hall(null, 1000) }, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets,
                    new[] { new Hall(" ", 1000) }, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets,
                    new[] { new Hall("H-1 ", 1000) }, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets,
                    new[] { new Hall("H-1", 1000), new Hall("H-1", 800) }, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, halls,
                    new[] { new Stand("", 1000) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, halls,
                    new[] { new Stand(" S-1", 1000) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, halls,
                    new[] { new Stand("S-1", 1000), new Stand("S-1", 2000) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets,
                    new[] { new Hall("H-1", 0) }, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets,
                    new[] { new Hall("H-1", -5) }, stands).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, halls,
                    new[] { new Stand("S-1", 0) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballRefereeStand.Assign(Pallets, halls,
                    new[] { new Stand("S-1", long.MinValue) }).State);
            Assert.IsFalse(
                VolleyballRefereeStand.Assign(Pallets, null, stands).HasInventory);

            // Heights are only compared, never added: long.MaxValue is a valid range,
            // it simply has no sufficient stand (Shortage, not InvalidData).
            var extreme = VolleyballRefereeStand.Assign(
                Pallets,
                new[] { new Hall("H-max", long.MaxValue) },
                new[] { new Stand("S-1", long.MaxValue) });
            Assert.AreEqual(Status.Complete, extreme.State);
            CollectionAssert.AreEqual(
                new[] { new Assignment("H-max", "S-1", long.MaxValue) },
                extreme.Assignments);

            var extremeShort = VolleyballRefereeStand.Assign(
                Pallets,
                new[] { new Hall("H-max", long.MaxValue) },
                new[] { new Stand("S-1", long.MaxValue - 1) });
            Assert.AreEqual(Status.Shortage, extremeShort.State);
            CollectionAssert.AreEqual(new[] { "H-max" }, extremeShort.HallsWithoutStand);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = VolleyballRefereeStand.Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasInventory);
            Assert.AreEqual(0, unknown.Assignments.Count);
            Assert.AreEqual(0, unknown.HallsWithoutStand.Count);
            Assert.AreEqual(0, unknown.UnusedStandIds.Count);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);

            var unknownBits = VolleyballRefereeStand.Assign(
                (CargoFit.Feature)8, TypicalHalls(), TypicalStands());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasInventory);

            var none = VolleyballRefereeStand.Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasInventory);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = VolleyballRefereeStand.Assign(
                CargoFit.Feature.Refrigeration, TypicalHalls(), TypicalStands());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasInventory);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = VolleyballRefereeStand.Assign(
                Pallets | CargoFit.Feature.Refrigeration,
                TypicalHalls(), TypicalStands());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(4L, compatibleExtra.AssignedHalls);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndUsesOrdinalOrder()
        {
            var halls = TypicalHalls();
            var stands = TypicalStands();
            var originalHalls = (Hall[])halls.Clone();
            var originalStands = (Stand[])stands.Clone();

            var first = VolleyballRefereeStand.Assign(Pallets, halls, stands);
            var second = VolleyballRefereeStand.Assign(Pallets, halls, stands);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.AssignedHalls, second.AssignedHalls);
            CollectionAssert.AreEqual(first.Assignments, second.Assignments);
            CollectionAssert.AreEqual(first.HallsWithoutStand, second.HallsWithoutStand);
            CollectionAssert.AreEqual(first.UnusedStandIds, second.UnusedStandIds);
            CollectionAssert.AreEqual(originalHalls, halls);
            CollectionAssert.AreEqual(originalStands, stands);

            // Equal heights tie-break by ordinal stand ID: "S-9" < "s-9".
            var tie = VolleyballRefereeStand.Assign(
                Pallets,
                new[] { new Hall("H-1", 1000) },
                new[] { new Stand("s-9", 1000), new Stand("S-9", 1000) });
            CollectionAssert.AreEqual(
                new[] { new Assignment("H-1", "S-9", 1000) },
                tie.Assignments);
            CollectionAssert.AreEqual(new[] { "s-9" }, tie.UnusedStandIds);

            // Two halls with the same requirement are served in input order;
            // the earlier hall takes the ordinal-smaller stand.
            var order = VolleyballRefereeStand.Assign(
                Pallets,
                new[] { new Hall("H-b", 1000), new Hall("H-a", 1000) },
                new[] { new Stand("S-2", 1000), new Stand("S-1", 1000) });
            CollectionAssert.AreEqual(
                new[]
                {
                    new Assignment("H-b", "S-1", 1000),
                    new Assignment("H-a", "S-2", 1000)
                },
                order.Assignments);
        }
    }
}
