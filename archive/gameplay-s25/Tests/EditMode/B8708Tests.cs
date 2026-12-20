using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.DairyHaulDoor;
using static Game.Gameplay.DairyHaulDoor.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional course and door openings, times in continuous simulation
    // minutes, half-open intervals [from, to).
    public class B8708Tests
    {
        static readonly Feature? Declared = Pallets | Refrigeration;

        static readonly string[] Doors = { "L", "P" };

        [Test]
        public void TypicalResultIsExact()
        {
            // Course [480, 600). o1 clips to [480, 500), o2 to [495, 520) — overlap merges
            // into [480, 520); o3 is [530, 560). Total 40 + 30 = 70, longest 40 at [480, 520).
            var openings = new[]
            {
                new Opening("o1", "L", 470, 500),
                new Opening("o2", "P", 495, 520),
                new Opening("o3", "L", 530, 560),
            };
            var (status, report) = Evaluate(Declared, 480, 600, Doors, openings);
            Assert.AreEqual(Computed, status);
            Assert.IsTrue(report.HasValue);
            Assert.AreEqual(70L, report.Value.TotalOpenMinutes);
            Assert.AreEqual(40L, report.Value.LongestContinuousMinutes);
            Assert.AreEqual(480L, report.Value.LongestFrom);
            Assert.AreEqual(520L, report.Value.LongestTo);
            Assert.AreEqual(2, report.Value.Periods.Count);
            Assert.AreEqual((480L, 520L), report.Value.Periods[0]);
            Assert.AreEqual((530L, 560L), report.Value.Periods[1]);
        }

        [Test]
        public void TouchingOpeningsFormOnePeriodWithoutBreak()
        {
            // [0, 10) and [10, 20) of different doors touch -> one period [0, 20).
            // o3 ends exactly at the course boundary (allowed) -> [25, 30).
            var openings = new[]
            {
                new Opening("o1", "L", 0, 10),
                new Opening("o2", "P", 10, 20),
                new Opening("o3", "L", 25, 30),
            };
            var (status, report) = Evaluate(Declared, 0, 30, Doors, openings);
            Assert.AreEqual(Computed, status);
            Assert.AreEqual(25L, report.Value.TotalOpenMinutes);
            Assert.AreEqual(20L, report.Value.LongestContinuousMinutes);
            Assert.AreEqual(0L, report.Value.LongestFrom);
            Assert.AreEqual(20L, report.Value.LongestTo);
            Assert.AreEqual(2, report.Value.Periods.Count);
            Assert.AreEqual((0L, 20L), report.Value.Periods[0]);
            Assert.AreEqual((25L, 30L), report.Value.Periods[1]);
        }

        [Test]
        public void OpeningsAreClippedToTheCourseWindow()
        {
            // o1 entirely before and o2 entirely after the course are dropped (also one
            // starting exactly at courseEnd); o3 spans the whole course and clips to it.
            var openings = new[]
            {
                new Opening("o1", "L", 0, 50),    // entirely before the course -> dropped
                new Opening("o2", "P", 250, 300), // entirely after the course -> dropped
                new Opening("o3", "L", 50, 250),  // spans the course -> clips to [100, 200)
                new Opening("o4", "P", 200, 260), // starts exactly at courseEnd -> dropped
            };
            var (status, report) = Evaluate(Declared, 100, 200, Doors, openings);
            Assert.AreEqual(Computed, status);
            Assert.AreEqual(100L, report.Value.TotalOpenMinutes);
            Assert.AreEqual(100L, report.Value.LongestContinuousMinutes);
            Assert.AreEqual(100L, report.Value.LongestFrom);
            Assert.AreEqual(200L, report.Value.LongestTo);
            Assert.AreEqual(1, report.Value.Periods.Count);
        }

        [Test]
        public void InvalidDataIsReportedWithoutResult()
        {
            var ok = new[] { new Opening("o1", "L", 0, 10) };
            Verify(InvalidData, Evaluate(Declared, -1, 10, Doors, ok));
            Verify(InvalidData, Evaluate(Declared, 10, 10, Doors, ok));
            Verify(InvalidData, Evaluate(Declared, 20, 10, Doors, ok));
            Verify(InvalidData, Evaluate(Declared, 0, 10, null, ok));
            Verify(InvalidData, Evaluate(Declared, 0, 10, Doors, null));
            Verify(InvalidData, Evaluate(Declared, 0, 10, new[] { "L", "L" }, ok));      // duplicate door
            Verify(InvalidData, Evaluate(Declared, 0, 10, new[] { " " }, ok));           // blank door
            Verify(InvalidData, Evaluate(Declared, 0, 10, new[] { "L" }, new[] { new Opening("o1", "X", 0, 10) })); // unknown door
            Verify(InvalidData, Evaluate(Declared, 0, 10, Doors, new[] { new Opening(" ", "L", 0, 10) }));         // blank id
            Verify(InvalidData, Evaluate(Declared, 0, 10, Doors, new[] { new Opening("o1", "L", 0, 10), new Opening("o1", "P", 5, 8) })); // duplicate id
            Verify(InvalidData, Evaluate(Declared, 0, 10, Doors, new[] { new Opening("o1", "L", -1, 10) }));      // negative from
            Verify(InvalidData, Evaluate(Declared, 0, 10, Doors, new[] { new Opening("o1", "L", 10, 10) }));      // empty interval
            Verify(InvalidData, Evaluate(Declared, 0, 10, Doors, new[] { new Opening("o1", "L", 12, 10) }));      // to <= from
        }

        [Test]
        public void CargoFitVerdictsReturnVerdictWithoutResult()
        {
            var ok = new[] { new Opening("o1", "L", 0, 10) };
            Verify(Unknown, Evaluate(null, 0, 30, Doors, ok));
            Verify(Unknown, Evaluate((Feature)8 | Pallets, 0, 30, Doors, ok));
            Verify(Incompatible, Evaluate(Pallets, 0, 30, Doors, ok));
            Verify(Incompatible, Evaluate(LooseBulk, 0, 30, Doors, ok));
            // Extra declared features do not break compatibility.
            var (status, report) = Evaluate(Pallets | Refrigeration | LooseBulk, 0, 30, Doors, ok);
            Assert.AreEqual(Computed, status);
            Assert.AreEqual(10L, report.Value.TotalOpenMinutes);
        }

        [Test]
        public void NoOpeningsInsideTheCourseIsInfeasibleNotInvalidData()
        {
            var openings = new[]
            {
                new Opening("o1", "L", 0, 10),   // before the course
                new Opening("o2", "P", 40, 50),  // after the course
            };
            var (status, report) = Evaluate(Declared, 20, 30, Doors, openings);
            Assert.AreEqual(NoOpenings, status);
            Assert.IsFalse(report.HasValue);
        }

        [Test]
        public void RepeatedEvaluationIsStableAndInputUnchanged()
        {
            var openings = new List<Opening>
            {
                new Opening("o2", "P", 495, 520),
                new Opening("o1", "L", 470, 500),
                new Opening("o3", "L", 530, 560),
            };
            var snapshot = openings.ToArray();
            var first = Evaluate(Declared, 480, 600, Doors, openings);
            var second = Evaluate(Declared, 480, 600, Doors, openings);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Report.Value.TotalOpenMinutes, second.Report.Value.TotalOpenMinutes);
            Assert.AreEqual(first.Report.Value.LongestContinuousMinutes, second.Report.Value.LongestContinuousMinutes);
            Assert.AreEqual(first.Report.Value.LongestFrom, second.Report.Value.LongestFrom);
            Assert.AreEqual(first.Report.Value.LongestTo, second.Report.Value.LongestTo);
            CollectionAssert.AreEqual(first.Report.Value.Periods, second.Report.Value.Periods);
            // Input list untouched: same order, same contents.
            Assert.AreEqual(snapshot.Length, openings.Count);
            for (int i = 0; i < snapshot.Length; i++)
                Assert.AreEqual(snapshot[i], openings[i]);
        }

        [Test]
        public void ExtremeMinutesDoNotOverflow()
        {
            // Whole course open: total and longest equal long.MaxValue, no exception.
            var full = new[] { new Opening("o1", "L", 0, long.MaxValue) };
            var (s1, r1) = Evaluate(Declared, 0, long.MaxValue, Doors, full);
            Assert.AreEqual(Computed, s1);
            Assert.AreEqual(long.MaxValue, r1.Value.TotalOpenMinutes);
            Assert.AreEqual(long.MaxValue, r1.Value.LongestContinuousMinutes);

            // Course at the very end of the timeline, opening spans it entirely.
            var tail = new[] { new Opening("o1", "L", 0, long.MaxValue) };
            var (s2, r2) = Evaluate(Declared, long.MaxValue - 10, long.MaxValue, Doors, tail);
            Assert.AreEqual(Computed, s2);
            Assert.AreEqual(10L, r2.Value.TotalOpenMinutes);
            Assert.AreEqual(10L, r2.Value.LongestContinuousMinutes);
            Assert.AreEqual(long.MaxValue - 10, r2.Value.LongestFrom);
            Assert.AreEqual(long.MaxValue, r2.Value.LongestTo);
        }

        static void Verify(Outcome status, (Outcome Status, Report? Report) result)
        {
            Assert.AreEqual(status, result.Status);
            Assert.IsFalse(result.Report.HasValue);
        }
    }
}
