using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishBootSpan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional sizes and IDs.
    public class B10805Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialAllocationSkipsExpiredAndFuturePairs()
        {
            var outcome = Assign(Pallets | CargoFit.Feature.Refrigeration,
                new[] { ("d", 300), ("c", 270), ("b", 250), ("a", 220) },
                new[] { ("late", 270, 290), ("old", 200, 219), ("mid", 240, 260) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Verdict);
            Assert.AreEqual(new[] { ("b", "mid"), ("c", "late") }, outcome.Result.Matches);
            Assert.AreEqual(new[] { "a", "d" }, outcome.Result.Missing);
            Assert.IsFalse(outcome.Result.Complete);
        }

        [Test]
        public void LargerSizeKeepsOnlyUniversalPair()
        {
            var result = Assign(Pallets, new[] { ("large", 300), ("small", 240) },
                new[] { ("all", 220, 300), ("smallOnly", 240, 240) }).Result;
            Assert.AreEqual(new[] { ("small", "smallOnly"), ("large", "all") }, result.Matches);
            Assert.IsTrue(result.Complete);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutMutationOrReuse()
        {
            var people = new[] { ("b", 250), ("a", 250), ("Z", 250) };
            var stock = new[] { ("a", 220, 260), ("Z", 230, 260) };
            for (int i = 0; i < 2; i++)
            {
                var result = Assign(Pallets, people, stock).Result;
                Assert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, result.Matches);
                Assert.AreEqual(new[] { "b" }, result.Missing);
            }
            Assert.AreEqual(new[] { ("b", 250), ("a", 250), ("Z", 250) }, people);
            Assert.AreEqual(new[] { ("a", 220, 260), ("Z", 230, 260) }, stock);
        }

        [Test]
        public void UnavailableOrInsufficientDeclarationStopsBeforeValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var rejected = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void MalformedScenarioIsNotAShortage()
        {
            var people = new[] { ("p", 240) };
            var stock = new[] { ("s", 230, 250) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, stock));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, people, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 240) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("p", 0) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { people[0], people[0] }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("", 1, 2) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("s", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("s", 2, 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { stock[0], stock[0] }));
        }

        [Test]
        public void ExtremeEndpointAndEmptyInventory()
        {
            var people = new[] { ("p", int.MaxValue) };
            var result = Assign(Pallets, people, new[] { ("s", 1, int.MaxValue) }).Result;
            Assert.AreEqual(new[] { ("p", "s") }, result.Matches);
            var empty = Assign(Pallets, people, Array.Empty<(string, int, int)>()).Result;
            Assert.AreEqual(0, empty.Matches.Count);
            Assert.AreEqual(new[] { "p" }, empty.Missing);
        }
    }
}
