using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Tests.EditMode
{
    public class B1503Tests
    {
        // WORKING_VALUE, metres, radians and simulation seconds.
        static readonly F Dock = new F(0, 0, 0, 4, 10);
        static readonly F Inside = new F(1.25, 0, 0, 2, 8);

        [Test]
        public void EdgeAndGapAreInclusive_ExitMissingAndLongGapRestart()
        {
            var outside = new F(1.26, 0, 0, 2, 8);
            (double time, F? pose)[] samples = {
                (0, Inside), (2, Inside), (3, outside), (4, Inside), (5, Inside),
                (6, null), (7, Inside), (10, Inside), (11, Inside)
            };
            var original = samples.Clone();
            double?[] starts = { null, 0, 0, null, 4, 4, null, 7, 10, 10 };
            double[] durations = { 0, 0, 2, 0, 0, 1, 0, 0, 0, 1 };
            for (int n = 0; n <= samples.Length; n++)
            {
                var result = DockHoldWindow.Evaluate(Dock, 0.25, 2, samples.AsSpan(0, n));
                Assert.That(result.StartSeconds, Is.EqualTo(starts[n]), $"prefix {n}");
                Assert.That(result.DurationSeconds, Is.EqualTo(durations[n]), $"prefix {n}");
            }
            Assert.That(samples, Is.EqualTo(original));
        }

        [Test]
        public void CentredTrailerWithProtrudingCornerDoesNotStartRun()
        {
            var samples = new[] { (0d, (F?)new F(0, 0, Math.PI / 4, 2, 8)) };
            Assert.That(DockHoldWindow.Evaluate(Dock, 0.25, 2, samples).StartSeconds, Is.Null);
        }

        [Test]
        public void RejectsBadOrderEvenAfterMissingPoseAndInvalidNumbers()
        {
            void Reject(double time, F? pose, double tolerance = 0.25, double gap = 2)
            {
                var samples = new[] { (2d, (F?)null), (time, pose) };
                Assert.Catch<ArgumentException>(() => DockHoldWindow.Evaluate(Dock, tolerance, gap, samples));
            }
            Reject(1, Inside);
            Reject(2, Inside);
            Reject(double.NaN, Inside);
            Reject(3, default(F));
            Reject(3, new F(0, 0, double.PositiveInfinity, 2, 8));
            Reject(3, Inside, -1);
            Reject(3, Inside, 0, double.NaN);
        }
    }
}
