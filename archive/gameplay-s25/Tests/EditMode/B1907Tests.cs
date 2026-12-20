using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CrateHubMatch;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1907Tests
    {
        static readonly (string, string, long)[] Load = { ("A", "X", 2), ("B", "Y", 3) };
        static readonly (string, string)[] Both = { ("A", "X"), ("B", "Y") };

        [Test]
        public void ChecksDeclarationBeforeReadingInputs()
        {
            Assert.AreEqual(CargoFit.Verdict.Unknown, Match(null, null, null).Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, Match(None, null, null).Status);
            Assert.AreEqual(0, Match(None, Load, new[] { new Hub("Z", 20, 5, Both) }).Points.Count);
        }

        [Test]
        public void RanksWholeLoadAndExplainsBothFailures()
        {
            var hubs = new[]
            {
                new Hub("a", 20, 5, Both), new Hub("Z", 20, 5, Both),
                new Hub("C", 1, 4, Both),
                new Hub("D", 2, 3, new[] { ("A", "Y"), ("B", "X") }),
                new Hub("A", 21, 5, Both)
            };
            var result = Match(Pallets, Load, hubs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual("Z", result.BestId);
            Assert.AreEqual("a", hubs[0].Id);
            Assert.AreEqual(5, result.Points.Count);
            Assert.AreEqual("C", result.Points[0].Id);
            Assert.AreEqual(1L, result.Points[0].ExcessPieces);
            Assert.AreEqual(0, result.Points[0].Missing.Count);
            Assert.AreEqual("D", result.Points[1].Id);
            Assert.AreEqual(2L, result.Points[1].ExcessPieces);
            CollectionAssert.AreEqual(Load, result.Points[1].Missing);
            Array.Reverse(hubs);
            Assert.AreEqual("Z", Match(Pallets, Load, hubs).BestId);
        }

        [Test]
        public void NoPointOrOnlyOverLimit()
        {
            Assert.IsNull(Match(Pallets, Load, Array.Empty<Hub>()).BestId);
            Assert.IsNull(Match(Pallets, Load, new[] { new Hub("C", 1, 4, Both) }).BestId);
        }

        [Test]
        public void GroupsRepeatedPairsInOrdinalOrder()
        {
            var crates = new[] { ("B", "Y", 3L), ("A", "X", 1L), ("A", "X", 1L) };
            var hub = new Hub("H", 0, 0, new[] { ("a", "X") });
            var point = Match(Pallets, crates, new[] { hub }).Points[0];
            CollectionAssert.AreEqual(Load, point.Missing);
            Assert.AreEqual(5L, point.ExcessPieces);
            Assert.AreEqual("B", crates[0].Item1);
        }

        [Test]
        public void RejectsInvalidInputsAndOverflow()
        {
            var hub = new Hub("H", 0, 5, Both);
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, Load, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, Load, new[] { hub, hub }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { (" ", "X", 1L) }, new[] { hub }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, Load, new[] { new Hub("H", -1, 5, Both) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { ("A", "X", 0L) }, new[] { hub }));
            Assert.Throws<OverflowException>(() => Match(Pallets,
                new[] { ("A", "X", long.MaxValue), ("B", "Y", 1L) }, new[] { hub }));
        }
    }
}
