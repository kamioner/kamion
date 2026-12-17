using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using Crate = Game.Gameplay.CrateDamageCredit.Crate;

namespace Game.Tests.EditMode
{
    public sealed class B1913Tests
    {
        // WORKING_VALUE, amounts in grosze.
        readonly Dictionary<string, long> fees = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase)
            { ["p"] = 200, ["r"] = 250 };

        [Test]
        public void DeclarationGatesPricing()
        {
            foreach (var (feature, expected) in new (F?, V)[] {
                (null, V.Unknown), (F.None, V.Incompatible), ((F)8, V.Unknown) })
            {
                var result = CrateDamageCredit.Calculate(feature, null, null);
                Assert.IsTrue(result.Status == expected && result.DeductedGr == null && result.RefundGr == null);
            }
        }

        [Test]
        public void PricesDistinctDamagePerCrate()
        {
            var crates = new[] {
                new Crate("C", 800, new[]{"X","p"}),
                new Crate("B", 300, new[]{"p","r"}),
                new Crate("A", 500, new[]{"p","p"})
            };
            var result = CrateDamageCredit.Calculate(F.Pallets, crates, fees);
            Assert.IsTrue(result.Status == V.Compatible && result.DeductedGr == 500 && result.RefundGr == 300);
            Assert.IsTrue(result.Priced.Count == 2 && result.Priced[0] == ("A", 200L, 300L));
            Assert.IsTrue(result.Priced[1] == ("B", 300L, 0L));
            Assert.IsTrue(result.ReviewIds.Count == 1 && result.ReviewIds[0] == "C");
            Assert.IsTrue(crates[0].Id == "C" && crates[2].Codes.Count == 2);
        }

        [Test]
        public void UnknownAfterCapAndOrdinalOrdering()
        {
            var result = CrateDamageCredit.Calculate(F.Pallets | F.LooseBulk, new[] {
                new Crate("a", 1, new[]{"p","P"}),
                new Crate("A", 0, new[]{"X"}),
                new Crate("Z", 5, Array.Empty<string>())
            }, fees);
            Assert.IsTrue(result.ReviewIds.Count == 2 && result.ReviewIds[0] == "A" && result.ReviewIds[1] == "a");
            Assert.IsTrue(result.DeductedGr == 0 && result.RefundGr == 5);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var item = new Crate("A", 1, new[]{"p"});
            Assert.Throws<ArgumentException>(() => CrateDamageCredit.Calculate(F.Pallets, new[]{item,item}, fees));
            foreach (var invalid in new[]{new Crate("A",-1,new[]{"p"}), new Crate("A",1,null),
                new Crate(" ",1,new[]{"p"}), new Crate("A",1,new[]{""})})
                Assert.Throws<ArgumentException>(() => CrateDamageCredit.Calculate(F.Pallets, new[]{invalid}, fees));
            Assert.Throws<ArgumentException>(() => CrateDamageCredit.Calculate(F.Pallets, new[]{item},
                new Dictionary<string,long>{{"p",-1}}));
        }

        [Test]
        public void CapsBeforeSummingAndChecksBothTotals()
        {
            var large = new Dictionary<string,long>{{"p",long.MaxValue},{"r",long.MaxValue}};
            var first = new Crate("A", long.MaxValue, new[]{"p","r"});
            var second = new Crate("B", 1, new[]{"p"});
            Assert.IsTrue(CrateDamageCredit.Calculate(F.Pallets, new[]{first}, large).DeductedGr == long.MaxValue);
            Assert.Throws<OverflowException>(() => CrateDamageCredit.Calculate(F.Pallets, new[]{first,second}, large));
            Assert.Throws<OverflowException>(() => CrateDamageCredit.Calculate(F.Pallets, new[]{
                new Crate("A",long.MaxValue,Array.Empty<string>()), new Crate("B",1,Array.Empty<string>())}, fees));
        }
    }
}
