using System;
using Game.Gameplay;
using NUnit.Framework;
using Assignment = Game.Gameplay.EventHireRepair.Assignment;
using FaultType = Game.Gameplay.EventHireRepair.FaultType;
using Outcome = Game.Gameplay.EventHireRepair.Outcome;
using Report = Game.Gameplay.EventHireRepair.Report;
using Result = Game.Gameplay.EventHireRepair.Result;
using Station = Game.Gameplay.EventHireRepair.Station;
using ValidationError = Game.Gameplay.EventHireRepair.ValidationError;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie event-hire repair minutes.
    public sealed class B9114Tests
    {
        [Test]
        public void TypicalReportsAssignEarliestCompatibleStation()
        {
            Result result = EventHireRepair.Assign(TypicalFaults(), TypicalStations(), TypicalReports());

            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(ValidationError.None, result.Error);
            Assert.IsNull(result.ErrorDetail);
            Assert.AreEqual(4, result.Reports.Count);
            Assert.AreEqual("STOL-01", result.Reports[0].Id);
            Assert.AreEqual("STOL-02", result.Reports[1].Id);
            Assert.AreEqual("STOL-03", result.Reports[2].Id);
            Assert.AreEqual("STOL-04", result.Reports[3].Id);
            Assert.AreEqual(4, result.Assignments.Count);
            Assert.AreEqual(0, result.UnassignedTableIds.Count);

            // STOL-01 FT-BLAT@100: A and C both start 100; ordinal ST-BIAL-A wins; end 140.
            AssertAssignment(result.Assignments[0], "STOL-01", "ST-BIAL-A", "FT-BLAT", 100, 100, 140);
            // STOL-02 FT-OKUCIE@105: only B, free from 90; start 105; end 120.
            AssertAssignment(result.Assignments[1], "STOL-02", "ST-BIAL-B", "FT-OKUCIE", 105, 105, 120);
            // STOL-03 FT-NOGA@110: A starts 140, B starts 120; earliest B; end 145.
            AssertAssignment(result.Assignments[2], "STOL-03", "ST-BIAL-B", "FT-NOGA", 110, 120, 145);
            // STOL-04 FT-BLAT@112: A starts 140, C starts 112; earliest C; end 152.
            AssertAssignment(result.Assignments[3], "STOL-04", "ST-SUW-C", "FT-BLAT", 112, 112, 152);
        }

        [Test]
        public void FirstUnmatchedTableDoesNotBlockTheNext()
        {
            var reports = new[]
            {
                new Report("STOL-X", "FT-LAKIER", 100),
                new Report("STOL-Y", "FT-NOGA", 101),
                new Report("STOL-Z", "FT-OKUCIE", 102)
            };

            Result result = EventHireRepair.Assign(TypicalFaults(), TypicalStations(), reports);

            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(3, result.Reports.Count);
            Assert.AreEqual("STOL-X", result.Reports[0].Id);
            Assert.AreEqual("STOL-Y", result.Reports[1].Id);
            Assert.AreEqual("STOL-Z", result.Reports[2].Id);
            Assert.AreEqual(1, result.UnassignedTableIds.Count);
            Assert.AreEqual("STOL-X", result.UnassignedTableIds[0]);
            Assert.AreEqual(2, result.Assignments.Count);
            // STOL-Y FT-NOGA@101: A and B both start 101; ordinal ST-BIAL-A; end 126.
            AssertAssignment(result.Assignments[0], "STOL-Y", "ST-BIAL-A", "FT-NOGA", 101, 101, 126);
            // STOL-Z FT-OKUCIE@102: only B, still free from 90; start 102; end 117.
            AssertAssignment(result.Assignments[1], "STOL-Z", "ST-BIAL-B", "FT-OKUCIE", 102, 102, 117);
        }

        [Test]
        public void StationTieUsesOrdinalIdAndEarlierFreeBeatsSmallerId()
        {
            var faults = new[] { new FaultType("FT-NOGA", 25) };
            var laterIdFirst = new[]
            {
                new Station("ST-Z", 10, new[] { "FT-NOGA" }),
                new Station("ST-A", 10, new[] { "FT-NOGA" })
            };
            Result tie = EventHireRepair.Assign(
                faults,
                laterIdFirst,
                new[] { new Report("STOL-T", "FT-NOGA", 10) });
            Assert.AreEqual(Outcome.Scheduled, tie.Status);
            AssertAssignment(tie.Assignments[0], "STOL-T", "ST-A", "FT-NOGA", 10, 10, 35);

            var earlierLargerId = new[]
            {
                new Station("ST-A", 50, new[] { "FT-NOGA" }),
                new Station("ST-Z", 10, new[] { "FT-NOGA" })
            };
            Result earliest = EventHireRepair.Assign(
                faults,
                earlierLargerId,
                new[] { new Report("STOL-E", "FT-NOGA", 10) });
            Assert.AreEqual(Outcome.Scheduled, earliest.Status);
            AssertAssignment(earliest.Assignments[0], "STOL-E", "ST-Z", "FT-NOGA", 10, 10, 35);

            Result wait = EventHireRepair.Assign(
                faults,
                new[] { new Station("ST-A", 40, new[] { "FT-NOGA" }) },
                new[]
                {
                    new Report("STOL-1", "FT-NOGA", 10),
                    new Report("STOL-2", "FT-NOGA", 20)
                });
            Assert.AreEqual(Outcome.Scheduled, wait.Status);
            AssertAssignment(wait.Assignments[0], "STOL-1", "ST-A", "FT-NOGA", 10, 40, 65);
            // Half-open [40, 65): the next table starts exactly at 65.
            AssertAssignment(wait.Assignments[1], "STOL-2", "ST-A", "FT-NOGA", 20, 65, 90);
        }

        [Test]
        public void EmptyReportsAreNoSolutionAndAllUnmatchedStayScheduled()
        {
            Result empty = EventHireRepair.Assign(
                TypicalFaults(),
                TypicalStations(),
                Array.Empty<Report>());
            Assert.AreEqual(Outcome.NoSolution, empty.Status);
            Assert.AreEqual(ValidationError.None, empty.Error);
            Assert.IsNotNull(empty.ErrorDetail);
            Assert.AreEqual(0, empty.Assignments.Count);
            Assert.AreEqual(0, empty.UnassignedTableIds.Count);
            Assert.AreEqual(0, empty.Reports.Count);

            Result unmatched = EventHireRepair.Assign(
                TypicalFaults(),
                TypicalStations(),
                new[]
                {
                    new Report("STOL-L1", "FT-LAKIER", 80),
                    new Report("STOL-L2", "FT-LAKIER", 90)
                });
            Assert.AreEqual(Outcome.Scheduled, unmatched.Status);
            Assert.AreEqual(0, unmatched.Assignments.Count);
            Assert.AreEqual(2, unmatched.UnassignedTableIds.Count);
            Assert.AreEqual("STOL-L1", unmatched.UnassignedTableIds[0]);
            Assert.AreEqual("STOL-L2", unmatched.UnassignedTableIds[1]);
        }

        [Test]
        public void RejectsInvalidDataDistinctFromNoSolution()
        {
            FaultType[] faults = TypicalFaults();
            Station[] stations = TypicalStations();
            Report[] reports = TypicalReports();

            AssertInvalid(EventHireRepair.Assign(null, stations, reports), ValidationError.NullInput);
            AssertInvalid(EventHireRepair.Assign(faults, null, reports), ValidationError.NullInput);
            AssertInvalid(EventHireRepair.Assign(faults, stations, null), ValidationError.NullInput);
            AssertInvalid(
                EventHireRepair.Assign(
                    new[] { new FaultType(" FT-BLAT", 40) },
                    stations,
                    reports),
                ValidationError.InvalidFaultType);
            AssertInvalid(
                EventHireRepair.Assign(
                    new[] { new FaultType("FT-BLAT", 0) },
                    Array.Empty<Station>(),
                    Array.Empty<Report>()),
                ValidationError.InvalidFaultType);
            AssertInvalid(
                EventHireRepair.Assign(
                    new[] { new FaultType("FT-BLAT", 40), new FaultType("FT-BLAT", 41) },
                    Array.Empty<Station>(),
                    Array.Empty<Report>()),
                ValidationError.DuplicateFaultTypeId);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    new[] { new Station("ST-BIAL-A ", 100, new[] { "FT-BLAT" }) },
                    Array.Empty<Report>()),
                ValidationError.InvalidStation);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    new[] { new Station("ST-BIAL-A", -1, new[] { "FT-BLAT" }) },
                    Array.Empty<Report>()),
                ValidationError.InvalidStation);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    new[] { new Station("ST-BIAL-A", 100, null) },
                    Array.Empty<Report>()),
                ValidationError.InvalidStation);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    new[] { new Station("ST-BIAL-A", 100, new[] { "FT-BLAT", "FT-BLAT" }) },
                    Array.Empty<Report>()),
                ValidationError.InvalidStation);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    new[]
                    {
                        new Station("ST-BIAL-A", 100, new[] { "FT-BLAT" }),
                        new Station("ST-BIAL-A", 110, new[] { "FT-NOGA" })
                    },
                    Array.Empty<Report>()),
                ValidationError.DuplicateStationId);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    new[] { new Station("ST-BIAL-A", 100, new[] { "FT-BRAK" }) },
                    Array.Empty<Report>()),
                ValidationError.UnknownFaultType);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    stations,
                    new[] { new Report("STOL-01", "FT-BLAT", -4) }),
                ValidationError.InvalidReport);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    stations,
                    new[] { new Report(" STOL-01", "FT-BLAT", 100) }),
                ValidationError.InvalidReport);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    stations,
                    new[]
                    {
                        new Report("STOL-01", "FT-BLAT", 100),
                        new Report("STOL-01", "FT-NOGA", 110)
                    }),
                ValidationError.DuplicateReportId);
            AssertInvalid(
                EventHireRepair.Assign(
                    faults,
                    stations,
                    new[] { new Report("STOL-01", "FT-BRAK", 100) }),
                ValidationError.UnknownFaultType);
        }

        [Test]
        public void RepairEndOverflowIsInvalidData()
        {
            Result overflow = EventHireRepair.Assign(
                new[] { new FaultType("FT-BLAT", 10) },
                new[] { new Station("ST-MAX", long.MaxValue - 5, new[] { "FT-BLAT" }) },
                new[] { new Report("STOL-OV", "FT-BLAT", 0) });
            AssertInvalid(overflow, ValidationError.ArithmeticOverflow);

            Result fits = EventHireRepair.Assign(
                new[] { new FaultType("FT-BLAT", 5) },
                new[] { new Station("ST-MAX", long.MaxValue - 5, new[] { "FT-BLAT" }) },
                new[] { new Report("STOL-OK", "FT-BLAT", 0) });
            Assert.AreEqual(Outcome.Scheduled, fits.Status);
            AssertAssignment(fits.Assignments[0], "STOL-OK", "ST-MAX", "FT-BLAT", 0, long.MaxValue - 5, long.MaxValue);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            FaultType[] faults = TypicalFaults();
            string[] capsA = { "FT-BLAT", "FT-NOGA" };
            string[] capsB = { "FT-NOGA", "FT-OKUCIE" };
            string[] capsC = { "FT-BLAT" };
            var stations = new[]
            {
                new Station("ST-BIAL-A", 100, capsA),
                new Station("ST-BIAL-B", 90, capsB),
                new Station("ST-SUW-C", 100, capsC)
            };
            Report[] reports = TypicalReports();
            var faultSnapshot = (FaultType[])faults.Clone();
            var stationSnapshot = (Station[])stations.Clone();
            var reportSnapshot = (Report[])reports.Clone();
            var capsASnapshot = (string[])capsA.Clone();
            var capsBSnapshot = (string[])capsB.Clone();
            var capsCSnapshot = (string[])capsC.Clone();

            Result first = EventHireRepair.Assign(faults, stations, reports);
            Result second = EventHireRepair.Assign(faults, stations, reports);

            Assert.AreEqual(Outcome.Scheduled, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Assignments.Count, second.Assignments.Count);
            Assert.AreEqual(first.UnassignedTableIds.Count, second.UnassignedTableIds.Count);
            Assert.AreEqual(first.Reports.Count, second.Reports.Count);
            for (int i = 0; i < first.Assignments.Count; i++)
                Assert.AreEqual(first.Assignments[i], second.Assignments[i]);
            CollectionAssert.AreEqual(first.UnassignedTableIds, second.UnassignedTableIds);
            for (int i = 0; i < first.Reports.Count; i++)
                Assert.AreEqual(first.Reports[i], second.Reports[i]);

            CollectionAssert.AreEqual(faultSnapshot, faults);
            CollectionAssert.AreEqual(stationSnapshot, stations);
            CollectionAssert.AreEqual(reportSnapshot, reports);
            CollectionAssert.AreEqual(capsASnapshot, capsA);
            CollectionAssert.AreEqual(capsBSnapshot, capsB);
            CollectionAssert.AreEqual(capsCSnapshot, capsC);
        }

        private static FaultType[] TypicalFaults() => new[]
        {
            new FaultType("FT-BLAT", 40),
            new FaultType("FT-NOGA", 25),
            new FaultType("FT-OKUCIE", 15),
            new FaultType("FT-LAKIER", 50)
        };

        private static Station[] TypicalStations() => new[]
        {
            new Station("ST-BIAL-A", 100, new[] { "FT-BLAT", "FT-NOGA" }),
            new Station("ST-BIAL-B", 90, new[] { "FT-NOGA", "FT-OKUCIE" }),
            new Station("ST-SUW-C", 100, new[] { "FT-BLAT" })
        };

        private static Report[] TypicalReports() => new[]
        {
            new Report("STOL-01", "FT-BLAT", 100),
            new Report("STOL-02", "FT-OKUCIE", 105),
            new Report("STOL-03", "FT-NOGA", 110),
            new Report("STOL-04", "FT-BLAT", 112)
        };

        private static void AssertInvalid(Result result, ValidationError expectedError)
        {
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(expectedError, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.AreEqual(0, result.Assignments.Count);
            Assert.AreEqual(0, result.UnassignedTableIds.Count);
            Assert.AreEqual(0, result.Reports.Count);
        }

        private static void AssertAssignment(
            Assignment actual,
            string tableId,
            string stationId,
            string faultTypeId,
            long reportMinute,
            long startMinute,
            long endMinute)
        {
            Assert.AreEqual(tableId, actual.TableId);
            Assert.AreEqual(stationId, actual.StationId);
            Assert.AreEqual(faultTypeId, actual.FaultTypeId);
            Assert.AreEqual(reportMinute, actual.ReportMinute);
            Assert.AreEqual(startMinute, actual.StartMinute);
            Assert.AreEqual(endMinute, actual.EndMinute);
        }
    }
}
