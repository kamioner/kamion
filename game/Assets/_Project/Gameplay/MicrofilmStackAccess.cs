using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmStackAccess
    {
        public readonly struct Tray
        {
            public readonly string Id;
            public readonly string BranchId;

            public Tray(string id, string branchId)
            {
                Id = id;
                BranchId = branchId;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<string> TemporaryTrayIds { get; }
            public int PeakBufferTrays { get; }

            internal Plan(List<string> ids, int peak)
            {
                TemporaryTrayIds = ids.AsReadOnly();
                PeakBufferTrays = peak;
            }
        }

        // Stacks in service order, trays top first. A compatible load with no
        // trays for the stop has no plan. Malformed manifests throw ArgumentException.
        public static (CargoFit.Verdict Status, Plan Result) Check(
            CargoFit.Feature? declared, string branchId, params Tray[][] stacks)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (string.IsNullOrWhiteSpace(branchId)) throw new ArgumentException(nameof(branchId));
            if (stacks == null) throw new ArgumentNullException(nameof(stacks));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var temporary = new List<string>();
            int peak = 0;
            bool found = false;
            foreach (var stack in stacks)
            {
                if (stack == null) throw new ArgumentException("Missing stack.", nameof(stacks));
                int deepest = -1;
                for (int i = 0; i < stack.Length; i++)
                {
                    var tray = stack[i];
                    if (string.IsNullOrWhiteSpace(tray.Id) || string.IsNullOrWhiteSpace(tray.BranchId))
                        throw new ArgumentException("Missing tray or branch ID.", nameof(stacks));
                    if (!seen.Add(tray.Id))
                        throw new ArgumentException("Duplicate tray ID.", nameof(stacks));
                    if (tray.BranchId == branchId) deepest = i;
                }

                if (deepest < 0) continue;
                found = true;
                // Only foreign trays above the last delivery must leave the stack.
                // All of them are in the buffer together just before that delivery.
                int start = temporary.Count;
                for (int i = 0; i < deepest; i++)
                    if (stack[i].BranchId != branchId) temporary.Add(stack[i].Id);
                peak = Math.Max(peak, temporary.Count - start);
            }

            return (status, found ? new Plan(temporary, peak) : null);
        }
    }
}
