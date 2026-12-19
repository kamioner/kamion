using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeSetup
    {
        public sealed class Schedule
        {
            public long CalibrationStartMinute { get; }
            public long ReadyMinute { get; }
            public long SlackMinutes { get; }
            public bool OnTime => SlackMinutes >= 0;
            public IReadOnlyList<string> LimitingStageIds { get; }

            internal Schedule(long start, long ready, long show, List<string> stages)
            {
                CalibrationStartMinute = start;
                ReadyMinute = ready;
                SlackMinutes = checked(show - ready);
                LimitingStageIds = stages.AsReadOnly();
            }
        }

        // Absolute simulation minutes. Power remains available from powerMinute onward.
        public static (CargoFit.Verdict Status, Schedule Result) Calculate(
            CargoFit.Feature? declared, long unloadedMinute, long assemblyMinutes,
            long stabilizationMinutes, long powerMinute, long calibrationMinutes, long showMinute,
            string assemblyId, string opticsId, string powerId)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (unloadedMinute < 0) throw new ArgumentOutOfRangeException(nameof(unloadedMinute));
            if (assemblyMinutes < 0) throw new ArgumentOutOfRangeException(nameof(assemblyMinutes));
            if (stabilizationMinutes < 0) throw new ArgumentOutOfRangeException(nameof(stabilizationMinutes));
            if (powerMinute < 0) throw new ArgumentOutOfRangeException(nameof(powerMinute));
            if (calibrationMinutes < 0) throw new ArgumentOutOfRangeException(nameof(calibrationMinutes));
            if (showMinute < 0) throw new ArgumentOutOfRangeException(nameof(showMinute));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in new[] { assemblyId, opticsId, powerId })
            {
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                    throw new ArgumentException("Expected distinct, nonblank, trimmed stage IDs.");
            }

            long assembled = checked(unloadedMinute + assemblyMinutes);
            long stable = checked(unloadedMinute + stabilizationMinutes);
            long start = Math.Max(Math.Max(assembled, stable), powerMinute);
            long ready = checked(start + calibrationMinutes);

            var limiting = new List<string>();
            if (assembled == start) limiting.Add(assemblyId);
            if (stable == start) limiting.Add(opticsId);
            if (powerMinute == start) limiting.Add(powerId);
            limiting.Sort(StringComparer.Ordinal);
            return (fit.Status, new Schedule(start, ready, showMinute, limiting));
        }
    }
}
