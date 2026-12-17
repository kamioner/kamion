using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupLatest
    {
        public enum Status { Unknown, Incompatible, Invalid, Infeasible, Feasible }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long? DriveFromPrevious, Open, Close, Service;

            public Stop(string id, long? driveFromPrevious, long? open, long? close, long? service)
            {
                Id = id;
                DriveFromPrevious = driveFromPrevious;
                Open = open;
                Close = close;
                Service = service;
            }
        }

        // Absolute minutes start at zero. The first drive starts at the base.
        // Delivery is due by deadline, including any service at the destination.
        public static (Status Outcome, long? Departure) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Stop> route,
            long? finalDrive, long? deadline, long? deliveryService = 0)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (route == null || !finalDrive.HasValue || !deadline.HasValue || !deliveryService.HasValue)
                return (Status.Unknown, null);
            if (route.Count == 0 || finalDrive < 0 || deadline < 0 || deliveryService < 0)
                return (Status.Invalid, null);

            // Validate the entire input before deciding feasibility.
            for (int i = 0; i < route.Count; i++)
            {
                Stop s = route[i];
                if (s.Id == null || !s.DriveFromPrevious.HasValue || !s.Open.HasValue ||
                    !s.Close.HasValue || !s.Service.HasValue)
                    return (Status.Unknown, null);
                if (string.IsNullOrWhiteSpace(s.Id) || s.DriveFromPrevious < 0 ||
                    s.Open < 0 || s.Close <= s.Open || s.Service < 0)
                    return (Status.Invalid, null);
            }

            // Subtract one duration at a time from a nonnegative minute.
            // No sum of durations needs to fit in a long.
            long latest = deadline.Value - deliveryService.Value;
            if (latest < finalDrive.Value) return (Status.Infeasible, null);
            latest -= finalDrive.Value;
            for (int i = route.Count - 1; i >= 0; i--)
            {
                Stop s = route[i];
                long start = Math.Min(latest, s.Close.Value) - s.Service.Value;
                // Even instantaneous pickup must start inside [open, close).
                start = Math.Min(start, s.Close.Value - 1);
                if (start < s.Open.Value || start < s.DriveFromPrevious.Value)
                    return (Status.Infeasible, null);
                latest = start - s.DriveFromPrevious.Value;
            }
            return (Status.Feasible, latest);
        }
    }
}
