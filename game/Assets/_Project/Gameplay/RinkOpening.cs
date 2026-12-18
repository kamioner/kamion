using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class RinkOpening
    {
        public enum Status { Unknown, Incompatible, InvalidData, MissingParts, Planned }

        public readonly struct Kit
        {
            public readonly string Id;
            public readonly long Required, AssemblyMinutes;

            public Kit(string id, long required, long assemblyMinutes)
            {
                Id = id;
                Required = required;
                AssemblyMinutes = assemblyMinutes;
            }
        }

        public readonly struct Delivery
        {
            public readonly string KitId;
            public readonly long Minute, Quantity;

            public Delivery(string kitId, long minute, long quantity)
            {
                KitId = kitId;
                Minute = minute;
                Quantity = quantity;
            }
        }

        public readonly struct Timing
        {
            public readonly string KitId;
            public readonly long CompleteMinute, ReadyMinute;
            public readonly int CompletingDeliveryIndex;

            internal Timing(string id, long complete, long ready, int index)
            {
                KitId = id;
                CompleteMinute = complete;
                ReadyMinute = ready;
                CompletingDeliveryIndex = index;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Timing> Timings { get; }
            public IReadOnlyList<string> CriticalKitIds { get; }
            public long ReadyMinute { get; }
            public long LateMinutes { get; }

            internal Plan(List<Timing> timings, long openingMinute)
            {
                Timings = timings.AsReadOnly();
                ReadyMinute = timings.Max(t => t.ReadyMinute);
                LateMinutes = Math.Max(0L, ReadyMinute - openingMinute);
                CriticalKitIds = timings.Where(t => t.ReadyMinute == ReadyMinute)
                    .Select(t => t.KitId).ToList().AsReadOnly();
            }
        }

        public static (Status Status, Plan Plan) Evaluate(CargoFit.Feature? declared,
            long openingMinute, IReadOnlyList<Kit> kits, IReadOnlyList<Delivery> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (openingMinute < 0 || kits == null || kits.Count == 0 || deliveries == null)
                return (Status.InvalidData, null);

            var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var kit in kits)
            {
                if (string.IsNullOrWhiteSpace(kit.Id) || kit.Required <= 0 ||
                    kit.AssemblyMinutes < 0 || remaining.ContainsKey(kit.Id))
                    return (Status.InvalidData, null);
                remaining.Add(kit.Id, kit.Required);
            }

            // Stable ordering preserves the input index for simultaneous deliveries.
            var completed = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (int i in Enumerable.Range(0, deliveries.Count).OrderBy(i => deliveries[i].Minute))
            {
                var d = deliveries[i];
                if (d.Minute < 0 || d.Quantity <= 0 || string.IsNullOrWhiteSpace(d.KitId) ||
                    !remaining.TryGetValue(d.KitId, out long needed))
                    return (Status.InvalidData, null);

                // Count down to zero so even very large surplus cannot overflow.
                if (needed == 0) continue;
                remaining[d.KitId] = Math.Max(0L, needed - d.Quantity);
                if (d.Quantity >= needed) completed.Add(d.KitId, i);
            }

            var timings = new List<Timing>();
            foreach (var kit in kits.OrderBy(k => k.Id, StringComparer.Ordinal))
            {
                if (!completed.TryGetValue(kit.Id, out int index)) continue;
                long minute = deliveries[index].Minute;
                if (kit.AssemblyMinutes > long.MaxValue - minute)
                    return (Status.InvalidData, null);
                timings.Add(new Timing(kit.Id, minute, minute + kit.AssemblyMinutes, index));
            }

            if (timings.Count != kits.Count) return (Status.MissingParts, null);
            return (Status.Planned, new Plan(timings, openingMinute));
        }
    }
}
