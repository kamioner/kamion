using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ExhibitFrames;
using static Game.Gameplay.ExhibitFrames.Operation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample identifiers and frame counts.
    public class B2914Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeclarationGatesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Settle(null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Settle(CargoFit.Feature.None, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Settle(Pallets, null).Status);
        }

        [Test]
        public void ExactBalancesIncludeFullyReturnedType()
        {
            var r = Settle(Pallets, new[]
            {
                new Entry("A", "X", Issue, 5),
                new Entry("A", "Y", Issue, 2),
                new Entry("B", "X", Issue, 4),
                new Entry("A", "X", Issue, 3),
                new Entry("A", "X", Return, 6),
                new Entry("A", "Y", Return, 2)
            });
            Assert.AreEqual(Outcome.Success, r.Status);
            Assert.AreEqual(null, r.ExcessReturnIndex);
            Assert.AreEqual(3, r.Balances.Count);
            Assert.AreEqual(2L, r.Balances[("A", "X")]);
            Assert.AreEqual(0L, r.Balances[("A", "Y")]);
            Assert.AreEqual(4L, r.Balances[("B", "X")]);
        }

        [Test]
        public void OtherPointOtherTypeAndLaterIssueCannotCoverReturn()
        {
            var r = Settle(Pallets, new[]
            {
                new Entry("A", "X", Issue, 8),
                new Entry("B", "Y", Issue, 4),
                new Entry("B", "X", Issue, 1),
                new Entry("B", "X", Return, 2),
                new Entry("B", "X", Issue, 5),
                new Entry("A", "X", Return, 9)
            });
            Assert.AreEqual(Outcome.NoSolution, r.Status);
            Assert.AreEqual(3, r.ExcessReturnIndex);
            Assert.AreEqual(8L, r.Balances[("A", "X")]);
            Assert.AreEqual(4L, r.Balances[("B", "Y")]);
            Assert.AreEqual(1L, r.Balances[("B", "X")]);
        }

        [Test]
        public void OrdinalKeysAndFirstIndex()
        {
            var r = Settle(Pallets, new[] { new Entry("A", "X", Return, 1) });
            Assert.AreEqual(0, r.ExcessReturnIndex);
            Assert.AreEqual(0, r.Balances.Count);
            Assert.AreEqual(1, Settle(Pallets, new[]
            {
                new Entry("A", "X", Issue, 1),
                new Entry("a", "X", Return, 1)
            }).ExcessReturnIndex);
        }

        [Test]
        public void InvalidEntriesAndOverflow()
        {
            foreach (var entry in new[]
            {
                new Entry(" ", "X", Issue, 1),
                new Entry("A", "", Return, 1),
                new Entry("A", "X", Return, -1),
                new Entry("A", "X", (Operation)99, 1),
                new Entry("A", "X", Issue, 1)
            })
            {
                var r = Settle(Pallets, new[] { new Entry("A", "X", Issue, long.MaxValue), entry });
                Assert.AreEqual(Outcome.InvalidInput, r.Status);
                Assert.AreEqual(0, r.Balances.Count);
                Assert.AreEqual(null, r.ExcessReturnIndex);
            }
            Assert.AreEqual(long.MaxValue, Settle(Pallets, new[]
            {
                new Entry("A", "X", Issue, long.MaxValue)
            }).Balances[("A", "X")]);
        }
    }
}
