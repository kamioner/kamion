using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CableReelLotChoice;

namespace Game.Tests.EditMode
{
    // B-3601: WORKING_VALUE
    public class B3601Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Verify(Result result, Outcome status, string id = null, int? surplus = null,
            CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.ReelId);
            Assert.AreEqual(surplus, result.SurplusM);
        }

        [Test]
        public void SkipsInvalidInputWhenDeclarationIsMissing()
        {
            Verify(Choose(null, null, 0, null), Outcome.NotEvaluated, fit: CargoFit.Verdict.Unknown);
        }

        [Test]
        public void SkipsInvalidInputWhenPalletsAreUnsupported()
        {
            Verify(Choose(CargoFit.Feature.None, null, 0, null), Outcome.NotEvaluated,
                fit: CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void CannotJoinShortReels()
        {
            Verify(Choose(Pallets, "K", 100, new[] { new Reel("A", "K", 60), new Reel("B", "K", 50) }),
                Outcome.NoMatch);
        }

        [Test]
        public void MinimizesSurplusWithinTypeWithoutReordering()
        {
            var reels = new[] { new Reel("B", "K", 140), new Reel("A", "k", 100), new Reel("C", "K", 105) };
            Verify(Choose(Pallets, "K", 100, reels), Outcome.Selected, "C", 5);
            CollectionAssert.AreEqual(new[] { "B", "A", "C" }, System.Array.ConvertAll(reels, r => r.Id));
        }

        [TestCase("a", "Z")]
        [TestCase("Z", "a")]
        public void BreaksExactTiesOrdinally(string first, string second)
        {
            Verify(Choose(Pallets, "K", 100, new[] { new Reel(first, "K", 100), new Reel(second, "K", 100) }),
                Outcome.Selected, "Z", 0);
        }

        [Test]
        public void HandlesMaximumLength()
        {
            Verify(Choose(Pallets, "K", 1, new[] { new Reel("A", "K", int.MaxValue) }),
                Outcome.Selected, "A", int.MaxValue - 1);
        }

        [Test]
        public void RejectsDuplicateEvenAfterExactMatch()
        {
            Verify(Choose(Pallets, "K", 100, new[] { new Reel("A", "K", 100), new Reel("A", "X", 1) }),
                Outcome.InvalidData);
        }

        [TestCase("", "K", 1)]
        [TestCase(" ", "K", 1)]
        [TestCase("A", null, 1)]
        [TestCase("A", "K", 0)]
        [TestCase("A", "K", int.MinValue)]
        public void RejectsMalformedReel(string id, string type, int length)
        {
            Verify(Choose(Pallets, "K", 1, new[] { new Reel(id, type, length) }), Outcome.InvalidData);
        }

        [TestCase(" ", 1)]
        [TestCase("K", 0)]
        [TestCase("K", int.MinValue)]
        public void RejectsMalformedOrder(string type, int length)
        {
            Verify(Choose(Pallets, type, length, System.Array.Empty<Reel>()), Outcome.InvalidData);
        }

        [Test]
        public void MissingInventoryIsInvalid()
        {
            Verify(Choose(Pallets, "K", 1, null), Outcome.InvalidData);
        }

        [Test]
        public void EmptyInventoryHasNoMatch()
        {
            Verify(Choose(Pallets, "K", 1, System.Array.Empty<Reel>()), Outcome.NoMatch);
        }
    }
}
