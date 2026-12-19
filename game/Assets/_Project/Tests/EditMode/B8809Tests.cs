using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapSwap;

namespace Game.Tests.EditMode
{
    public class B8809Tests
    {
        // WORKING_VALUE: fictional sections, schools and route.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Section Spare(string id) => new Section(id, 1, 0, 0, "R", false);
        private static Request Need(int stop, string school, string id) =>
            new Request(stop, school, new Section(id, 1, 0, 0, "R", true));

        [Test]
        public void MatchesEveryFieldAndIsolatesDamage()
        {
            var stock = new[]
            {
                Spare("a"), new Section("0", 1, 0, 0, "R", true),
                new Section("1", 2, 0, 0, "R", false), new Section("2", 1, 1, 0, "R", false),
                new Section("3", 1, 0, 1, "R", false), new Section("4", 1, 0, 0, "r", false),
                Spare("Z")
            };
            var result = Process(Pallets, new[] { Need(0, "S", "old") }, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual("Z", result.Pairs.Single().Replacement.Id);
            Assert.AreEqual("old", result.Pairs.Single().Request.Old.Id);
            Assert.AreEqual(0, result.Unfulfilled.Count);
            Assert.AreEqual("0,old", string.Join(",", result.Isolated.Select(s => s.Id)));
            Assert.AreEqual("1,2,3,4,a", string.Join(",", result.Remaining.Select(s => s.Id)));
            Assert.AreEqual("a,0,1,2,3,4,Z", string.Join(",", stock.Select(s => s.Id)));
        }

        [Test]
        public void EarlierSchoolGetsLastSpare()
        {
            var route = new[] { Need(int.MaxValue, "S2", "A"), Need(0, "S1", "B") };
            var result = Process(Pallets, route, new[] { Spare("last") });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual("S1", result.Pairs.Single().Request.SchoolId);
            Assert.AreEqual("last", result.Pairs.Single().Replacement.Id);
            Assert.AreEqual("S2", result.Unfulfilled.Single().SchoolId);
            Assert.AreEqual(0, result.Remaining.Count);
            Assert.AreEqual("A,B", string.Join(",", result.Isolated.Select(s => s.Id)));
            Assert.AreEqual("S2", route[0].SchoolId);
        }

        [Test]
        public void OrdinalTiesRepeatAcrossPermutations()
        {
            var requests = new[] { Need(0, "S", "b"), Need(0, "S", "Y") };
            var stock = new[] { Spare("a"), Spare("Z") };
            for (int i = 0; i < 2; i++)
            {
                var result = Process(Pallets, requests, stock);
                Assert.AreEqual("Y:Z,b:a", string.Join(",", result.Pairs.Select(
                    p => p.Request.Old.Id + ":" + p.Replacement.Id)));
                requests = requests.Reverse().ToArray();
                stock = stock.Reverse().ToArray();
            }
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Process(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            var blocked = Process(CargoFit.Feature.None, new[] { Need(0, "S", "A") }, new[] { Spare("B") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.AreEqual(Outcome.Blocked, blocked.Status);
            Assert.AreEqual(0, blocked.Pairs.Count);
            Assert.AreEqual(0, blocked.Isolated.Count);
            Assert.AreEqual(0, blocked.Remaining.Count);
            Assert.AreEqual(0, blocked.Unfulfilled.Count);
        }

        [Test]
        public void InvalidInputRejectsWholeBatch()
        {
            var need = Need(0, "S", "A");
            var good = new[] { Spare("B") };
            foreach (var bad in new[] { need, Need(-1, "S", "C"), Need(0, " ", "C"),
                         new Request(0, "S", Spare("C")) })
            {
                var result = Process(Pallets, new[] { need, bad }, good);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.Pairs.Count);
                Assert.AreEqual(0, result.Isolated.Count);
            }
            foreach (var bad in new[] { Spare("A"), Spare("B"), Spare(" "),
                         new Section("C", 0, 0, 0, "R", false), new Section("C", 1, -1, 0, "R", false),
                         new Section("C", 1, 0, -1, "R", false), new Section("C", 1, 0, 0, null, false) })
                Assert.AreEqual(Outcome.InvalidData, Process(Pallets, new[] { need }, new[] { good[0], bad }).Status);
            Assert.AreEqual(Outcome.InvalidData, Process(Pallets, null, good).Status);
            Assert.AreEqual(Outcome.InvalidData, Process(Pallets, new[] { need }, null).Status);
        }
    }
}
