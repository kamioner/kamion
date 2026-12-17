using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.BulkBinDraw;

namespace Game.Tests.EditMode
{
    public class B1804Tests
    {
        // WORKING_VALUE, kg
        static Bin[] Scenario() => new[]
        {
            new Bin("Z", "w", 70, 20),
            new Bin("A", "W", 90, 0),
            new Bin("B", "w", 5, 10),
            new Bin("a", "w", 80, 20)
        };

        [TestCase(75L, 25L, 0L)]
        [TestCase(125L, 60L, 15L)]
        public void UsesOnlyMatchingSurplusInInputOrder(long demand, long last, long shortage)
        {
            var bins = Scenario();
            var result = Plan(F.LooseBulk, "w", demand, bins);
            Assert.AreEqual(V.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("Z", 50L), ("a", last) }, result.Draws);
            Assert.AreEqual(shortage, result.ShortageKg);
            CollectionAssert.AreEqual(Scenario(), bins);
        }

        [Test]
        public void ChecksDeclarationBeforePlanning()
        {
            foreach (F? declared in new F?[] { null, F.None })
            {
                var result = Plan(declared, "w", 75, Scenario());
                Assert.AreEqual(declared == null ? V.Unknown : V.Incompatible, result.Status);
                Assert.IsEmpty(result.Draws);
                Assert.IsNull(result.ShortageKg);
            }
            Assert.AreEqual(V.Unknown, Plan(null, null, -1, null).Status);
        }

        [Test]
        public void HandlesEmptyAndExtremeInputsWithoutSummingStock()
        {
            Assert.IsEmpty(Plan(F.LooseBulk, "w", 0, Scenario()).Draws);
            Assert.AreEqual(7L, Plan(F.LooseBulk, "w", 7, Array.Empty<Bin>()).ShortageKg);
            var result = Plan(F.LooseBulk | F.Pallets, "w", long.MaxValue, new[]
            {
                new Bin("x", "w", long.MaxValue, 1),
                new Bin("y", "w", long.MaxValue, 0)
            });
            Assert.AreEqual(0L, result.ShortageKg);
            CollectionAssert.AreEqual(new[] { ("x", long.MaxValue - 1), ("y", 1L) }, result.Draws);
        }

        [Test]
        public void RejectsMalformedInputsEvenAfterDemandIsMet()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(F.LooseBulk, "w", 1, null));
            Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, " ", 1, Scenario()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(F.LooseBulk, "w", -1, Scenario()));
            var first = Scenario()[0];
            foreach (var bad in new[]
            {
                default(Bin), first, new Bin("x", "", 1, 0),
                new Bin("x", "w", -1, 0), new Bin("x", "w", 1, -1)
            })
                Assert.Throws<ArgumentException>(() => Plan(F.LooseBulk, "w", 1, new[] { first, bad }));
        }
    }
}
