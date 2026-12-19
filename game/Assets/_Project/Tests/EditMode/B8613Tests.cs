using System;
using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.LibraryRunSwap.Crate;
using FailReason = Game.Gameplay.LibraryRunSwap.FailReason;
using Outcome = Game.Gameplay.LibraryRunSwap.Outcome;
using Stop = Game.Gameplay.LibraryRunSwap.Stop;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie library-run crates, windows and capacities.
    public sealed class B8613Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Crate Box(string id, string branch, long grams = 12000, long mm = 400) =>
            new Crate(id, branch, grams, mm);

        private static Stop Visit(string id, string branch, long arrival, long from, long to,
            long service, string[] issue, Crate[] collect) =>
            new Stop(id, branch, arrival, from, to, service, issue, collect);

        [Test]
        public void TypicalRouteIssuesThenCollectsAndReportsPeak()
        {
            var onboard = new[]
            {
                Box("S-kn-2", "Knyszyn"),
                Box("S-kn-1", "Knyszyn"),
                Box("S-mo-1", "Monki"),
                Box("S-go-1", "Goniadz")
            };
            var stops = new[]
            {
                Visit("p1", "Knyszyn", 500, 480, 600, 20,
                    new[] { "S-kn-2", "S-kn-1" },
                    new[] { Box("Z-kn-1", "Knyszyn", 9000, 380) }),
                Visit("p2", "Monki", 540, 520, 640, 25,
                    new[] { "S-mo-1" },
                    new[] { Box("Z-mo-2", "Monki"), Box("Z-mo-1", "Monki") }),
                Visit("p3", "Goniadz", 580, 560, 700, 15,
                    new[] { "S-go-1" },
                    new[] { Box("Z-go-1", "Goniadz") })
            };

            var result = LibraryRunSwap.Evaluate(Pallets, 6, onboard, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(FailReason.None, result.Plan.Reason);
            Assert.AreEqual(4L, result.Plan.StartOccupancy);
            Assert.AreEqual(4L, result.Plan.PeakOccupancy);
            Assert.AreEqual(4L, result.Plan.FinalOccupancy);
            Assert.IsNull(result.Plan.FirstOverflowStop);
            Assert.IsNull(result.Plan.FirstWindowMissStop);
            Assert.AreEqual(3, result.Plan.Stops.Count);

            Assert.AreEqual(500L, result.Plan.Stops[0].ServiceStartMinute);
            Assert.AreEqual(520L, result.Plan.Stops[0].ServiceEndMinute);
            Assert.AreEqual(2L, result.Plan.Stops[0].OccupancyAfterIssue);
            Assert.AreEqual(3L, result.Plan.Stops[0].OccupancyAfterCollect);
            CollectionAssert.AreEqual(new[] { "S-kn-2", "S-kn-1" }, result.Plan.Stops[0].IssuedIds);
            CollectionAssert.AreEqual(new[] { "Z-kn-1" }, result.Plan.Stops[0].CollectedIds);

            Assert.AreEqual(2L, result.Plan.Stops[1].OccupancyAfterIssue);
            Assert.AreEqual(4L, result.Plan.Stops[1].OccupancyAfterCollect);
            Assert.AreEqual(3L, result.Plan.Stops[2].OccupancyAfterIssue);
            Assert.AreEqual(4L, result.Plan.Stops[2].OccupancyAfterCollect);
            CollectionAssert.AreEqual(new[] { "Z-go-1", "Z-kn-1", "Z-mo-1", "Z-mo-2" },
                result.Plan.RemainingIds);
            Assert.AreEqual(45000L, result.Plan.FinalMassGrams);
        }

        [Test]
        public void FullVehicleSwapsTheSameNumberOfCrates()
        {
            var onboard = new[]
            {
                Box("A", "Knyszyn"), Box("B", "Knyszyn"),
                Box("C", "Knyszyn"), Box("D", "Knyszyn")
            };
            var stops = new[]
            {
                Visit("full", "Knyszyn", 510, 480, 600, 30,
                    new[] { "A", "B", "C", "D" },
                    new[] { Box("W", "Knyszyn"), Box("X", "Knyszyn"),
                        Box("Y", "Knyszyn"), Box("Z", "Knyszyn") })
            };

            var result = LibraryRunSwap.Evaluate(Pallets, 4, onboard, stops);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(4L, result.Plan.StartOccupancy);
            Assert.AreEqual(4L, result.Plan.PeakOccupancy);
            Assert.AreEqual(4L, result.Plan.FinalOccupancy);
            Assert.AreEqual(0L, result.Plan.Stops[0].OccupancyAfterIssue);
            Assert.AreEqual(4L, result.Plan.Stops[0].OccupancyAfterCollect);
            Assert.IsNull(result.Plan.FirstOverflowStop);
            CollectionAssert.AreEqual(new[] { "W", "X", "Y", "Z" }, result.Plan.RemainingIds);
        }

        [Test]
        public void PeakIncludesStartAndFirstOverflowStop()
        {
            var startOver = LibraryRunSwap.Evaluate(Pallets, 2,
                new[] { Box("A", "Knyszyn"), Box("B", "Knyszyn"), Box("C", "Knyszyn") },
                Array.Empty<Stop>());
            Assert.AreEqual(Outcome.Infeasible, startOver.Status);
            Assert.AreEqual(FailReason.Capacity, startOver.Plan.Reason);
            Assert.AreEqual(3L, startOver.Plan.PeakOccupancy);
            Assert.AreEqual(-1, startOver.Plan.FirstOverflowStop);

            var later = LibraryRunSwap.Evaluate(Pallets, 3,
                new[] { Box("A", "Knyszyn"), Box("B", "Monki") },
                new[]
                {
                    Visit("p1", "Knyszyn", 500, 480, 600, 10,
                        new[] { "A" }, Array.Empty<Crate>()),
                    Visit("p2", "Monki", 530, 480, 600, 10,
                        Array.Empty<string>(),
                        new[] { Box("C", "Monki"), Box("D", "Monki"), Box("E", "Monki") })
                });
            Assert.AreEqual(Outcome.Infeasible, later.Status);
            Assert.AreEqual(FailReason.Capacity, later.Plan.Reason);
            Assert.AreEqual(4L, later.Plan.PeakOccupancy);
            Assert.AreEqual(1, later.Plan.FirstOverflowStop);
            Assert.AreEqual(1L, later.Plan.Stops[0].OccupancyAfterCollect);
            Assert.AreEqual(4L, later.Plan.Stops[1].OccupancyAfterCollect);
        }

        [Test]
        public void ServiceMayEndExactlyAtWindowClose()
        {
            var result = LibraryRunSwap.Evaluate(Pallets, 2,
                new[] { Box("A", "Knyszyn") },
                new[]
                {
                    Visit("edge", "Knyszyn", 450, 480, 525, 45,
                        new[] { "A" }, new[] { Box("B", "Knyszyn") })
                });
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(480L, result.Plan.Stops[0].ServiceStartMinute);
            Assert.AreEqual(525L, result.Plan.Stops[0].ServiceEndMinute);
        }

        [Test]
        public void MissedWindowIsInfeasibleWithoutCapacityFailure()
        {
            var result = LibraryRunSwap.Evaluate(Pallets, 2,
                new[] { Box("A", "Knyszyn") },
                new[]
                {
                    Visit("late", "Knyszyn", 520, 480, 525, 10,
                        new[] { "A" }, Array.Empty<Crate>())
                });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(FailReason.WindowMiss, result.Plan.Reason);
            Assert.AreEqual(0, result.Plan.FirstWindowMissStop);
            Assert.AreEqual(0, result.Plan.Stops.Count);
            Assert.AreEqual(1L, result.Plan.PeakOccupancy);
        }

        [Test]
        public void CargoFitBlocksBeforeValidation()
        {
            var unknown = LibraryRunSwap.Evaluate(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Plan);

            var unknownBit = LibraryRunSwap.Evaluate((CargoFit.Feature)8, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownBit.Status);
            Assert.IsNull(unknownBit.Plan);

            var blocked = LibraryRunSwap.Evaluate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.Blocked, blocked.Status);
            Assert.IsNull(blocked.Plan);

            var compatible = LibraryRunSwap.Evaluate(Pallets, 1, Array.Empty<Crate>(),
                Array.Empty<Stop>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Success, compatible.Status);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var emptyStops = Array.Empty<Stop>();
            var one = new[] { Box("A", "Knyszyn") };
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, -1, one, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, null, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, one, null).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, new[] { Box(" ", "Knyszyn") }, emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, new[] { Box("A", "Knyszyn"), Box("A", "Monki") },
                    emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, new[] { Box("A", "Knyszyn", 0, 400) },
                    emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, new[] { Box("A", "Knyszyn", 12000, 0) },
                    emptyStops).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, one, new[]
                {
                    Visit("p1", "Knyszyn", 500, 480, 480, 10, new[] { "A" }, Array.Empty<Crate>())
                }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, one, new[]
                {
                    Visit("p1", "Monki", 500, 480, 600, 10, new[] { "A" }, Array.Empty<Crate>())
                }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, one, new[]
                {
                    Visit("p1", "Knyszyn", 500, 480, 600, 10, new[] { "missing" }, Array.Empty<Crate>())
                }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, one, new[]
                {
                    Visit("p1", "Knyszyn", 500, 480, 600, 10, new[] { "A" },
                        new[] { Box("A", "Knyszyn") })
                }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2,
                    new[] { Box("A", "Knyszyn", long.MaxValue, 400) },
                    new[]
                    {
                        Visit("p1", "Knyszyn", 500, 480, 600, 10, Array.Empty<string>(),
                            new[] { Box("B", "Knyszyn", 1, 400) })
                    }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                LibraryRunSwap.Evaluate(Pallets, 2, one, new[]
                {
                    Visit("p1", "Knyszyn", long.MaxValue, 0, long.MaxValue, 1,
                        Array.Empty<string>(), Array.Empty<Crate>())
                }).Status);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var onboard = new[] { Box("B", "Knyszyn"), Box("A", "Knyszyn") };
            var issue = new[] { "B" };
            var collect = new[] { Box("C", "Knyszyn") };
            var stops = new[]
            {
                Visit("p1", "Knyszyn", 500, 480, 600, 20, issue, collect)
            };
            var onboardBefore = (Crate[])onboard.Clone();
            var issueBefore = (string[])issue.Clone();
            var collectBefore = (Crate[])collect.Clone();

            var first = LibraryRunSwap.Evaluate(Pallets, 3, onboard, stops);
            var second = LibraryRunSwap.Evaluate(Pallets, 3, onboard, stops);
            Assert.AreEqual(Outcome.Success, first.Status);
            Assert.AreEqual(first.Plan.PeakOccupancy, second.Plan.PeakOccupancy);
            Assert.AreEqual(first.Plan.FinalOccupancy, second.Plan.FinalOccupancy);
            CollectionAssert.AreEqual(first.Plan.RemainingIds, second.Plan.RemainingIds);
            CollectionAssert.AreEqual(onboardBefore, onboard);
            CollectionAssert.AreEqual(issueBefore, issue);
            CollectionAssert.AreEqual(collectBefore, collect);
            Assert.AreEqual("B", onboard[0].Id);
            Assert.AreEqual("A", onboard[1].Id);
        }
    }
}
