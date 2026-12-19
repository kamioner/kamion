using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.DairyHaulPrecool;
using static Game.Gameplay.DairyHaulPrecool.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic shipment, temperatures in tenths of °C, times in simulation minutes.
    public class B8704Tests
    {
        static readonly Feature? Declared = Pallets | Refrigeration;

        [Test]
        public void TypicalCoolingFinishesBeforeDeadline()
        {
            // delta 45 tenths at 9 tenths/min = exactly 5 full minutes; ready 485 <= deadline 490.
            var s = new Shipment("SHP-8704-A", 85, 40, 9, 480, 490);
            var r = Evaluate(Declared, s);
            Assert.AreEqual(Ready, r.Status);
            Assert.AreEqual(485L, r.ReadyMinute);
            Assert.AreEqual(0L, r.LateMinutes);
        }

        [Test]
        public void PartialMinuteRoundsUpAndCausesLateness()
        {
            // delta 10 at 30/min = 1/3 minute -> rounds up to 1 full minute; deadline is now.
            var s = new Shipment("SHP-8704-B", 40, 30, 30, 100, 100);
            var r = Evaluate(Declared, s);
            Assert.AreEqual(Late, r.Status);
            Assert.AreEqual(101L, r.ReadyMinute);
            Assert.AreEqual(1L, r.LateMinutes);
        }

        [Test]
        public void ReadyExactlyAtDeadlineIsAllowed()
        {
            // delta 100 at 20/min = 5 full minutes; ready 105 == deadline 105 (window boundary).
            var s = new Shipment("SHP-8704-C", 140, 40, 20, 100, 105);
            var r = Evaluate(Declared, s);
            Assert.AreEqual(Ready, r.Status);
            Assert.AreEqual(105L, r.ReadyMinute);
            Assert.AreEqual(0L, r.LateMinutes);
        }

        [Test]
        public void AlreadyAtTargetIsReadyImmediately()
        {
            var s = new Shipment("SHP-8704-D", 30, 40, 5, 200, 200);
            var r = Evaluate(Declared, s);
            Assert.AreEqual(Ready, r.Status);
            Assert.AreEqual(200L, r.ReadyMinute);
            Assert.AreEqual(0L, r.LateMinutes);
        }

        [Test]
        public void InvalidDataIsReportedWithoutResult()
        {
            Verify(InvalidData, null, null, new Shipment(" ", 40, 30, 10, 0, 10));
            Verify(InvalidData, null, null, new Shipment("SHP-1", 40, 30, 0, 0, 10));
            Verify(InvalidData, null, null, new Shipment("SHP-1", 40, 30, -5, 0, 10));
            Verify(InvalidData, null, null, new Shipment("SHP-1", 40, 30, 10, -1, 10));
            Verify(InvalidData, null, null, new Shipment("SHP-1", 40, 30, 10, 0, -1));
            Verify(InvalidData, null, null, new Shipment(null, 40, 30, 10, 0, 10));
        }

        [Test]
        public void CargoFitVerdictsReturnVerdictWithoutResult()
        {
            var s = new Shipment("SHP-8704-E", 85, 40, 9, 480, 490);
            Verify(Unknown, null, null, Evaluate(null, s));
            Verify(Unknown, null, null, Evaluate((Feature)8 | Pallets, s));
            Verify(Incompatible, null, null, Evaluate(Pallets, s));
            Verify(Incompatible, null, null, Evaluate(LooseBulk, s));
            // Extra declared features do not break compatibility.
            var ok = Evaluate(Pallets | Refrigeration | LooseBulk, s);
            Assert.AreEqual(Ready, ok.Status);
            Assert.AreEqual(485L, ok.ReadyMinute);
        }

        [Test]
        public void RepeatedEvaluationIsStableAndInputUnchanged()
        {
            var s = new Shipment("SHP-8704-F", 85, 40, 9, 480, 490);
            var first = Evaluate(Declared, s);
            var second = Evaluate(Declared, s);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.ReadyMinute, second.ReadyMinute);
            Assert.AreEqual(first.LateMinutes, second.LateMinutes);
            Assert.AreEqual("SHP-8704-F", s.Id);
            Assert.AreEqual(85, s.CurrentTenths);
            Assert.AreEqual(40, s.TargetTenths);
            Assert.AreEqual(9, s.RateTenthsPerMinute);
            Assert.AreEqual(480L, s.Now);
            Assert.AreEqual(490L, s.Deadline);
        }

        [Test]
        public void ExtremeMinutesDoNotOverflow()
        {
            // slack 1, cooling 1 -> ready exactly at long.MaxValue.
            var edge = new Shipment("SHP-8704-G", 40, 30, 30, long.MaxValue - 1, long.MaxValue);
            var r = Evaluate(Declared, edge);
            Assert.AreEqual(Ready, r.Status);
            Assert.AreEqual(long.MaxValue, r.ReadyMinute);

            // cooling 1 > slack 0 -> Late; ready would overflow so the result stays null.
            var over = new Shipment("SHP-8704-H", 40, 30, 30, long.MaxValue, long.MaxValue);
            var r2 = Evaluate(Declared, over);
            Assert.AreEqual(Late, r2.Status);
            Assert.IsNull(r2.ReadyMinute);
            Assert.IsNull(r2.LateMinutes);
        }

        static void Verify(Outcome status, long? ready, long? late, Shipment s)
        {
            var r = Evaluate(Declared, s);
            Assert.AreEqual(status, r.Status);
            Assert.AreEqual(ready, r.ReadyMinute);
            Assert.AreEqual(late, r.LateMinutes);
        }

        static void Verify(Outcome status, long? ready, long? late, Result r)
        {
            Assert.AreEqual(status, r.Status);
            Assert.AreEqual(ready, r.ReadyMinute);
            Assert.AreEqual(late, r.LateMinutes);
        }
    }
}
