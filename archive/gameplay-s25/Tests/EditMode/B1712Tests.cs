using System;
using NUnit.Framework;
using static Game.Gameplay.ChillRecoveryClock;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation times and temperatures.
    public class B1712Tests
    {
        [Test]
        public void ClosureResetGapAndExactEndRespectDeclaration()
        {
            Verify(5, new Segment(8, 15, -20));
            Verify(10, new Segment(15, 20, 0), new Segment(10, 14, -10), new Segment(14, 15, 1));
            Verify(null, new Segment(10, 13, 0), new Segment(14, 18, -20));
            Verify(10, new Segment(19, 25, 0), new Segment(15, 19, -20));
        }

        static void Verify(long? delay, params Segment[] samples)
        {
            var copy = (Segment[])samples.Clone();
            foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
            {
                var result = Evaluate(f, 10, 20, -20, 0, 5, samples);
                var expected = f == null ? Outcome.Unknown : f == F.None ? Outcome.Incompatible :
                    delay.HasValue ? Outcome.Confirmed : Outcome.NotConfirmed;
                Assert.AreEqual(expected, result.Status);
                Assert.AreEqual(f == F.Refrigeration ? delay : null, result.DelaySeconds);
                CollectionAssert.AreEqual(copy, samples);
            }
        }

        [Test]
        public void FirstRunClippingAndValidation()
        {
            const long m = long.MaxValue;
            Check(Outcome.Confirmed, 5, m-5, m, 5, new[] {new Segment(m-6,m,0)});
            Check(Outcome.NotConfirmed, null, m-5, m, m, new[] {new Segment(m-6,m,0)});
            Check(Outcome.Confirmed, 2, 0, 10, 2, new[] {new Segment(6,10,0), new Segment(0,3,0)});
            Check(Outcome.NotConfirmed, null, 0, 10, 3, new[] {new Segment(8,12,0)});
            Check(Outcome.NotConfirmed, null, 0, 10, 3, Array.Empty<Segment>());
            Check(Outcome.InvalidInput, null, 0, 10, 1, new[] {new Segment(0,5,0), new Segment(4,6,0)});
            Check(Outcome.InvalidInput, null, 0, 10, 1, new[] {new Segment(3,3,0)});
            Check(Outcome.InvalidInput, null, 0, 10, 1, new[] {new Segment(-1,3,0)});
            Check(Outcome.InvalidInput, null, 0, 10, 1, null);
            Check(Outcome.InvalidInput, null, 0, 10, 0, Array.Empty<Segment>());
            Check(Outcome.InvalidInput, null, 0, 10, 1, Array.Empty<Segment>(), 1, 0);
            Check(Outcome.InvalidInput, null, 10, 10, 1, Array.Empty<Segment>());
        }

        static void Check(Outcome expected, long? delay, long close, long open, long duration,
            Segment[] samples, int min = 0, int max = 0)
        {
            var result = Evaluate(F.Refrigeration, close, open, min, max, duration, samples);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(delay, result.DelaySeconds);
        }
    }
}
