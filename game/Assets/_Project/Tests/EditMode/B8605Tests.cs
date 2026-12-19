using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Access = Game.Gameplay.LibraryRunAccess;
using P = Game.Gameplay.LibraryRunAccess.Pallet;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie library run scenario data (WORKING_VALUE).
    public sealed class B8605Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalRouteCountsTemporaryRemovalsAndRestoresOrder()
        {
            var pallets = new[]
            {
                new P("P1", "F-B"),
                new P("P2", "F-C"),
                new P("P3", "F-A"),
                new P("P4", "F-B"),
                new P("P5", "F-A"),
                new P("P6", "F-D")
            };
            var route = new[] { "F-A", "F-B", "F-C", "F-D" };

            var result = Access.Evaluate(Pallets, pallets, route);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Access.Outcome.Success, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNull(result.MissingRouteBranches);
            Assert.AreEqual(4L, result.TotalTemporaryRemovals);
            Assert.AreEqual(3, result.PeakTemporaryRemovals);
            Assert.AreEqual(4, result.Stops.Count);

            // Stop 1: F-A — P1, P2, P4 removed temporarily ahead of P5; P6 untouched behind.
            Assert.AreEqual("F-A", result.Stops[0].BranchId);
            Assert.AreEqual(3, result.Stops[0].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P1", "P2", "P4" }, result.Stops[0].TemporaryRemovedIds);
            CollectionAssert.AreEqual(new[] { "P3", "P5" }, result.Stops[0].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P1", "P2", "P4", "P6" }, result.Stops[0].RestoredOrderIds);

            // Stop 2: F-B — P2 removed temporarily ahead of P4; P6 untouched.
            Assert.AreEqual("F-B", result.Stops[1].BranchId);
            Assert.AreEqual(1, result.Stops[1].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P2" }, result.Stops[1].TemporaryRemovedIds);
            CollectionAssert.AreEqual(new[] { "P1", "P4" }, result.Stops[1].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P2", "P6" }, result.Stops[1].RestoredOrderIds);

            // Stop 3: F-C — direct access at door.
            Assert.AreEqual("F-C", result.Stops[2].BranchId);
            Assert.AreEqual(0, result.Stops[2].TemporaryRemovalCount);
            CollectionAssert.IsEmpty(result.Stops[2].TemporaryRemovedIds);
            CollectionAssert.AreEqual(new[] { "P2" }, result.Stops[2].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P6" }, result.Stops[2].RestoredOrderIds);

            // Stop 4: F-D — direct access at door, trailer empty afterwards.
            Assert.AreEqual("F-D", result.Stops[3].BranchId);
            Assert.AreEqual(0, result.Stops[3].TemporaryRemovalCount);
            CollectionAssert.IsEmpty(result.Stops[3].TemporaryRemovedIds);
            CollectionAssert.AreEqual(new[] { "P6" }, result.Stops[3].DeliveredIds);
            CollectionAssert.IsEmpty(result.Stops[3].RestoredOrderIds);
        }

        [Test]
        public void BoundaryForeignPalletSplitsBranchPallets()
        {
            var pallets = new[]
            {
                new P("P1", "F-A"),
                new P("P2", "F-B"),
                new P("P3", "F-A"),
                new P("P4", "F-C")
            };
            var route = new[] { "F-A", "F-B", "F-C" };

            var result = Access.Evaluate(Pallets, pallets, route);

            Assert.AreEqual(Access.Outcome.Success, result.Status);
            Assert.AreEqual(1L, result.TotalTemporaryRemovals);
            Assert.AreEqual(1, result.PeakTemporaryRemovals);

            Assert.AreEqual(1, result.Stops[0].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P2" }, result.Stops[0].TemporaryRemovedIds);
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, result.Stops[0].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P2", "P4" }, result.Stops[0].RestoredOrderIds);

            Assert.AreEqual(0, result.Stops[1].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P2" }, result.Stops[1].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P4" }, result.Stops[1].RestoredOrderIds);

            Assert.AreEqual(0, result.Stops[2].TemporaryRemovalCount);
            CollectionAssert.AreEqual(new[] { "P4" }, result.Stops[2].DeliveredIds);
            CollectionAssert.IsEmpty(result.Stops[2].RestoredOrderIds);
        }

        [Test]
        public void EmptyLoadAndEmptyStopAreFeasible()
        {
            var empty = Access.Evaluate(Pallets, Array.Empty<P>(), Array.Empty<string>());
            Assert.AreEqual(Access.Outcome.Success, empty.Status);
            Assert.AreEqual(0L, empty.TotalTemporaryRemovals);
            Assert.AreEqual(0, empty.PeakTemporaryRemovals);
            CollectionAssert.IsEmpty(empty.Stops);

            var withEmptyStop = Access.Evaluate(
                Pallets,
                new[] { new P("P1", "F-B") },
                new[] { "F-A", "F-B" });
            Assert.AreEqual(Access.Outcome.Success, withEmptyStop.Status);
            Assert.AreEqual(0L, withEmptyStop.TotalTemporaryRemovals);
            Assert.AreEqual(0, withEmptyStop.PeakTemporaryRemovals);
            Assert.AreEqual("F-A", withEmptyStop.Stops[0].BranchId);
            Assert.AreEqual(0, withEmptyStop.Stops[0].TemporaryRemovalCount);
            CollectionAssert.IsEmpty(withEmptyStop.Stops[0].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P1" }, withEmptyStop.Stops[0].RestoredOrderIds);
            CollectionAssert.AreEqual(new[] { "P1" }, withEmptyStop.Stops[1].DeliveredIds);
            CollectionAssert.IsEmpty(withEmptyStop.Stops[1].RestoredOrderIds);
        }

        [Test]
        public void CargoFitGatePrecedesValidationForAllVerdicts()
        {
            var unknownNull = Access.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Access.Outcome.NotEvaluated, unknownNull.Status);
            Assert.IsNull(unknownNull.Stops);
            Assert.IsNull(unknownNull.TotalTemporaryRemovals);
            Assert.IsNull(unknownNull.PeakTemporaryRemovals);
            Assert.IsNull(unknownNull.MissingRouteBranches);

            var unknownFlag = Access.Evaluate((CargoFit.Feature)16, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Access.Outcome.NotEvaluated, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Stops);

            var incompatibleNone = Access.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Access.Outcome.NotEvaluated, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Stops);
            Assert.IsNull(incompatibleNone.TotalTemporaryRemovals);

            var incompatibleFridge = Access.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleFridge.Fit);
            Assert.AreEqual(Access.Outcome.NotEvaluated, incompatibleFridge.Status);
            Assert.IsNull(incompatibleFridge.Stops);

            var compatibleCombo = Access.Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new[] { new P("P1", "F-A") },
                new[] { "F-A" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleCombo.Fit);
            Assert.AreEqual(Access.Outcome.Success, compatibleCombo.Status);
            Assert.AreEqual(0L, compatibleCombo.TotalTemporaryRemovals);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var validPallets = new[] { new P("P1", "F-A") };
            var validRoute = new[] { "F-A" };

            AssertInvalid(Access.Evaluate(Pallets, null, validRoute), "pallets_null");
            AssertInvalid(Access.Evaluate(Pallets, validPallets, null), "route_null");
            AssertInvalid(Access.Evaluate(Pallets, new[] { new P("", "F-A") }, validRoute), "invalid_pallet_id");
            AssertInvalid(Access.Evaluate(Pallets, new[] { new P(" P1", "F-A") }, validRoute), "invalid_pallet_id");
            AssertInvalid(Access.Evaluate(Pallets, new[] { new P("P1", " ") }, validRoute), "invalid_branch_id");
            AssertInvalid(Access.Evaluate(Pallets, new[] { new P("P1", "F-A ") }, validRoute), "invalid_branch_id");
            AssertInvalid(Access.Evaluate(Pallets, new[] { new P("P1", "F-A"), new P("P1", "F-A") }, validRoute), "duplicate_pallet_id");
            AssertInvalid(Access.Evaluate(Pallets, validPallets, new[] { "" }), "invalid_route_branch_id");
            AssertInvalid(Access.Evaluate(Pallets, validPallets, new[] { "F-A " }), "invalid_route_branch_id");
            AssertInvalid(Access.Evaluate(Pallets, validPallets, new[] { "F-A", "F-A" }), "duplicate_route_branch");
        }

        [Test]
        public void DistinguishesInfeasibleWhenPalletBranchMissingFromRoute()
        {
            var pallets = new[]
            {
                new P("P1", "z-branch"),
                new P("P2", "F-A"),
                new P("P3", "A-branch"),
                new P("P4", "z-branch")
            };
            var result = Access.Evaluate(Pallets, pallets, new[] { "F-A" });

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Access.Outcome.Infeasible, result.Status);
            Assert.AreEqual("branch_not_on_route", result.Error);
            Assert.IsNull(result.Stops);
            Assert.IsNull(result.TotalTemporaryRemovals);
            Assert.IsNull(result.PeakTemporaryRemovals);
            CollectionAssert.AreEqual(new[] { "A-branch", "z-branch" }, result.MissingRouteBranches);

            var noRoute = Access.Evaluate(Pallets, new[] { new P("P1", "F-A") }, Array.Empty<string>());
            Assert.AreEqual(Access.Outcome.Infeasible, noRoute.Status);
            CollectionAssert.AreEqual(new[] { "F-A" }, noRoute.MissingRouteBranches);
        }

        [Test]
        public void OrdinalCaseSensitivitySeparatesBranchesAndPallets()
        {
            var pallets = new[]
            {
                new P("P1", "F-a"),
                new P("p1", "F-A")
            };
            var result = Access.Evaluate(Pallets, pallets, new[] { "F-A", "F-a" });

            Assert.AreEqual(Access.Outcome.Success, result.Status);
            Assert.AreEqual(1L, result.TotalTemporaryRemovals);
            CollectionAssert.AreEqual(new[] { "P1" }, result.Stops[0].TemporaryRemovedIds);
            CollectionAssert.AreEqual(new[] { "p1" }, result.Stops[0].DeliveredIds);
            CollectionAssert.AreEqual(new[] { "P1" }, result.Stops[1].DeliveredIds);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var pallets = new[]
            {
                new P("P1", "F-B"),
                new P("P2", "F-A"),
                new P("P3", "F-B")
            };
            var route = new[] { "F-A", "F-B" };
            var palletsCopy = (P[])pallets.Clone();
            var routeCopy = (string[])route.Clone();

            var first = Access.Evaluate(Pallets, pallets, route);
            var second = Access.Evaluate(Pallets, pallets, route);

            Assert.AreEqual(Access.Outcome.Success, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.TotalTemporaryRemovals, second.TotalTemporaryRemovals);
            Assert.AreEqual(first.PeakTemporaryRemovals, second.PeakTemporaryRemovals);
            Assert.AreEqual(first.Stops.Count, second.Stops.Count);
            for (int i = 0; i < first.Stops.Count; i++)
            {
                Assert.AreEqual(first.Stops[i].BranchId, second.Stops[i].BranchId);
                CollectionAssert.AreEqual(first.Stops[i].TemporaryRemovedIds, second.Stops[i].TemporaryRemovedIds);
                CollectionAssert.AreEqual(first.Stops[i].DeliveredIds, second.Stops[i].DeliveredIds);
                CollectionAssert.AreEqual(first.Stops[i].RestoredOrderIds, second.Stops[i].RestoredOrderIds);
            }

            CollectionAssert.AreEqual(palletsCopy, pallets);
            CollectionAssert.AreEqual(routeCopy, route);
            Assert.IsTrue(first.Stops is IList<Access.StopPlan> stopList && stopList.IsReadOnly);
            Assert.IsTrue(first.Stops[0].TemporaryRemovedIds is IList<string> removedList && removedList.IsReadOnly);
        }

        private static void AssertInvalid(Access.Result result, string expectedError)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Access.Outcome.InvalidData, result.Status);
            Assert.AreEqual(expectedError, result.Error);
            Assert.IsNull(result.Stops);
            Assert.IsNull(result.TotalTemporaryRemovals);
            Assert.IsNull(result.PeakTemporaryRemovals);
            Assert.IsNull(result.MissingRouteBranches);
        }
    }
}
