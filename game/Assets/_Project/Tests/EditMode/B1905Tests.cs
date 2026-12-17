using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CrateSlotDemand;

namespace Game.Tests.EditMode
{
    public class B1905Tests
    {
        private readonly Dictionary<string,long> limits = new Dictionary<string,long> { ["X"]=10, ["Y"]=5 };
        private readonly (string,string,long)[] batches = { ("a","X",4), ("A","X",6), ("A","Y",3), ("A","X",4) };

        [Test]
        public void CombinesOnlyMatchingOwnersAndTypesBeforeRounding()
        {
            var original = batches.ToArray();
            var result = Calculate(Feature.Pallets, 2, batches, limits);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(3L, result.RequiredSlots);
            Assert.AreEqual(8L, result.FreeUnits);
            Assert.AreEqual(1L, result.MissingSlots);
            CollectionAssert.AreEqual(original, batches);
            CollectionAssert.AreEqual(new[] { ("A","X",10L,1L,0L), ("A","Y",3L,1L,2L), ("a","X",4L,1L,6L) },
                result.Groups.Select(g => (g.OwnerId,g.TypeId,g.Units,g.Slots,g.FreeUnits)));
            CollectionAssert.AreEqual(result.Groups, Calculate(Feature.Pallets, 2, batches.Reverse(), limits).Groups);
        }

        [Test]
        public void ChecksDeclarationBeforeReadingInputs()
        {
            foreach (var (feature, expected) in new[] { ((Feature?)null, Verdict.Unknown), (Feature.None, Verdict.Incompatible), ((Feature)8, Verdict.Unknown) })
            {
                var blocked = Calculate(feature, -1, null, null);
                Assert.IsTrue(blocked.Status == expected && blocked.Groups.Count == 0 &&
                    blocked.RequiredSlots == null && blocked.FreeUnits == null && blocked.MissingSlots == null);
            }
        }

        [Test]
        public void HandlesEmptyAndMaximumQuantities()
        {
            var empty = Calculate(Feature.Pallets, 0, Array.Empty<(string,string,long)>(), limits);
            Assert.IsTrue(empty.RequiredSlots == 0 && empty.FreeUnits == 0 && empty.MissingSlots == 0);
            var large = Calculate(Feature.Pallets, long.MaxValue, new[] { ("A","X",long.MaxValue) }, limits);
            Assert.IsTrue(large.RequiredSlots == long.MaxValue / 10 + 1 && large.FreeUnits == 3 && large.MissingSlots == 0);
        }

        [Test]
        public void RejectsInvalidInputAndOverflow()
        {
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","x",1L) }, new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase) { ["X"]=1 }));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, 0, batches, new Dictionary<string,long> { ["X"]=0 }));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, 0, new[] { (" ","X",1L) }, limits));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",-1L) }, limits));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, -1, batches, limits));
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, 0, null, limits));
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, 0, batches, null));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",long.MaxValue), ("A","X",1L) }, limits));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",long.MaxValue), ("B","X",1L) }, new Dictionary<string,long> { ["X"]=1 }));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, 0, new[] { ("A","X",1L), ("B","X",1L) }, new Dictionary<string,long> { ["X"]=long.MaxValue }));
        }
    }
}
