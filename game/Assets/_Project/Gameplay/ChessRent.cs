using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessRent
    {
        public enum Status { Success, CargoBlocked, InvalidData, Overlap, Overflow }

        public readonly struct Session
        {
            public readonly string Id, Serial;
            public readonly long Start, End;

            public Session(string id, string serial, long start, long end)
            {
                Id = id;
                Serial = serial;
                Start = start;
                End = end;
            }
        }

        public sealed class Invoice
        {
            public readonly IReadOnlyList<(string Serial, long Minutes, long BillableMinutes,
                long Blocks, long Grosze)> Lines;
            public readonly long TotalGrosze;

            internal Invoice(List<(string, long, long, long, long)> lines, long total)
            {
                Lines = lines.AsReadOnly();
                TotalGrosze = total;
            }
        }

        // One tariff for the plan. Each serial gets its own allowance and cap.
        public static (CargoFit.Verdict Fit, Status State, Invoice Bill) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Session> sessions,
            long freeMinutes, long blockMinutes, long blockGrosze, long capGrosze)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null);
            if (sessions == null || freeMinutes < 0 || blockMinutes <= 0 ||
                blockGrosze < 0 || capGrosze < 0)
                return (fit, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var devices = new SortedDictionary<string, List<Session>>(StringComparer.Ordinal);
            foreach (var s in sessions)
            {
                if (string.IsNullOrWhiteSpace(s.Id) || !ids.Add(s.Id) ||
                    string.IsNullOrWhiteSpace(s.Serial) || s.Start < 0 || s.End <= s.Start)
                    return (fit, Status.InvalidData, null);
                if (!devices.TryGetValue(s.Serial, out var group))
                    devices.Add(s.Serial, group = new List<Session>());
                group.Add(s);
            }

            var lines = new List<(string, long, long, long, long)>();
            long total = 0;
            foreach (var device in devices)
            {
                device.Value.Sort((a, b) => a.Start.CompareTo(b.Start));
                long minutes = 0, lastEnd = 0;
                foreach (var s in device.Value)
                {
                    if (s.Start < lastEnd) return (fit, Status.Overlap, null);
                    // Disjoint intervals on a nonnegative axis sum to at most the last end.
                    minutes += s.End - s.Start;
                    lastEnd = s.End;
                }

                long paid = Math.Max(0L, minutes - freeMinutes);
                long blocks = paid == 0 ? 0 : 1 + (paid - 1) / blockMinutes;
                long amount = blocks > 0 && blockGrosze > capGrosze / blocks
                    ? capGrosze : blocks * blockGrosze;
                if (amount > long.MaxValue - total) return (fit, Status.Overflow, null);
                total += amount;
                lines.Add((device.Key, minutes, paid, blocks, amount));
            }
            return (fit, Status.Success, new Invoice(lines, total));
        }
    }
}
