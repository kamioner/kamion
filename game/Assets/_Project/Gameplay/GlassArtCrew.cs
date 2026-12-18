using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtCrew
    {
        public enum Role { Warehouse, Installer }
        public enum Outcome { InvalidData, Unavailable, Reserved }

        public readonly struct Worker
        {
            public readonly string Id;
            public readonly Role Job;

            public Worker(string id, Role job) => (Id, Job) = (id, job);
        }

        // Absolute simulation minutes, [Start, End).
        public readonly struct Shift
        {
            public readonly string WorkerId;
            public readonly long Start, End;

            public Shift(string workerId, long start, long end)
                => (WorkerId, Start, End) = (workerId, start, end);
        }

        public readonly struct Booking
        {
            public readonly string WarehouseId, InstallerId;
            public readonly long Start, End;

            internal Booking(string warehouseId, string installerId, long start, long end)
                => (WarehouseId, InstallerId, Start, End) = (warehouseId, installerId, start, end);
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Booking? Slot) Reserve(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Worker> workers, IReadOnlyList<Shift> shifts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                workers == null || shifts == null)
                return (fit, Outcome.InvalidData, null);

            var roles = new Dictionary<string, Role>(StringComparer.Ordinal);
            foreach (var worker in workers)
            {
                if (string.IsNullOrWhiteSpace(worker.Id) ||
                    (worker.Job != Role.Warehouse && worker.Job != Role.Installer) ||
                    !roles.TryAdd(worker.Id, worker.Job))
                    return (fit, Outcome.InvalidData, null);
            }

            var shiftsByWorker = new List<Shift>(shifts.Count);
            foreach (var shift in shifts)
            {
                if (shift.Start < 0 || shift.End <= shift.Start ||
                    shift.WorkerId == null || !roles.ContainsKey(shift.WorkerId))
                    return (fit, Outcome.InvalidData, null);
                shiftsByWorker.Add(shift);
            }

            shiftsByWorker.Sort((a, b) =>
            {
                int id = string.CompareOrdinal(a.WorkerId, b.WorkerId);
                if (id != 0) return id;
                return a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End);
            });

            var runs = new List<Shift>();
            Shift previous = default;
            foreach (var shift in shiftsByWorker)
            {
                if (shift.WorkerId == previous.WorkerId && shift.Start == previous.Start &&
                    shift.End == previous.End)
                    return (fit, Outcome.InvalidData, null);
                previous = shift;

                int last = runs.Count - 1;
                if (last >= 0 && runs[last].WorkerId == shift.WorkerId && runs[last].End >= shift.Start)
                    runs[last] = new Shift(shift.WorkerId, runs[last].Start, Math.Max(runs[last].End, shift.End));
                else
                    runs.Add(shift);
            }

            runs.Sort((a, b) => a.Start.CompareTo(b.Start));
            long warehouseEnd = 0, installerEnd = 0;
            long? earliest = null;
            foreach (var run in runs)
            {
                var id = run.WorkerId;
                // Only a new shift can extend coverage. Each maximum belongs to one person.
                if (roles[id] == Role.Warehouse)
                    warehouseEnd = Math.Max(warehouseEnd, run.End);
                else
                    installerEnd = Math.Max(installerEnd, run.End);

                long start = Math.Max(arrival, run.Start);
                if (Math.Min(warehouseEnd, installerEnd) - start >= duration)
                {
                    earliest = start;
                    break;
                }
            }

            if (!earliest.HasValue)
                return (fit, Outcome.Unavailable, null);

            long end = checked(earliest.Value + duration);
            string warehouse = null, installer = null;
            foreach (var run in runs)
            {
                if (run.Start > earliest.Value || run.End < end) continue;
                if (roles[run.WorkerId] == Role.Warehouse)
                    warehouse = FirstId(warehouse, run.WorkerId);
                else
                    installer = FirstId(installer, run.WorkerId);
            }
            return (fit, Outcome.Reserved, new Booking(warehouse, installer, earliest.Value, end));
        }

        private static string FirstId(string current, string candidate)
            => current == null || string.CompareOrdinal(candidate, current) < 0 ? candidate : current;
    }
}
