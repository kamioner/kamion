using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GrainAuger;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loads, rates and simulation times.
    public class B2707Tests
    {
        private static readonly (long From, long To)[] Stops = { (105, 109), (102, 106) };

        private static void Check((Status Outcome, long? FinishMinute, long? ShortfallKg) actual,
            Status outcome, long? finish, long? shortage)
        {
            Assert.That(actual.Outcome, Is.EqualTo(outcome));
            Assert.That(actual.FinishMinute, Is.EqualTo(finish));
            Assert.That(actual.ShortfallKg, Is.EqualTo(shortage));
        }

        [Test]
        public void OverlapAndPartialMinute()
        {
            Check(Calculate(LooseBulk, 451, 100, 100, 120, Stops), Status.Completed, 112, 0);
            Check(Calculate(LooseBulk, 451, 100, 100, 112, Stops), Status.Completed, 112, 0);
            Check(Calculate(LooseBulk, 451, 100, 100, 111, Stops), Status.NoSolution, null, 51);
            Check(Calculate(LooseBulk, 200, 100, 100, 120, Stops), Status.Completed, 102, 0);
        }

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Check(Calculate(null, 451, 100, 100, 120, Stops), Status.Unknown, null, null);
            Check(Calculate(None, 451, 100, 100, 120, Stops), Status.Incompatible, null, null);
            Check(Calculate(null, 0, 0, 0, 0, null), Status.Unknown, null, null);
            Check(Calculate(None, 0, 0, 0, 0, null), Status.Incompatible, null, null);
        }

        [Test]
        public void InvalidData()
        {
            Check(Calculate(LooseBulk, 451, 0, 100, 120, Stops), Status.InvalidInput, null, null);
            Check(Calculate(LooseBulk, 0, 100, 100, 120, Stops), Status.InvalidInput, null, null);
            Check(Calculate(LooseBulk, 451, 100, 100, 100, Stops), Status.InvalidInput, null, null);
            Check(Calculate(LooseBulk, 451, 100, 100, 120, null), Status.InvalidInput, null, null);
            Check(Calculate(LooseBulk, 1, 1, 0, 10, new[] { (5L, 4L) }), Status.InvalidInput, null, null);
        }

        [Test]
        public void ClippingAndNestedStops()
        {
            var pauses = new[] { (90L, 104L), (101L, 102L), (104L, 130L) };
            Check(Calculate(LooseBulk, 451, 100, 100, 120, pauses), Status.NoSolution, null, 451);
        }

        [Test]
        public void LongLimits()
        {
            const long max = long.MaxValue;
            var empty = System.Array.Empty<(long, long)>();
            Check(Calculate(LooseBulk, max, max, 0, max, empty), Status.Completed, 1, 0);
            Check(Calculate(LooseBulk, max, max - 1, max - 1, max, empty), Status.NoSolution, null, 1);
            Check(Calculate(LooseBulk, max, 1, 0, max, empty), Status.Completed, max, 0);
        }
    }
}
