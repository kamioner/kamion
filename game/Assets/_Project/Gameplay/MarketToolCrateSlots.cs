using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10307: skrzynki narzędziowe w przegródkach (jarmark bożonarodzeniowy na Podlasiu).
    // Czysty C# (LangVersion 9.0), jedyna zależność: CargoFit.
    // Sprawdza podany przydział skrzynek narzędziowych do przegródek palety według:
    // - wymiarów wewnętrznych przegródki (z uwzględnieniem grubości ścianek bocznych, dna i pokrywy),
    // - wyłączności przegródki (maksymalnie jedna skrzynka w przegródce),
    // - łącznej masy brutto palety z tarą palety i przegródek (g).
    // Zwraca wszystkie naruszenia z ID. Wejście nie jest modyfikowane.
    // Kolejność zdarzeń przydziału (wymiary, zajętość) jest zachowana; remisy palet,
    // przegródek i nieprzydzielonych skrzynek rozstrzygane są po ID ordinal.
    public static class MarketToolCrateSlots
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Valid
        }

        public enum ViolationKind
        {
            LengthExceeded,
            WidthExceeded,
            HeightExceeded,
            SlotOccupied,
            PalletOverweight,
            MassOverflow
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long TareMassG;
            public readonly long MaxGrossMassG;

            public Pallet(string id, long tareMassG, long maxGrossMassG)
            {
                Id = id;
                TareMassG = tareMassG;
                MaxGrossMassG = maxGrossMassG;
            }
        }

        public readonly struct Slot
        {
            public readonly string Id;
            public readonly string PalletId;
            public readonly long OuterLengthMm;
            public readonly long OuterWidthMm;
            public readonly long OuterHeightMm;
            public readonly long WallThicknessMm;
            public readonly long BottomThicknessMm;
            public readonly long TopThicknessMm;
            public readonly long TareMassG;

            public Slot(
                string id,
                string palletId,
                long outerLengthMm,
                long outerWidthMm,
                long outerHeightMm,
                long wallThicknessMm,
                long bottomThicknessMm = 0L,
                long topThicknessMm = 0L,
                long tareMassG = 0L)
            {
                Id = id;
                PalletId = palletId;
                OuterLengthMm = outerLengthMm;
                OuterWidthMm = outerWidthMm;
                OuterHeightMm = outerHeightMm;
                WallThicknessMm = wallThicknessMm;
                BottomThicknessMm = bottomThicknessMm;
                TopThicknessMm = topThicknessMm;
                TareMassG = tareMassG;
            }
        }

        public readonly struct ToolCrate
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly long WidthMm;
            public readonly long HeightMm;
            public readonly long MassG;
            public readonly bool AllowRotate90;

            public ToolCrate(
                string id,
                long lengthMm,
                long widthMm,
                long heightMm,
                long massG,
                bool allowRotate90 = false)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
                MassG = massG;
                AllowRotate90 = allowRotate90;
            }
        }

        public readonly struct Assignment
        {
            public readonly string CrateId;
            public readonly string SlotId;

            public Assignment(string crateId, string slotId)
            {
                CrateId = crateId;
                SlotId = slotId;
            }
        }

        public sealed class SlotGeometry
        {
            public string SlotId { get; }
            public string PalletId { get; }
            public long InnerLengthMm { get; }
            public long InnerWidthMm { get; }
            public long InnerHeightMm { get; }
            public long TareMassG { get; }

            internal SlotGeometry(
                string slotId,
                string palletId,
                long innerLengthMm,
                long innerWidthMm,
                long innerHeightMm,
                long tareMassG)
            {
                SlotId = slotId;
                PalletId = palletId;
                InnerLengthMm = innerLengthMm;
                InnerWidthMm = innerWidthMm;
                InnerHeightMm = innerHeightMm;
                TareMassG = tareMassG;
            }
        }

        public sealed class PlacedCrate
        {
            public int EventIndex { get; }
            public string CrateId { get; }
            public string SlotId { get; }
            public string PalletId { get; }
            public bool Rotated90 { get; }
            public long MassG { get; }

            internal PlacedCrate(
                int eventIndex,
                string crateId,
                string slotId,
                string palletId,
                bool rotated90,
                long massG)
            {
                EventIndex = eventIndex;
                CrateId = crateId;
                SlotId = slotId;
                PalletId = palletId;
                Rotated90 = rotated90;
                MassG = massG;
            }
        }

        public sealed class Violation
        {
            public ViolationKind Kind { get; }
            public string PalletId { get; }
            public string SlotId { get; }
            public string CrateId { get; }
            public int? EventIndex { get; }
            public long? ActualValue { get; }
            public long? LimitValue { get; }
            public long? ExcessValue { get; }
            public string Message { get; }

            internal Violation(
                ViolationKind kind,
                string palletId,
                string slotId,
                string crateId,
                int? eventIndex,
                long? actualValue,
                long? limitValue,
                long? excessValue,
                string message)
            {
                Kind = kind;
                PalletId = palletId;
                SlotId = slotId;
                CrateId = crateId;
                EventIndex = eventIndex;
                ActualValue = actualValue;
                LimitValue = limitValue;
                ExcessValue = excessValue;
                Message = message;
            }
        }

        public sealed class PalletSummary
        {
            public string PalletId { get; }
            public long PalletTareMassG { get; }
            public long? SlotsTareMassG { get; }
            public long? CratesMassG { get; }
            public long? GrossMassG { get; }
            public long MaxGrossMassG { get; }
            public long? OverweightG { get; }
            public int AssignedCrateCount { get; }
            public bool HasMassOverflow { get; }
            public bool IsOverweight { get; }

            internal PalletSummary(
                string palletId,
                long palletTareMassG,
                long? slotsTareMassG,
                long? cratesMassG,
                long? grossMassG,
                long maxGrossMassG,
                long? overweightG,
                int assignedCrateCount,
                bool hasMassOverflow,
                bool isOverweight)
            {
                PalletId = palletId;
                PalletTareMassG = palletTareMassG;
                SlotsTareMassG = slotsTareMassG;
                CratesMassG = cratesMassG;
                GrossMassG = grossMassG;
                MaxGrossMassG = maxGrossMassG;
                OverweightG = overweightG;
                AssignedCrateCount = assignedCrateCount;
                HasMassOverflow = hasMassOverflow;
                IsOverweight = isOverweight;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<SlotGeometry> SlotGeometries { get; }
            public IReadOnlyList<PlacedCrate> Placements { get; }
            public IReadOnlyList<PalletSummary> Pallets { get; }
            public IReadOnlyList<Violation> Violations { get; }
            public IReadOnlyList<string> UnassignedCrateIds { get; }

            internal Report(
                List<SlotGeometry> slotGeometries,
                List<PlacedCrate> placements,
                List<PalletSummary> pallets,
                List<Violation> violations,
                List<string> unassignedCrateIds)
            {
                SlotGeometries = slotGeometries.AsReadOnly();
                Placements = placements.AsReadOnly();
                Pallets = pallets.AsReadOnly();
                Violations = violations.AsReadOnly();
                UnassignedCrateIds = unassignedCrateIds.AsReadOnly();
            }
        }

        public sealed class Evaluation
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public Report Result { get; }

            internal Evaluation(CargoFit.Verdict fit, Outcome status, Report result = null)
            {
                Fit = fit;
                Status = status;
                Result = result;
            }
        }

        private sealed class PalletAccumulator
        {
            public readonly Pallet Pallet;
            public long SlotsTareMassG;
            public bool SlotsTareOverflow;
            public long CratesMassG;
            public bool CratesMassOverflow;
            public int AssignedCrateCount;

            public PalletAccumulator(Pallet pallet)
            {
                Pallet = pallet;
            }
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static bool TryAddNonNegative(long a, long b, out long sum)
        {
            if (b > long.MaxValue - a)
            {
                sum = 0L;
                return false;
            }

            sum = a + b;
            return true;
        }

        private static bool TryComputeInnerDimensions(Slot slot, out long innerL, out long innerW, out long innerH)
        {
            innerL = 0L;
            innerW = 0L;
            innerH = 0L;

            if (slot.OuterLengthMm <= 0L || slot.OuterWidthMm <= 0L || slot.OuterHeightMm <= 0L ||
                slot.WallThicknessMm < 0L || slot.BottomThicknessMm < 0L || slot.TopThicknessMm < 0L ||
                slot.TareMassG < 0L)
                return false;

            if (slot.WallThicknessMm > slot.OuterLengthMm / 2L ||
                slot.WallThicknessMm > slot.OuterWidthMm / 2L)
                return false;

            long doubleWall = slot.WallThicknessMm * 2L;
            innerL = slot.OuterLengthMm - doubleWall;
            innerW = slot.OuterWidthMm - doubleWall;
            if (innerL <= 0L || innerW <= 0L)
                return false;

            if (!TryAddNonNegative(slot.BottomThicknessMm, slot.TopThicknessMm, out long verticalWalls))
                return false;

            innerH = slot.OuterHeightMm - verticalWalls;
            return innerH > 0L;
        }

        private static void AddDimensionViolations(
            List<Violation> violations,
            int eventIndex,
            SlotGeometry slot,
            ToolCrate crate,
            long crateLengthMm,
            long crateWidthMm,
            string orientationLabel)
        {
            if (crateLengthMm > slot.InnerLengthMm)
            {
                long excess = crateLengthMm - slot.InnerLengthMm;
                violations.Add(new Violation(
                    ViolationKind.LengthExceeded,
                    slot.PalletId,
                    slot.SlotId,
                    crate.Id,
                    eventIndex,
                    crateLengthMm,
                    slot.InnerLengthMm,
                    excess,
                    $"Crate {crate.Id} exceeds inner length of slot {slot.SlotId} on pallet {slot.PalletId} ({orientationLabel}): {crateLengthMm} mm > {slot.InnerLengthMm} mm (+{excess} mm)."));
            }

            if (crateWidthMm > slot.InnerWidthMm)
            {
                long excess = crateWidthMm - slot.InnerWidthMm;
                violations.Add(new Violation(
                    ViolationKind.WidthExceeded,
                    slot.PalletId,
                    slot.SlotId,
                    crate.Id,
                    eventIndex,
                    crateWidthMm,
                    slot.InnerWidthMm,
                    excess,
                    $"Crate {crate.Id} exceeds inner width of slot {slot.SlotId} on pallet {slot.PalletId} ({orientationLabel}): {crateWidthMm} mm > {slot.InnerWidthMm} mm (+{excess} mm)."));
            }

            if (crate.HeightMm > slot.InnerHeightMm)
            {
                long excess = crate.HeightMm - slot.InnerHeightMm;
                violations.Add(new Violation(
                    ViolationKind.HeightExceeded,
                    slot.PalletId,
                    slot.SlotId,
                    crate.Id,
                    eventIndex,
                    crate.HeightMm,
                    slot.InnerHeightMm,
                    excess,
                    $"Crate {crate.Id} exceeds inner height of slot {slot.SlotId} on pallet {slot.PalletId}: {crate.HeightMm} mm > {slot.InnerHeightMm} mm (+{excess} mm)."));
            }
        }

        public static Evaluation Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> pallets,
            IReadOnlyList<Slot> slots,
            IReadOnlyList<ToolCrate> crates,
            IReadOnlyList<Assignment> assignments)
        {
            CargoFit.Verdict fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Evaluation(fit, Outcome.FitBlocked);

            if (pallets == null || slots == null || crates == null || assignments == null)
                return new Evaluation(fit, Outcome.InvalidData);

            var palletMap = new SortedDictionary<string, PalletAccumulator>(StringComparer.Ordinal);
            for (int i = 0; i < pallets.Count; i++)
            {
                Pallet pallet = pallets[i];
                if (!IsValidId(pallet.Id) || palletMap.ContainsKey(pallet.Id) ||
                    pallet.TareMassG < 0L || pallet.MaxGrossMassG <= 0L)
                    return new Evaluation(fit, Outcome.InvalidData);

                palletMap.Add(pallet.Id, new PalletAccumulator(pallet));
            }

            var slotMap = new SortedDictionary<string, SlotGeometry>(StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots[i];
                if (!IsValidId(slot.Id) || slotMap.ContainsKey(slot.Id) ||
                    !IsValidId(slot.PalletId) || !palletMap.TryGetValue(slot.PalletId, out PalletAccumulator acc) ||
                    !TryComputeInnerDimensions(slot, out long innerL, out long innerW, out long innerH))
                    return new Evaluation(fit, Outcome.InvalidData);

                slotMap.Add(slot.Id, new SlotGeometry(slot.Id, slot.PalletId, innerL, innerW, innerH, slot.TareMassG));

                if (!acc.SlotsTareOverflow)
                {
                    if (TryAddNonNegative(acc.SlotsTareMassG, slot.TareMassG, out long newSlotsTare))
                        acc.SlotsTareMassG = newSlotsTare;
                    else
                        acc.SlotsTareOverflow = true;
                }
            }

            var crateMap = new SortedDictionary<string, ToolCrate>(StringComparer.Ordinal);
            for (int i = 0; i < crates.Count; i++)
            {
                ToolCrate crate = crates[i];
                if (!IsValidId(crate.Id) || crateMap.ContainsKey(crate.Id) ||
                    crate.LengthMm <= 0L || crate.WidthMm <= 0L || crate.HeightMm <= 0L || crate.MassG < 0L)
                    return new Evaluation(fit, Outcome.InvalidData);

                crateMap.Add(crate.Id, crate);
            }

            // Walidacja spójności wszystkich przydziałów przed budowaniem raportu.
            var assignedCrates = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < assignments.Count; i++)
            {
                Assignment assignment = assignments[i];
                if (!IsValidId(assignment.CrateId) || !IsValidId(assignment.SlotId) ||
                    !crateMap.ContainsKey(assignment.CrateId) || !slotMap.ContainsKey(assignment.SlotId) ||
                    !assignedCrates.Add(assignment.CrateId))
                    return new Evaluation(fit, Outcome.InvalidData);
            }

            var violations = new List<Violation>();
            var placements = new List<PlacedCrate>(assignments.Count);
            var occupiedSlotOwner = new Dictionary<string, string>(StringComparer.Ordinal);

            // Zachowujemy kolejność zdarzeń z listy assignments.
            for (int i = 0; i < assignments.Count; i++)
            {
                Assignment assignment = assignments[i];
                ToolCrate crate = crateMap[assignment.CrateId];
                SlotGeometry slot = slotMap[assignment.SlotId];
                PalletAccumulator acc = palletMap[slot.PalletId];

                if (occupiedSlotOwner.TryGetValue(slot.SlotId, out string firstCrateId))
                {
                    violations.Add(new Violation(
                        ViolationKind.SlotOccupied,
                        slot.PalletId,
                        slot.SlotId,
                        crate.Id,
                        i,
                        null,
                        1L,
                        null,
                        $"Slot {slot.SlotId} on pallet {slot.PalletId} is already occupied by crate {firstCrateId}; crate {crate.Id} cannot share it."));
                }
                else
                {
                    occupiedSlotOwner.Add(slot.SlotId, crate.Id);
                }

                bool fitsNormal =
                    crate.LengthMm <= slot.InnerLengthMm &&
                    crate.WidthMm <= slot.InnerWidthMm &&
                    crate.HeightMm <= slot.InnerHeightMm;
                bool fitsRotated =
                    crate.AllowRotate90 &&
                    crate.WidthMm <= slot.InnerLengthMm &&
                    crate.LengthMm <= slot.InnerWidthMm &&
                    crate.HeightMm <= slot.InnerHeightMm;

                bool rotated90 = false;
                if (!fitsNormal)
                {
                    if (fitsRotated)
                    {
                        rotated90 = true;
                    }
                    else if (!crate.AllowRotate90)
                    {
                        AddDimensionViolations(violations, i, slot, crate, crate.LengthMm, crate.WidthMm, "normal");
                    }
                    else
                    {
                        decimal excessNormal =
                            (crate.LengthMm > slot.InnerLengthMm ? (decimal)(crate.LengthMm - slot.InnerLengthMm) : 0m) +
                            (crate.WidthMm > slot.InnerWidthMm ? (decimal)(crate.WidthMm - slot.InnerWidthMm) : 0m);
                        decimal excessRotated =
                            (crate.WidthMm > slot.InnerLengthMm ? (decimal)(crate.WidthMm - slot.InnerLengthMm) : 0m) +
                            (crate.LengthMm > slot.InnerWidthMm ? (decimal)(crate.LengthMm - slot.InnerWidthMm) : 0m);

                        if (excessRotated < excessNormal)
                        {
                            rotated90 = true;
                            AddDimensionViolations(violations, i, slot, crate, crate.WidthMm, crate.LengthMm, "rotated90");
                        }
                        else
                        {
                            AddDimensionViolations(violations, i, slot, crate, crate.LengthMm, crate.WidthMm, "normal");
                        }
                    }
                }

                placements.Add(new PlacedCrate(i, crate.Id, slot.SlotId, slot.PalletId, rotated90, crate.MassG));
                acc.AssignedCrateCount++;

                if (!acc.CratesMassOverflow)
                {
                    if (TryAddNonNegative(acc.CratesMassG, crate.MassG, out long newCratesMass))
                        acc.CratesMassG = newCratesMass;
                    else
                        acc.CratesMassOverflow = true;
                }
            }

            // Kontrola masy łącznej palet (tara palety + tary wszystkich przegródek + masa przydzielonych skrzynek)
            // w kolejności PalletId ordinal.
            var palletSummaries = new List<PalletSummary>(palletMap.Count);
            foreach (PalletAccumulator acc in palletMap.Values)
            {
                Pallet pallet = acc.Pallet;
                bool overflow = acc.SlotsTareOverflow || acc.CratesMassOverflow;
                long grossMass = 0L;

                if (!overflow)
                {
                    if (!TryAddNonNegative(pallet.TareMassG, acc.SlotsTareMassG, out long totalTare) ||
                        !TryAddNonNegative(totalTare, acc.CratesMassG, out grossMass))
                    {
                        overflow = true;
                    }
                }

                if (overflow)
                {
                    palletSummaries.Add(new PalletSummary(
                        pallet.Id,
                        pallet.TareMassG,
                        acc.SlotsTareOverflow ? (long?)null : acc.SlotsTareMassG,
                        acc.CratesMassOverflow ? (long?)null : acc.CratesMassG,
                        null,
                        pallet.MaxGrossMassG,
                        null,
                        acc.AssignedCrateCount,
                        true,
                        true));

                    violations.Add(new Violation(
                        ViolationKind.MassOverflow,
                        pallet.Id,
                        null,
                        null,
                        null,
                        null,
                        pallet.MaxGrossMassG,
                        null,
                        $"Gross mass calculation overflowed for pallet {pallet.Id} (limit {pallet.MaxGrossMassG} g)."));
                }
                else
                {
                    bool overweight = grossMass > pallet.MaxGrossMassG;
                    long overweightG = overweight ? grossMass - pallet.MaxGrossMassG : 0L;

                    palletSummaries.Add(new PalletSummary(
                        pallet.Id,
                        pallet.TareMassG,
                        acc.SlotsTareMassG,
                        acc.CratesMassG,
                        grossMass,
                        pallet.MaxGrossMassG,
                        overweightG,
                        acc.AssignedCrateCount,
                        false,
                        overweight));

                    if (overweight)
                    {
                        violations.Add(new Violation(
                            ViolationKind.PalletOverweight,
                            pallet.Id,
                            null,
                            null,
                            null,
                            grossMass,
                            pallet.MaxGrossMassG,
                            overweightG,
                            $"Pallet {pallet.Id} exceeds gross mass limit including tare: {grossMass} g > {pallet.MaxGrossMassG} g (+{overweightG} g)."));
                    }
                }
            }

            var slotGeometries = new List<SlotGeometry>(slotMap.Values);
            var unassignedCrateIds = new List<string>();
            foreach (string crateId in crateMap.Keys)
            {
                if (!assignedCrates.Contains(crateId))
                    unassignedCrateIds.Add(crateId);
            }

            var report = new Report(slotGeometries, placements, palletSummaries, violations, unassignedCrateIds);
            Outcome outcome = violations.Count == 0 ? Outcome.Valid : Outcome.Infeasible;
            return new Evaluation(fit, outcome, report);
        }
    }
}
