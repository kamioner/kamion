using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomePickup
    {
        public readonly struct Module
        {
            public readonly string Id;
            public readonly long CoolingMinutes, PackingMinutes;
            // Confirmed completion replaces the estimate, including for unused modules.
            public readonly long? PackedAt;

            public Module(string id, long coolingMinutes, long packingMinutes, long? packedAt = null)
            {
                Id = id;
                CoolingMinutes = coolingMinutes;
                PackingMinutes = packingMinutes;
                PackedAt = packedAt;
            }
        }

        public readonly struct Use
        {
            public readonly string ModuleId;
            public readonly long EndMinute;

            public Use(string moduleId, long endMinute)
            {
                ModuleId = moduleId;
                EndMinute = endMinute;
            }
        }

        public enum Status { Blocked, InvalidData, Infeasible, Ready }

        public sealed class Plan
        {
            public long PickupMinute { get; }
            public string CriticalId { get; }
            public IReadOnlyDictionary<string, long> ReadyMinutes { get; }

            internal Plan(long minute, string id, Dictionary<string, long> ready)
            {
                PickupMinute = minute;
                CriticalId = id;
                ReadyMinutes = new System.Collections.ObjectModel.ReadOnlyDictionary<string, long>(ready);
            }
        }

        // All times are continuous simulation minutes. The deadline includes completion.
        public static (CargoFit.Verdict Fit, Status State, Plan Pickup) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Module> modules, IReadOnlyList<Use> uses,
            long deadline = long.MaxValue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            if (modules == null || modules.Count == 0 || uses == null || deadline < 0)
                return (fit, Status.InvalidData, null);

            var last = new Dictionary<string, long?>(StringComparer.Ordinal);
            foreach (var module in modules)
            {
                if (string.IsNullOrWhiteSpace(module.Id) || module.CoolingMinutes < 0 ||
                    module.PackingMinutes < 0 || module.PackedAt < 0 || last.ContainsKey(module.Id))
                    return (fit, Status.InvalidData, null);
                last.Add(module.Id, null);
            }

            foreach (var use in uses)
            {
                if (use.ModuleId == null || use.EndMinute < 0 ||
                    !last.TryGetValue(use.ModuleId, out var previous))
                    return (fit, Status.InvalidData, null);
                if (!previous.HasValue || use.EndMinute > previous.Value)
                    last[use.ModuleId] = use.EndMinute;
            }

            var ready = new Dictionary<string, long>(StringComparer.Ordinal);
            long pickup = -1;
            string critical = null;
            foreach (var module in modules)
            {
                long? end = last[module.Id];
                long minute;
                if (module.PackedAt.HasValue)
                {
                    minute = module.PackedAt.Value;
                    if (end > minute) return (fit, Status.InvalidData, null);
                }
                else
                {
                    if (!end.HasValue) return (fit, Status.InvalidData, null);
                    try
                    {
                        minute = checked(end.Value + module.CoolingMinutes + module.PackingMinutes);
                    }
                    catch (OverflowException)
                    {
                        return (fit, Status.InvalidData, null);
                    }
                }

                ready.Add(module.Id, minute);
                if (minute > pickup || (minute == pickup && string.CompareOrdinal(module.Id, critical) < 0))
                {
                    pickup = minute;
                    critical = module.Id;
                }
            }

            if (pickup > deadline) return (fit, Status.Infeasible, null);
            return (fit, Status.Ready, new Plan(pickup, critical, ready));
        }
    }
}
