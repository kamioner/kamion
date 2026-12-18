using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeBackhaulChoice;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B5915Tests
    {
        // WORKING_VALUE: times cross midnight, capacity equals one full pickup.
        static Pickup P(string id = "A", int slots = 2, long mass = 50000, long arrival = 1430,
            long open = 1435, long close = 1440, long service = 5, long travel = 10,
            long pay = 1000, long fees = 100, long ml = 1001)
            => new Pickup(id, slots, mass, arrival, open, close, service, travel, pay, fees, ml);

        static Result Run(params Pickup[] offers)
            => Choose(F.Pallets, 2, 50000, 1450, 600, offers).Choice;

        [Test]
        public void NetMarginWinsAcrossMidnight()
        {
            var r = Choose(F.Pallets | F.Refrigeration, 2, 50000, 1450, 600,
                new[] { P("B", pay: 1100, ml: 1500), P(), P("C", slots: 3, pay: 5000) });
            Assert.AreEqual(V.Compatible, r.Status);
            var rows = r.Choice.Settlements;
            Assert.AreEqual(3, rows.Count);
            Assert.AreSame(rows[1], r.Choice.Selected);
            Assert.AreEqual(1450L, rows[1].ReturnMinute);
            Assert.AreEqual(601L, rows[1].FuelGr);
            Assert.AreEqual(299L, rows[1].MarginGr);
            Assert.AreEqual(Rejection.None, rows[1].Reasons);
            Assert.AreEqual(900L, rows[0].FuelGr);
            Assert.AreEqual(100L, rows[0].MarginGr);
            Assert.AreEqual(Rejection.LowerMargin, rows[0].Reasons);
            Assert.AreEqual(Rejection.Slots, rows[2].Reasons);
        }

        [Test]
        public void AllViolationsAndExclusiveClose()
        {
            var r = Run(P(slots: 3, mass: 50001, arrival: 1436), P("B", arrival: 1440, service: 0),
                P("C", travel: 11), P("D", mass: 50001));
            Assert.IsNull(r.Selected);
            Assert.AreEqual(Rejection.Slots | Rejection.Mass | Rejection.Window | Rejection.LateReturn,
                r.Settlements[0].Reasons);
            Assert.AreEqual(Rejection.Window, r.Settlements[1].Reasons);
            Assert.AreEqual(Rejection.LateReturn, r.Settlements[2].Reasons);
            Assert.AreEqual(Rejection.Mass, r.Settlements[3].Reasons);
        }

        [Test]
        public void EmptyZeroLossAndOneGrosz()
        {
            Assert.IsNull(Run().Selected);
            var r = Run(P(pay: 701), P("B", pay: 700));
            Assert.IsNull(r.Selected);
            Assert.AreEqual(0L, r.Settlements[0].MarginGr);
            Assert.AreEqual(-1L, r.Settlements[1].MarginGr);
            Assert.AreEqual(Rejection.NonPositiveMargin, r.Settlements[0].Reasons);
            Assert.AreEqual(1L, Run(P(pay: 702)).Selected.MarginGr);
            Assert.AreEqual(0L, Run(P(ml: 0)).Selected.FuelGr);
        }

        [Test]
        public void OrdinalTieRepeatAndInputOrder()
        {
            var input = new[] { P("a"), P("Z") };
            var first = Run(input);
            Assert.AreEqual("Z", first.Selected.Offer.Id);
            Assert.AreEqual(Rejection.LostTie, first.Settlements[0].Reasons);
            Assert.AreEqual("a", first.Settlements[0].Offer.Id);
            Assert.AreEqual("Z", Run(input).Selected.Offer.Id);
            Assert.AreEqual("Z", Run(input[1], input[0]).Selected.Offer.Id);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("Z", input[1].Id);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Choose(null, -1, -1, -1, 0, null);
            var invalid = Choose((F)128, -1, -1, -1, 0, null);
            var missing = Choose(F.None, -1, -1, -1, 0, null);
            Assert.AreEqual(V.Unknown, unknown.Status);
            Assert.IsNull(unknown.Choice);
            Assert.AreEqual(V.Unknown, invalid.Status);
            Assert.IsNull(invalid.Choice);
            Assert.AreEqual(V.Incompatible, missing.Status);
            Assert.IsNull(missing.Choice);
        }

        [Test]
        public void RejectInvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentException>(() => Run(P(null)));
            Assert.Throws<ArgumentException>(() => Run(P(" ")));
            Assert.Throws<ArgumentException>(() => Run(P(), P(pay: 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(slots: 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(mass: 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(arrival: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(open: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(close: 1435)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(service: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(travel: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(pay: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(fees: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(P(ml: -1)));
        }

        [Test]
        public void LimitsAndPriceFromData()
        {
            var offers = new[] { P(ml: 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(F.Pallets, -1, 0, 0, 1, offers));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(F.Pallets, 0, -1, 0, 1, offers));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(F.Pallets, 0, 0, -1, 1, offers));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(F.Pallets, 0, 0, 0, 0, offers));
            var r = Choose(F.Pallets, 0, 0, 1450, 1001, offers).Choice;
            Assert.AreEqual(2L, r.Settlements[0].FuelGr);
            Assert.AreEqual(Rejection.Slots | Rejection.Mass, r.Settlements[0].Reasons);
        }

        [Test]
        public void CheckedTimeMoneyAndWideProduct()
        {
            Assert.Throws<OverflowException>(() => Run(P(arrival: long.MaxValue)));
            Assert.Throws<OverflowException>(() => Run(P(travel: long.MaxValue)));
            Assert.Throws<OverflowException>(() => Run(P(pay: 0, fees: long.MaxValue)));
            Assert.Throws<OverflowException>(() => Choose(F.Pallets, 2, 50000, 1450, 1001,
                new[] { P(ml: long.MaxValue) }));
            Assert.AreEqual(long.MaxValue, Choose(F.Pallets, 2, 50000, 1450, 1000,
                new[] { P(ml: long.MaxValue) }).Choice.Settlements[0].FuelGr);
        }
    }
}
