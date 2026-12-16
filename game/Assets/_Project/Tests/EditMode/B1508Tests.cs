using NUnit.Framework;
using static Game.Gameplay.BaySharedStop;

namespace Game.Tests.EditMode
{
    public class B1508Tests
    {
        // WORKING_VALUE, metres.
        static readonly Bay Large = new Bay("L", 17, 3, true);
        static readonly Bay Small = new Bay("S", 13, 3, true);

        static void Check(Bay[] bays, Status status, int first = -1, int second = -1,
            double margin = 1)
        {
            var snapshot = bays == null ? null : (Bay[])bays.Clone();
            Assert.AreEqual((status, first, second), Find(bays, 12, 2, 16, 2, margin));
            Assert.AreEqual(snapshot, bays);
        }

        [Test]
        public void ExactMarginLeavesLargeBayForSecondRig()
        {
            Check(new[] { Large, Small }, Status.Assigned, 1, 0);
            Check(new[] { Large, Small }, Status.NoFit, margin: 1.01);
        }

        [Test]
        public void LowestFirstIndexWinsEvenWhenSecondCouldParkEarlier()
        {
            Check(new[] { Large, Small, new Bay("A", 17, 3, true) }, Status.Assigned, 0, 2);
        }

        [Test]
        public void ExcludesEveryDuplicateAndOccupiedBay()
        {
            Check(new[] { Large, new Bay("L", 17, 3, false), Small }, Status.NoFit);
            Check(new[] { Large, Small, Small }, Status.Conflict);
            Check(new[] { new Bay("X", 17, 3, false), Small, Large }, Status.Assigned, 1, 2);
        }

        [Test]
        public void DistinguishesSingleSharedBayFromMissingFit()
        {
            Check(new[] { Large }, Status.Conflict);
            Check(new[] { Small }, Status.NoFit);
            Check(new Bay[0], Status.NoFit);
        }

        [Test]
        public void RejectsMalformedInputsEvenAfterValidPair()
        {
            Check(null, Status.InvalidInput);
            Check(new[] { Large, Small, new Bay(" ", 17, 3, true) }, Status.InvalidInput);
            Check(new[] { new Bay("X", 17, double.NaN, true) }, Status.InvalidInput);
            Check(new[] { Large }, Status.InvalidInput, margin: -1);
            Assert.AreEqual(Status.InvalidInput, Find(new[] { Large }, 0, 2, 16, 2, 1).Outcome);
        }
    }
}
