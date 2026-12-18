using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneOpeningFee;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample contracts and times.
    public class B5715Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Contract Deal(string venue, params string[] lanes) => new Contract
        {
            VenueId = venue, RequiredLanes = lanes, FeeGrosze = 320, OpeningMinute = 1450
        };

        static Receipt At(string venue, string lane, long minute, bool accepted = true) =>
            new Receipt { VenueId = venue, LaneId = lane, Minute = minute, Accepted = accepted };

        [Test]
        public void FirstAcceptedPerLaneIncludesOpeningAfterMidnight()
        {
            var deals = new[] { Deal("Z", "a", "A"), Deal("B", "a") };
            deals[1].FeeGrosze = 70;
            var receipts = new[] { At("Z","a",1500), At("Z","A",1439), At("Z","a",1,false),
                At("Z","a",1450), At("Z","a",1450), At("B","a",0) };
            for (int pass = 0; pass < 2; pass++)
            {
                var (status, result) = Evaluate(Pallets | CargoFit.Feature.Refrigeration, deals, receipts);
                Assert.IsTrue(status == CargoFit.Verdict.Compatible);
                Assert.IsTrue(result.TotalGrosze == 390);
                Assert.IsTrue(result.Venues.Count == 2);
                var z = result.Venues[0];
                Assert.IsTrue(z.VenueId == "Z" && z.ReadyMinute == 1450);
                Assert.IsTrue(z.FeeGrosze == 320 && z.MissingLanes.Count == 0);
                Assert.IsTrue(result.Venues[1].ReadyMinute == 0);
                Assert.IsTrue(receipts[0].Minute == 1500 && deals[0].RequiredLanes[0] == "a");
            }
        }

        [Test]
        public void LateAndIncompleteRemainDistinct()
        {
            var result = Evaluate(Pallets, new[] { Deal("A","x"), Deal("B","z","x","a") },
                new[] { At("A","x",1451), At("B","x",3), At("B","z",4,false) }).Result;
            Assert.IsTrue(result.TotalGrosze == 0);
            Assert.IsTrue(result.Venues[0].ReadyMinute == 1451);
            Assert.IsTrue(result.Venues[0].MissingLanes.Count == 0);
            Assert.IsTrue(result.Venues[1].ReadyMinute == null);
            var missing = result.Venues[1].MissingLanes;
            Assert.IsTrue(missing.Count == 2 && missing[0] == "z" && missing[1] == "a");
        }

        [Test]
        public void CargoGatePrecedesSettlement()
        {
            var unknown = Evaluate(null, null, null);
            Assert.IsTrue(unknown.Status == CargoFit.Verdict.Unknown && unknown.Result == null);
            var invalid = Evaluate((CargoFit.Feature)8, null, null);
            Assert.IsTrue(invalid.Status == CargoFit.Verdict.Unknown && invalid.Result == null);
            var blocked = Evaluate(CargoFit.Feature.None, null, null);
            Assert.IsTrue(blocked.Status == CargoFit.Verdict.Incompatible && blocked.Result == null);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var none = Array.Empty<Receipt>();
            var deal = Deal("A","x");
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, none));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, new[] { deal }, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Deal("A") }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { deal, deal }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Deal("A","x","x") }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Deal(null,"x") }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Deal("A"," ") }, none));
            deal.OpeningMinute = -1;
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { deal }, none));
            deal.OpeningMinute = 0;
            deal.FeeGrosze = -1;
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { deal }, none));
        }

        [Test]
        public void InvalidReceipts()
        {
            var deals = new[] { Deal("A","x") };
            foreach (var bad in new[] { At("B","x",1), At("A","y",1), At("A","x",-1),
                At(" ","x",0), At("A",null,0), null })
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, deals, new[] { bad }));
        }

        [Test]
        public void OnlyEarnedFeesCanOverflow()
        {
            var deals = new[] { Deal("A","x"), Deal("B","x") };
            deals[0].FeeGrosze = long.MaxValue;
            deals[0].OpeningMinute = long.MaxValue;
            var first = At("A","x",long.MaxValue);
            Assert.IsTrue(Evaluate(Pallets, deals, new[] { first }).Result.TotalGrosze == long.MaxValue);
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, deals, new[] { first, At("B","x",0) }));
        }
    }
}
