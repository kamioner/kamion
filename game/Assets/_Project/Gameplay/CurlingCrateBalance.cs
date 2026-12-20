using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CurlingCrateBalance
    {
        public enum Outcome
        {
            CargoBlocked,
            InvalidData,
            Infeasible,
            Valid
        }

        public enum ViolationKind
        {
            DiameterExceeded,
            HeightExceeded,
            CrateMassExceeded
        }

        public readonly struct SlotSpec
        {
            public readonly string Id;
            public readonly long MaxDiameterMm;
            public readonly long MaxHeightMm;

            public SlotSpec(string id, long maxDiameterMm, long maxHeightMm)
            {
                Id = id;
                MaxDiameterMm = maxDiameterMm;
                MaxHeightMm = maxHeightMm;
            }
        }

        public readonly struct CrateSpec
        {
            public readonly string Id;
            public readonly long TareMassG;
            public readonly long MaxTotalMassG;
            public readonly IReadOnlyList<SlotSpec> Slots;

            public CrateSpec(string id, long tareMassG, long maxTotalMassG, IReadOnlyList<SlotSpec> slots)
            {
                Id = id;
                TareMassG = tareMassG;
                MaxTotalMassG = maxTotalMassG;
                Slots = slots;
            }
        }

        public readonly struct Stone
        {
            public readonly string Id;
            public readonly long DiameterMm;
            public readonly long HeightMm;
            public readonly long MassG;

            public Stone(string id, long diameterMm, long heightMm, long massG)
            {
                Id = id;
                DiameterMm = diameterMm;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        public readonly struct Assignment
        {
            public readonly string SlotId;
            public readonly string StoneId;

            public Assignment(string slotId, string stoneId)
            {
                SlotId = slotId;
                StoneId = stoneId;
            }
        }

        public readonly struct Violation
        {
            public readonly ViolationKind Kind;
            public readonly string CrateId;
            public readonly string SlotId;
            public readonly string StoneId;
            public readonly long Actual;
            public readonly long Limit;

            // Only valid when Actual >= Limit; violations always have Actual > Limit >= 0.
            public long Excess => Actual - Limit;

            public Violation(
                ViolationKind kind,
                string crateId,
                string slotId,
                string stoneId,
                long actual,
                long limit)
            {
                Kind = kind;
                CrateId = crateId;
                SlotId = slotId;
                StoneId = stoneId;
                Actual = actual;
                Limit = limit;
            }
        }

        public sealed class Report
        {
            public string CrateId { get; }
            public long TareMassG { get; }
            public long StonesMassG { get; }
            public long TotalMassG { get; }
            public long MaxTotalMassG { get; }
            public int AssignedCount { get; }
            public IReadOnlyList<Violation> Violations { get; }
            public bool IsValid => Violations.Count == 0;

            internal Report(
                string crateId,
                long tareMassG,
                long stonesMassG,
                long totalMassG,
                long maxTotalMassG,
                int assignedCount,
                List<Violation> violations)
            {
                CrateId = crateId;
                TareMassG = tareMassG;
                StonesMassG = stonesMassG;
                TotalMassG = totalMassG;
                MaxTotalMassG = maxTotalMassG;
                AssignedCount = assignedCount;
                Violations = violations.AsReadOnly();
            }
        }

        // Dimensions are in mm and masses are in g. Unassigned stones and empty slots are allowed.
        // Duplicate slot or stone assignments, unknown references, bad ranges and Int64 mass overflow
        // return InvalidData without a report. Tare exceeding MaxTotalMassG is feasible data with
        // CrateMassExceeded (Infeasible). Violations are ordered by SlotId ordinal, StoneId ordinal,
        // then ViolationKind, with CrateMassExceeded last.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Result) Check(
            CargoFit.Feature? declared,
            CrateSpec crate,
            IReadOnlyList<Stone> stones,
            IReadOnlyList<Assignment> assignments)
        {
            CargoFit.Verdict fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (string.IsNullOrWhiteSpace(crate.Id) ||
                crate.TareMassG < 0 ||
                crate.MaxTotalMassG <= 0 ||
                crate.Slots == null ||
                stones == null ||
                assignments == null)
            {
                return (fit, Outcome.InvalidData, null);
            }

            var slotById = new Dictionary<string, SlotSpec>(crate.Slots.Count, StringComparer.Ordinal);
            for (int i = 0; i < crate.Slots.Count; i++)
            {
                SlotSpec slot = crate.Slots[i];
                if (string.IsNullOrWhiteSpace(slot.Id) ||
                    slot.MaxDiameterMm <= 0 ||
                    slot.MaxHeightMm <= 0 ||
                    slotById.ContainsKey(slot.Id))
                {
                    return (fit, Outcome.InvalidData, null);
                }

                slotById.Add(slot.Id, slot);
            }

            var stoneById = new Dictionary<string, Stone>(stones.Count, StringComparer.Ordinal);
            for (int i = 0; i < stones.Count; i++)
            {
                Stone stone = stones[i];
                if (string.IsNullOrWhiteSpace(stone.Id) ||
                    stone.DiameterMm <= 0 ||
                    stone.HeightMm <= 0 ||
                    stone.MassG <= 0 ||
                    stoneById.ContainsKey(stone.Id))
                {
                    return (fit, Outcome.InvalidData, null);
                }

                stoneById.Add(stone.Id, stone);
            }

            var usedSlots = new HashSet<string>(StringComparer.Ordinal);
            var usedStones = new HashSet<string>(StringComparer.Ordinal);
            var resolved = new List<(SlotSpec Slot, Stone Stone)>(assignments.Count);

            long stonesMassG = 0;
            for (int i = 0; i < assignments.Count; i++)
            {
                Assignment assignment = assignments[i];
                if (string.IsNullOrWhiteSpace(assignment.SlotId) ||
                    string.IsNullOrWhiteSpace(assignment.StoneId) ||
                    !slotById.TryGetValue(assignment.SlotId, out SlotSpec slot) ||
                    !stoneById.TryGetValue(assignment.StoneId, out Stone stone) ||
                    !usedSlots.Add(assignment.SlotId) ||
                    !usedStones.Add(assignment.StoneId))
                {
                    return (fit, Outcome.InvalidData, null);
                }

                try
                {
                    stonesMassG = checked(stonesMassG + stone.MassG);
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }

                resolved.Add((slot, stone));
            }

            long totalMassG;
            try
            {
                totalMassG = checked(crate.TareMassG + stonesMassG);
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null);
            }

            resolved.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.Slot.Id, b.Slot.Id);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Stone.Id, b.Stone.Id);
            });

            var violations = new List<Violation>();
            for (int i = 0; i < resolved.Count; i++)
            {
                SlotSpec slot = resolved[i].Slot;
                Stone stone = resolved[i].Stone;

                if (stone.DiameterMm > slot.MaxDiameterMm)
                {
                    violations.Add(new Violation(
                        ViolationKind.DiameterExceeded,
                        crate.Id,
                        slot.Id,
                        stone.Id,
                        stone.DiameterMm,
                        slot.MaxDiameterMm));
                }

                if (stone.HeightMm > slot.MaxHeightMm)
                {
                    violations.Add(new Violation(
                        ViolationKind.HeightExceeded,
                        crate.Id,
                        slot.Id,
                        stone.Id,
                        stone.HeightMm,
                        slot.MaxHeightMm));
                }
            }

            if (totalMassG > crate.MaxTotalMassG)
            {
                violations.Add(new Violation(
                    ViolationKind.CrateMassExceeded,
                    crate.Id,
                    null,
                    null,
                    totalMassG,
                    crate.MaxTotalMassG));
            }

            var report = new Report(
                crate.Id,
                crate.TareMassG,
                stonesMassG,
                totalMassG,
                crate.MaxTotalMassG,
                resolved.Count,
                violations);

            return (fit, report.IsValid ? Outcome.Valid : Outcome.Infeasible, report);
        }
    }
}
