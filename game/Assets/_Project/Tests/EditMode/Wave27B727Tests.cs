using System;
using Game.Controls;
using NUnit.Framework;

public class Wave27B727Tests
{
    // WORKING_VALUE: synthetic full spans, one-sided cab lock, sampling and settling criteria.
    const float DeviceSpan = 900f, CabLock = 800f, Tolerance = 0.001f;

    [TestCase(WheelSteerMapping.ScaledToLock)]
    [TestCase(WheelSteerMapping.OneToOne)]
    public void SettledColumnTracksProfileAcrossRangeChanges(WheelSteerMapping mode)
    {
        var profile = new WheelDeviceProfile { deviceRangeDeg = DeviceSpan };
        var profiles = new WheelProfileSet { profiles = new[] { profile } };
        var column = new SteeringColumn(lockDeg: CabLock);
        foreach (int span in new[] { 900, 540, 270 })
        {
            profile.defaultRangeDeg = span;
            profiles.Sanitize();
            Assert.That(profile.defaultRangeDeg, Is.EqualTo(span));
            var angles = new float[21];
            for (int i = -10; i <= 10; i++)
            {
                float device = WheelSteeringMap.DeviceDeg(i / 10f, profile.deviceRangeDeg);
                int physical = i * 45;
                Assert.That(device, Is.EqualTo(physical).Within(Tolerance));
                float command = WheelSteeringMap.Command(device, profile.defaultRangeDeg, column.LockDeg, mode);
                for (int step = 0; step < 450; step++)
                    column.Step(0.01f, command * column.LockDeg, true, 0f, 0f);

                // Reference uses only the fixture angles and requested full span.
                double expected = mode == WheelSteerMapping.ScaledToLock
                    ? CabLock * Math.Max(-1d, Math.Min(1d, 2d * physical / span))
                    : Math.Max(-span / 2d, Math.Min(span / 2d, physical));
                float min = column.AngleDeg, max = min;
                for (int step = 0; step < 50; step++)
                {
                    column.Step(0.01f, command * column.LockDeg, true, 0f, 0f);
                    min = Math.Min(min, column.AngleDeg);
                    max = Math.Max(max, column.AngleDeg);
                }
                float actual = column.AngleDeg;
                string row = FormattableString.Invariant(
                    $"B727|{mode}|{span}|{(double)device:F5}|{expected:F6}|{(double)actual:F6}|{Math.Abs(actual - expected):F6}");
                TestContext.WriteLine(row);
                Assert.That(max - min, Is.LessThanOrEqualTo(Tolerance), row);
                Assert.That(actual, Is.EqualTo(expected).Within(Tolerance), row);
                angles[i + 10] = actual;
                if (i > 0)
                    Assert.That(actual, Is.EqualTo(-angles[10 - i]).Within(Tolerance), row);
            }
        }
    }
}
