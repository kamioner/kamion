using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkRent;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B5014Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Issue A = new Issue("A", 1400, 1435);

        [TestCase(1435, 0, 0)]
        [TestCase(1440, 0, 0)]
        [TestCase(1441, 1, 70)]
        [TestCase(1450, 1, 70)]
        [TestCase(1451, 2, 140)]
        [TestCase(1461, 3, 150)]
        public void Boundary(int minute, int periods, int fee)
        {
            var result = Calculate(Pallets, new[] { A }, new[] { new Return("A", minute) }, 5, 10, 70, 150);
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual((long)periods, result.Plan.Charges[0].Periods);
            Assert.AreEqual((long)fee, result.Plan.TotalGrosz);
            Assert.AreEqual(0, result.Plan.OutstandingIds.Count);
        }

        [Test]
        public void MatchesByIdAndRepeatsWithoutReordering()
        {
            var issues = new[] { A, new Issue("z", 1, 2), new Issue("a", 0, 10), new Issue("B", 1, 2) };
            var events = new[] { new Return("a", 1451), new Return("A", 1441) };
            for (int i = 0; i < 2; i++)
            {
                var plan = Calculate(Pallets | CargoFit.Feature.Refrigeration, issues, events, 5, 10, 70, 150).Plan;
                Assert.AreEqual(2, plan.Charges.Count);
                Assert.AreEqual("a", plan.Charges[0].Event.Id);
                Assert.AreEqual(150L, plan.Charges[0].FeeGrosz);
                Assert.AreEqual(70L, plan.Charges[1].FeeGrosz);
                Assert.AreEqual(220L, plan.TotalGrosz);
                Assert.AreEqual("B,z", string.Join(",", plan.OutstandingIds));
                Assert.AreEqual("z", issues[1].Id);
                Assert.AreEqual("a", events[0].Id);
            }
        }

        static void Reject(Status expected, (Status Status, Plan Plan) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void ChecksCargoFirst()
        {
            Reject(Status.Unknown, Calculate(null, null, null, 0, 0, 0, 0));
            Reject(Status.Unknown, Calculate((CargoFit.Feature)8, null, null, 0, 0, 0, 0));
            Reject(Status.Incompatible, Calculate(CargoFit.Feature.None, null, null, 0, 0, 0, 0));
        }

        [Test]
        public void ImpossibleReturnsDiscardPlan()
        {
            var r = new Return("A", 1500);
            foreach (var events in new[] { new[] { r, r }, new[] { new Return("a", 1500) },
                new[] { new Return("A", 1399) } })
                Reject(Status.Infeasible, Calculate(Pallets, new[] { A }, events, 0, 1, 1, 1));
        }

        [Test]
        public void InvalidInputs()
        {
            var issues = new[] { A };
            var empty = new Return[0];
            foreach (var bad in new[] { A, default(Issue), new Issue(" ", 0, 1), new Issue("B", -1, 1),
                new Issue("B", 2, 1), new Issue("B", 0, long.MaxValue) })
                Reject(Status.InvalidData, Calculate(Pallets, new[] { A, bad }, empty, 1, 1, 1, 1));
            foreach (var bad in new[] { default(Return), new Return("A", -1) })
                Reject(Status.InvalidData, Calculate(Pallets, issues, new[] { bad }, 0, 1, 1, 1));
            Reject(Status.InvalidData, Calculate(Pallets, null, empty, 0, 1, 1, 1));
            Reject(Status.InvalidData, Calculate(Pallets, issues, null, 0, 1, 1, 1));
            Reject(Status.InvalidData, Calculate(Pallets, issues, empty, -1, 1, 1, 1));
            Reject(Status.InvalidData, Calculate(Pallets, issues, empty, 0, 0, 1, 1));
            Reject(Status.InvalidData, Calculate(Pallets, issues, empty, 0, 1, -1, 1));
            Reject(Status.InvalidData, Calculate(Pallets, issues, empty, 0, 1, 1, -1));
        }

        [Test]
        public void CapPrecedesOverflowCheckOnSum()
        {
            const long max = long.MaxValue;
            var b = new Issue("B", 0, 0);
            var r = new Return("B", max);
            var plan = Calculate(Pallets, new[] { b }, new[] { r }, 0, 1, max, 9).Plan;
            Assert.AreEqual(max, plan.Charges[0].Periods);
            Assert.AreEqual(9L, plan.TotalGrosz);
            Reject(Status.InvalidData, Calculate(Pallets, new[] { A, b },
                new[] { r, new Return("A", 1436) }, 0, 1, max, max));
        }
    }
}
