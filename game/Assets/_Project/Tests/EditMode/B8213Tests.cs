using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryLotRecall;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // All examples are WORKING_VALUE.
    public sealed class B8213Tests
    {
        const Feature Cold = Feature.Pallets | Feature.Refrigeration;
        static Lot[] Roots() => new[] { new Lot("A"), new Lot("a") };
        static Delivery[] Empty => Array.Empty<Delivery>();

        static void Invalid(Lot[] lots, Delivery[] deliveries, string source = "A")
        {
            var r = Trace(Cold, source, lots, deliveries);
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.IsNull(r.DeliveryIds);
        }

        static void Blocked(Feature? declared, Verdict expected)
        {
            var r = Trace(declared, null, null, null);
            Assert.AreEqual(expected, r.Fit);
            Assert.IsNull(r.Status);
            Assert.IsNull(r.DeliveryIds);
        }

        [Test] public void CargoCheckPrecedesValidation()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.Pallets, Verdict.Incompatible);
            Blocked(Feature.Refrigeration, Verdict.Incompatible);
        }

        [Test] public void SplitMergeDirectAndSeparateBranch()
        {
            var lots = new[] { new Lot("M", "L", "R", "a"), new Lot("R", "A"),
                new Lot("L", "A"), new Lot("A"), new Lot("a"), new Lot("B", "a") };
            var deliveries = new[] { new Delivery("Z", 0, "A"), new Delivery("skip", 1, "B"),
                new Delivery("both", 2, "L", "R"), new Delivery("merged", 3, "M") };
            var r = Trace(Cold | Feature.LooseBulk, "A", lots, deliveries);
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Success, r.Status);
            CollectionAssert.AreEqual(new[] { "Z", "both", "merged" }, r.DeliveryIds);
            CollectionAssert.AreEqual(new[] { "both", "merged" }, Trace(Cold, "L", lots, deliveries).DeliveryIds);
        }

        [Test] public void RepeatableOrdinalTiesWithoutInputChanges()
        {
            var lots = Roots();
            var deliveries = new[] { new Delivery("z", 1, "A"), new Delivery("Z", 1, "A"),
                new Delivery("b", long.MaxValue, "a", "A"), new Delivery("A", long.MaxValue, "A") };
            for (int i = 0; i < 2; i++)
                CollectionAssert.AreEqual(new[] { "Z", "z", "A", "b" }, Trace(Cold, "A", lots, deliveries).DeliveryIds);
            Assert.AreEqual("z", deliveries[0].Id);
            Assert.AreEqual("b", deliveries[2].Id);
            CollectionAssert.AreEqual(new[] { "a", "A" }, deliveries[2].Lots);
            Assert.AreEqual("A", lots[0].Id);
        }

        [Test] public void NoShipmentsOrNoMatches()
        {
            var r = Trace(Cold, "A", Roots(), Empty);
            Assert.AreEqual(Outcome.Success, r.Status);
            CollectionAssert.AreEqual(Array.Empty<string>(), r.DeliveryIds);
            CollectionAssert.AreEqual(Array.Empty<string>(),
                Trace(Cold, "A", Roots(), new[] { new Delivery("D", 0, "a") }).DeliveryIds);
        }

        [Test] public void RejectsCyclesAnywhere()
        {
            Invalid(new[] { new Lot("A", "A") }, Empty);
            Invalid(new[] { new Lot("A", "B"), new Lot("B", "A") }, Empty);
            Invalid(new[] { new Lot("A"), new Lot("B", "C"), new Lot("C", "B") }, Empty);
        }

        [Test] public void RejectsMissingOrAmbiguousLots()
        {
            Invalid(null, Empty);
            Invalid(Roots(), Empty, null);
            Invalid(Roots(), Empty, "unknown");
            Invalid(new[] { new Lot("A"), new Lot("A") }, Empty);
            Invalid(new[] { new Lot("A"), new Lot(" ") }, Empty);
            Invalid(new[] { new Lot("A", null) }, Empty);
            Invalid(new[] { new Lot("A"), new Lot("B", "missing") }, Empty);
            Invalid(new[] { new Lot("A"), new Lot("B", "A", "A") }, Empty);
        }

        [Test] public void RejectsInvalidDeliveriesWithoutPartialResults()
        {
            Invalid(Roots(), null);
            var first = new Delivery("D", 1, "A");
            Invalid(Roots(), new[] { first, first });
            Invalid(Roots(), new[] { first, new Delivery("E", 2, "A", "missing") });
            Invalid(Roots(), new[] { first, new Delivery("E", 0, "A") });
            Invalid(Roots(), new[] { new Delivery("D", -1, "A") });
            Invalid(Roots(), new[] { new Delivery("", 0, "A") });
            Invalid(Roots(), new[] { new Delivery("D", 0) });
            Invalid(Roots(), new[] { new Delivery("D", 0, null) });
            Invalid(Roots(), new[] { new Delivery("D", 0, "A", "A") });
        }
    }
}
