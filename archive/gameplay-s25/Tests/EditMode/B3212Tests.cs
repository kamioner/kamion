using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageTourExpress;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times and quantities in these scenarios.
    public class B3212Tests
    {
        private static Dictionary<string, int> Kit() =>
            new Dictionary<string, int> { ["lamp"] = 2, ["stand"] = 1 };

        private static Depot Far(string id = "far") => new Depot
        {
            Id = id, Stock = Kit(), OpensAt = 125, ClosesAt = 130,
            OutboundMinutes = 20, IssueMinutes = 5, ReturnMinutes = 12
        };

        private static Result Run(params Depot[] depots) =>
            Plan(CargoFit.Feature.Pallets, 100, 142, Kit(), depots);

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, 0, 0, null, null).State);
            Assert.AreEqual(Status.Incompatible, Plan(CargoFit.Feature.None, 0, 0, null, null).State);
        }

        [Test]
        public void FarDepotReturnsExactlyOnTime()
        {
            var near = new Depot
            {
                Id = "near", Stock = Kit(), OpensAt = 140, ClosesAt = 160,
                OutboundMinutes = 4, IssueMinutes = 5, ReturnMinutes = 4
            };
            var far = Far();
            var result = Run(near, far);
            Assert.AreEqual(Status.Impossible, Run(near).State);
            Assert.AreEqual(Status.Planned, result.State);
            Assert.AreEqual("far", result.DepotId);
            Assert.AreEqual(120L, result.Arrival);
            Assert.AreEqual(5L, result.WaitMinutes);
            Assert.AreEqual(125L, result.IssueStart);
            Assert.AreEqual(130L, result.IssueEnd);
            Assert.AreEqual(142L, result.ReturnAt);
            Assert.AreEqual(2, far.Stock["lamp"]);
            Assert.AreEqual(Status.Impossible, Plan(CargoFit.Feature.Pallets, 100, 141, Kit(), new[] { far }).State);
        }

        [Test]
        public void EarliestThenOrdinalRegardlessOfOrder()
        {
            var fast = Far("z");
            fast.OpensAt = 100;
            Assert.AreEqual("z", Run(Far("A"), fast).DepotId);
            Assert.AreEqual(137L, Run(fast).ReturnAt);
            Assert.AreEqual("Z", Run(Far("a"), Far("Z")).DepotId);
            Assert.AreEqual("Z", Run(Far("Z"), Far("a")).DepotId);
        }

        [Test]
        public void CannotPoolStockOrIssueOutsideHours()
        {
            var partial = Far();
            partial.Stock = new Dictionary<string, int> { ["lamp"] = 1, ["stand"] = 1 };
            var other = Far("other");
            other.Stock = new Dictionary<string, int> { ["lamp"] = 2 };
            Assert.AreEqual(Status.Impossible, Run(partial, other).State);
            var depot = Far();
            depot.ClosesAt = 129;
            Assert.AreEqual(Status.Impossible, Run(depot).State);
            depot.OpensAt = 100;
            depot.ClosesAt = 120;
            depot.IssueMinutes = 0;
            Assert.AreEqual(Status.Impossible, Run(depot).State);
            Assert.AreEqual(Status.Impossible, Run().State);
        }

        [Test]
        public void InvalidDataEvenAfterValidCandidate()
        {
            Assert.AreEqual(Status.InvalidData, Run(Far(), Far(" ")).State);
            Assert.AreEqual(Status.InvalidData, Run(Far(), Far()).State);
            var depot = Far();
            depot.OpensAt = 131;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
            depot.OpensAt = 100;
            depot.ReturnMinutes = -1;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
            var items = Kit();
            items["lamp"] = -1;
            Assert.AreEqual(Status.InvalidData, Plan(CargoFit.Feature.Pallets, 100, 142, items, new[] { Far() }).State);
            depot = Far();
            depot.Stock = items;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
            items.Clear();
            items[""] = 1;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
            Assert.AreEqual(Status.InvalidData, Plan(CargoFit.Feature.Pallets, 143, 142, Kit(), new[] { Far() }).State);
        }

        [Test]
        public void RejectsOverflowAtEachAddition()
        {
            var depot = Far();
            depot.OutboundMinutes = long.MaxValue;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
            depot = Far();
            depot.IssueMinutes = long.MaxValue;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
            depot = Far();
            depot.ReturnMinutes = long.MaxValue;
            Assert.AreEqual(Status.InvalidData, Run(depot).State);
        }
    }
}
