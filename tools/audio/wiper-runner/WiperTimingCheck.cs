using System;
using System.IO;
using Game.Vehicle.Runtime;

static class WiperTimingCheck
{
    public static int Run(TextWriter output)
    {
        int failures = 0;
        output.WriteLine("scenario,partition,seconds,starts,parks,phase,cycle_seconds,previous_seconds,since_park");
        Compare(WiperMode.Slow, 12f, WiperDrive.SlowSeconds, 0f);
        Compare(WiperMode.Fast, 12f, WiperDrive.FastSeconds, 0f);
        Compare(WiperMode.Intermittent, 12f, WiperDrive.SlowSeconds, WiperDrive.IntermittentPause);
        Compare(WiperMode.Intermittent, 6f, WiperDrive.SlowSeconds, WiperDrive.IntermittentPause);

        var off = Drive(WiperMode.Fast);
        off.Step(WiperDrive.FastSeconds / 2f);
        off.CycleMode();
        Row("FastToOff", "switch", WiperDrive.FastSeconds / 2f, off);
        Check(off.Mode == WiperMode.Off && off.Starts == 1 && off.Parks == 0 && Near(off.Phase, 0.5),
            "Off finishes the active sweep");
        off.Step(WiperDrive.FastSeconds / 2f + 0.25f);
        Row("FastToOff", "park", WiperDrive.FastSeconds + 0.25f, off);
        off.Step(3f);
        Check(off.Starts == 1 && off.Parks == 1 && off.Phase == 0f && Near(off.SecondsSincePark, 3.25),
            "Off parks once and remains idle");

        var change = Drive(WiperMode.Slow);
        change.Step(WiperDrive.SlowSeconds / 2f);
        change.CycleMode();
        Check(change.Starts == 1 && change.Parks == 0 && Near(change.Phase, 0.5) &&
            change.CycleSeconds == WiperDrive.SlowSeconds, "mode change preserves the current sweep");
        change.Step(WiperDrive.SlowSeconds / 2f);
        Row("SlowToFast", "boundary", WiperDrive.SlowSeconds, change);
        Check(change.Starts == 2 && change.Parks == 1 && change.Phase == 0f && change.SecondsSincePark == 0f &&
            change.CycleSeconds == WiperDrive.FastSeconds && change.PreviousCycleSeconds == WiperDrive.SlowSeconds,
            "Fast starts exactly at Slow's park contact");
        change.Step(0.125f);
        var crossing = Drive(WiperMode.Slow);
        crossing.Step(WiperDrive.SlowSeconds / 2f);
        crossing.CycleMode();
        crossing.Step(WiperDrive.SlowSeconds / 2f + 0.125f);
        Row("SlowToFast", "crossing", WiperDrive.SlowSeconds + 0.125f, crossing);
        Check(crossing.Starts == change.Starts && crossing.Parks == change.Parks && Near(crossing.Phase, change.Phase) &&
            Near(crossing.SecondsSincePark, change.SecondsSincePark), "crossing a mode change carries the remainder");

        Console.Error.WriteLine(failures == 0 ? "B-181 PASS" : $"B-181 FAIL ({failures})");
        return failures == 0 ? 0 : 1;

        void Compare(WiperMode mode, float seconds, float cycle, float pause)
        {
            var regular = Drive(mode);
            var irregular = Drive(mode);
            var single = Drive(mode);
            int steps = (int)(seconds / 0.125f);
            for (int i = 0; i < steps; i++)
            {
                regular.Step(0.125f);
                irregular.Step(i % 2 == 0 ? 0.0625f : 0.1875f);
            }
            single.Step(seconds);

            double period = (double)cycle + pause;
            int completePeriods = (int)Math.Floor(seconds / period);
            double intoPeriod = seconds - completePeriods * period;
            bool moving = intoPeriod < cycle;
            int expectedStarts = completePeriods + 1;
            int expectedParks = completePeriods + (moving ? 0 : 1);
            double expectedPhase = moving ? intoPeriod / cycle : 0;
            double sincePark = moving ? intoPeriod + pause : intoPeriod - cycle;
            Verify("regular", regular);
            Verify("irregular", irregular);
            Verify("single", single);

            void Verify(string partition, WiperDrive drive)
            {
                Row(mode.ToString(), partition, seconds, drive);
                Check(drive.Starts == expectedStarts && drive.Parks == expectedParks &&
                    Near(drive.Phase, expectedPhase) && Near(drive.SecondsSincePark, sincePark),
                    $"{mode} {seconds}s {partition}: expected {expectedStarts}/{expectedParks}, phase {expectedPhase:R}, age {sincePark:R}");
            }
        }

        static WiperDrive Drive(WiperMode mode)
        {
            var drive = new WiperDrive();
            while (drive.Mode != mode) drive.CycleMode();
            return drive;
        }

        // Phase and park age are exposed as floats; allow for their final rounding.
        static bool Near(double actual, double expected) => Math.Abs(actual - expected) <= 1e-6;

        void Row(string scenario, string partition, float seconds, WiperDrive drive) =>
            output.WriteLine($"{scenario},{partition},{seconds:R},{drive.Starts},{drive.Parks},{drive.Phase:R},{drive.CycleSeconds:R},{drive.PreviousCycleSeconds:R},{drive.SecondsSincePark:R}");

        void Check(bool passed, string message)
        {
            if (passed) return;
            failures++;
            Console.Error.WriteLine($"FAIL: {message}");
        }
    }
}
