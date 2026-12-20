using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FoldCratePickupLimit;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses in grams and example route IDs.
    public class B6306Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void UnloadBeforePickupAndRepeatWithoutMutatingOffers()
        {
            var offers = new[] { new Bundle("z", 300), new Bundle("b", 200), new Bundle("a", 50) };
            var stops = new[] { new Stop("Z", 200, offers), new Stop("A", 400, new[] { new Bundle("x", 500) }) };
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Pallets | Feature.Refrigeration, 1000, 800, stops);
                Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
                Assert.That(result.State, Is.EqualTo(Status.Completed));
                Assert.That(result.Receipts.Count, Is.EqualTo(2));
                var first = result.Receipts[0];
                Assert.That(first.StopId, Is.EqualTo("Z"));
                Assert.That(first.LoadG, Is.EqualTo(900L));
                Assert.That(first.PickedUpG, Is.EqualTo(300L));
                Assert.That(first.LeftIds, Is.EqualTo(new[] { "b", "a" }));
                var last = result.Receipts[1];
                Assert.That(last.StopId, Is.EqualTo("A"));
                Assert.That(last.LoadG, Is.EqualTo(1000L));
                Assert.That(last.PickedUpG, Is.EqualTo(500L));
                Assert.That(last.LeftIds, Is.Empty);
                Assert.That(stops[0].Offers, Is.SameAs(offers));
                Assert.That(offers[0].Id, Is.EqualTo("z"));
            }
        }

        [Test]
        public void HeavyFirstBlocksLighterTailWithoutOverflow()
        {
            var stop = new Stop("S", 0, new[] { new Bundle("Z", long.MaxValue), new Bundle("A", 1) });
            var receipt = Plan(Pallets, long.MaxValue, 1, new[] { stop }).Receipts[0];
            Assert.That(receipt.LoadG, Is.EqualTo(1L));
            Assert.That(receipt.PickedUpG, Is.EqualTo(0L));
            Assert.That(receipt.LeftIds, Is.EqualTo(new[] { "Z", "A" }));
        }

        [Test]
        public void EmptyReturnsCannotCoverExcessDelivery()
        {
            var stops = new[] { new Stop("S", 5, new[] { new Bundle("x", 9) }),
                new Stop("s", 1, new Bundle[0]) };
            var result = Plan(Pallets, 10, 5, stops);
            Assert.That(result.State, Is.EqualTo(Status.Infeasible));
            Assert.That(result.Receipts, Is.Null);
            Assert.That(Plan(Pallets, 4, 5, stops).State, Is.EqualTo(Status.Infeasible));
        }

        [Test]
        public void ExactLimitAndEmptyOffer()
        {
            var stops = new[] { new Stop("S", long.MaxValue, new Bundle[0]),
                new Stop("s", 0, new[] { new Bundle("a", 1), new Bundle("A", long.MaxValue - 1) }) };
            var result = Plan(Pallets, long.MaxValue, long.MaxValue, stops);
            Assert.That(result.Receipts[0].LoadG, Is.EqualTo(0L));
            Assert.That(result.Receipts[1].PickedUpG, Is.EqualTo(long.MaxValue));
            Assert.That(result.Receipts[1].LeftIds, Is.Empty);
        }

        [Test]
        public void GatePrecedesOperation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = Plan(declaration, 10, 5, new Stop[0]);
                var expected = declaration == Feature.None || declaration == Feature.LooseBulk
                    ? Verdict.Incompatible : Verdict.Unknown;
                Assert.That(result.Fit, Is.EqualTo(expected));
                Assert.That(result.State, Is.EqualTo(Status.Blocked));
                Assert.That(result.Receipts, Is.Null);
            }
        }

        [Test]
        public void RejectMalformedRouteIncludingUnreachableOffers()
        {
            void Invalid(long capacity, long full, params Stop[] stops)
            {
                var result = Plan(Pallets, capacity, full, stops);
                Assert.That(result.State, Is.EqualTo(Status.InvalidData));
                Assert.That(result.Receipts, Is.Null);
            }

            var offers = new[] { new Bundle("X", 11) };
            var stop = new Stop("S", 0, offers);
            Invalid(0, 0);
            Invalid(10, -1);
            Invalid(10, 0, null);
            Invalid(10, 0, new Stop(" ", 0, offers));
            Invalid(10, 0, new Stop("S", -1, offers));
            Invalid(10, 0, new Stop("S", 0, null));
            Invalid(10, 0, stop, new Stop("S", 0, new Bundle[0]));
            Invalid(10, 0, stop, new Stop("T", 0, offers));
            Invalid(10, 0, new Stop("S", 0, new[] { offers[0], new Bundle(null, 1) }));
            Invalid(10, 0, new Stop("S", 0, new[] { new Bundle("a", 0) }));
            Invalid(10, 0, new Stop("S", 0, new[] { new Bundle("a", -1) }));
        }
    }
}
