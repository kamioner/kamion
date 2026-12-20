using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandDeckStack;

namespace Game.Tests.EditMode
{
    public class B5603Tests
    {
        // WORKING_VALUE: all sample dimensions and masses.
        static readonly Deck First = new Deck("Z", 50, 500);
        static readonly Deck Second = new Deck("A", 60, 600);

        static StackResult Load(Deck[] decks, long height = 215, long mass = 2120,
            long ph = 100, long pm = 1000, long sh = 5, long sm = 20)
        {
            var answer = Evaluate(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                decks, ph, pm, sh, sm, height, mass);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Status);
            return answer.Result.Value;
        }

        static void Check(StackResult stack, int count, long height, long mass, Refusal reasons)
        {
            Assert.AreEqual(count, stack.PrefixLength);
            Assert.AreEqual(height, stack.HeightMm);
            Assert.AreEqual(mass, stack.GrossMassG);
            Assert.AreEqual(reasons, stack.Reasons);
        }

        [Test] public void GatePrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var answer = Evaluate(declared, null, 0, 0, -1, -1, 0, 0);
                Assert.AreEqual(expected, answer.Status);
                Assert.IsFalse(answer.Result.HasValue);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        [Test] public void EmptyAndSingleHaveNoSpacers()
        {
            Check(Load(Array.Empty<Deck>()), 0, 100, 1000, Refusal.None);
            Check(Load(new[] { First }, 150, 1500), 1, 150, 1500, Refusal.None);
        }

        [Test] public void ExactLimitsIncludeOnlyInternalSpacers()
        {
            Check(Load(new[] { First, Second }), 2, 215, 2120, Refusal.None);
            Check(Load(new[] { First, Second, new Deck("a", 10, 100) }, 230, 2240),
                3, 230, 2240, Refusal.None);
        }

        [Test] public void EachLimitCanBindAlone()
        {
            var decks = new[] { First, Second };
            Check(Load(decks, 214), 1, 150, 1500, Refusal.Height);
            Check(Load(decks, mass: 2119), 1, 150, 1500, Refusal.GrossMass);
        }

        [Test] public void BothBindAndSmallerSuffixIsNeverSubstituted()
        {
            var decks = new[] { First, Second, new Deck("B", 1, 1) };
            for (int i = 0; i < 2; i++)
                Check(Load(decks, 214, 2119), 1, 150, 1500, Refusal.Height | Refusal.GrossMass);
            Assert.AreEqual(First, decks[0]);
            Assert.AreEqual(Second, decks[1]);
            Assert.AreEqual(new Deck("B", 1, 1), decks[2]);
        }

        [Test] public void ZeroPrefixIsFeasibleAsAResult()
        {
            Check(Load(new[] { First }, 149, 1499), 0, 100, 1000, Refusal.Height | Refusal.GrossMass);
            Check(Load(Array.Empty<Deck>(), 99), 0, 100, 1000, Refusal.Height);
        }

        [Test] public void InvalidDefinitionsEvenAfterRefusal()
        {
            Assert.Throws<ArgumentNullException>(() => Load(null));
            Assert.Throws<ArgumentException>(() => Load(new[] { default(Deck) }));
            Assert.Throws<ArgumentException>(() => Load(new[] { new Deck(" ", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Load(new[] { First, Second, First }, 101));
        }

        [Test] public void InvalidRanges()
        {
            var decks = new[] { First };
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(decks, height: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(decks, mass: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(decks, ph: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(decks, pm: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(decks, sh: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(decks, sm: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(new[] { new Deck("X", 0, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(new[] { new Deck("X", 1, -1) }));
        }

        [Test] public void CheckedSumsIncludeSpacer()
        {
            var decks = new[] { First, Second };
            Assert.Throws<OverflowException>(() => Load(decks, long.MaxValue, ph: long.MaxValue));
            Assert.Throws<OverflowException>(() => Load(decks, mass: long.MaxValue, sm: long.MaxValue));
            Check(Load(decks, 210, 2100, sh: 0, sm: 0), 2, 210, 2100, Refusal.None);
        }
    }
}
