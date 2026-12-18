using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressGate
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoWindow, Scheduled }

        public readonly struct Window
        {
            public readonly string Id;
            public readonly long OpenMinute, CloseMinute;

            public Window(string id, long openMinute, long closeMinute)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string WindowId;
            public readonly long? WaitMinutes, DepartureMinute;

            internal Result(Status state, string windowId = null, long? wait = null, long? departure = null)
            {
                State = state;
                WindowId = windowId;
                WaitMinutes = wait;
                DepartureMinute = departure;
            }
        }

        // Absolute simulation minutes. Loading must fit in one window, including its closing minute.
        public static Result Plan(CargoFit.Feature? declared, long nowMinute, long travelMinutes,
            long loadingMinutes, IReadOnlyList<Window> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);

            if (windows == null || nowMinute < 0 || travelMinutes < 0 || loadingMinutes <= 0 ||
                nowMinute > long.MaxValue - travelMinutes)
                return new Result(Status.InvalidData);

            long arrival = nowMinute + travelMinutes;
            if (arrival > long.MaxValue - loadingMinutes)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoWindow);
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id) ||
                    window.OpenMinute < 0 || window.CloseMinute <= window.OpenMinute)
                    return new Result(Status.InvalidData);

                long start = Math.Max(arrival, window.OpenMinute);
                // Check remaining time before adding, even for windows near long.MaxValue.
                if (window.CloseMinute - start < loadingMinutes)
                    continue;

                long departure = start + loadingMinutes;
                if (!best.DepartureMinute.HasValue || departure < best.DepartureMinute.Value ||
                    (departure == best.DepartureMinute.Value && string.CompareOrdinal(window.Id, best.WindowId) < 0))
                    best = new Result(Status.Scheduled, window.Id, start - arrival, departure);
            }
            return best;
        }
    }
}
