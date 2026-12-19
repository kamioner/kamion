using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9907 · Ochraniacze w gniazdach: sprawdza podany przydział ochraniaczy
    // unihokeja do gniazd jednej palety według grubości (mm), długości (mm),
    // wyłączności gniazda oraz łącznej masy z tarą (g). Zwraca wszystkie naruszenia
    // z identyfikatorami (remisy rozstrzygane po ID ordinal).
    // Wejście nie jest modyfikowane. Limity są domknięte (wartość równa limitowi pasuje).
    public static class FloorballPadSlots
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Valid
        }

        public enum ViolationReason
        {
            SharedSlot,
            ThicknessExceeded,
            LengthExceeded,
            GrossMassExceeded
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
            public readonly int MaxThicknessMm;
            public readonly int MaxLengthMm;

            public Slot(string id, int maxThicknessMm, int maxLengthMm)
            {
                Id = id;
                MaxThicknessMm = maxThicknessMm;
                MaxLengthMm = maxLengthMm;
            }
        }

        public readonly struct Pad
        {
            public readonly string Id;
            public readonly string SlotId;
            public readonly int ThicknessMm;
            public readonly int LengthMm;
            public readonly long MassG;

            public Pad(string id, string slotId, int thicknessMm, int lengthMm, long massG)
            {
                Id = id;
                SlotId = slotId;
                ThicknessMm = thicknessMm;
                LengthMm = lengthMm;
                MassG = massG;
            }
        }

        public readonly struct Violation
        {
            public readonly ViolationReason Reason;
            public readonly string PalletId;
            public readonly string SlotId;
            public readonly string PadId;
            public readonly long Actual;
            public readonly long Limit;

            internal Violation(
                ViolationReason reason,
                string palletId,
                string slotId,
                string padId,
                long actual,
                long limit)
            {
                Reason = reason;
                PalletId = palletId;
                SlotId = slotId;
                PadId = padId;
                Actual = actual;
                Limit = limit;
            }
        }

        public sealed class Report
        {
            public readonly string PalletId;
            public readonly long TareMassG;
            public readonly long NetMassG;
            public readonly long GrossMassG;
            public readonly long MaxGrossMassG;
            public readonly long ExcessMassG;
            public readonly bool IsValid;
            public readonly IReadOnlyList<Violation> Violations;

            internal Report(
                string palletId,
                long tareMassG,
                long netMassG,
                long grossMassG,
                long maxGrossMassG,
                List<Violation> violations)
            {
                PalletId = palletId;
                TareMassG = tareMassG;
                NetMassG = netMassG;
                GrossMassG = grossMassG;
                MaxGrossMassG = maxGrossMassG;
                ExcessMassG = grossMassG > maxGrossMassG ? grossMassG - maxGrossMassG : 0L;
                IsValid = violations.Count == 0;
                Violations = violations.AsReadOnly();
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolekcje, puste/białe/nieprzycięte/duplikatowe ID, nieznane
        // odwołanie do gniazda, wartości spoza zakresu lub przepełnienie sumy mas w long)
        // dają InvalidData bez wyniku.
        // Naruszenia grubości, długości, współdzielenia gniazda lub łącznej masy z tarą
        // dają Infeasible z kompletnym raportem i wszystkimi naruszeniami.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            Pallet pallet,
            IReadOnlyList<Slot> slots,
            IReadOnlyList<Pad> pads)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (slots == null || pads == null)
                return (fit.Status, Outcome.InvalidData, null);

            if (!IsValidId(pallet.Id) || pallet.TareMassG < 0L || pallet.MaxGrossMassG <= 0L)
                return (fit.Status, Outcome.InvalidData, null);

            var slotLimits = new Dictionary<string, Slot>(slots.Count, StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (!IsValidId(slot.Id) ||
                    slot.MaxThicknessMm <= 0 ||
                    slot.MaxLengthMm <= 0 ||
                    slotLimits.ContainsKey(slot.Id))
                    return (fit.Status, Outcome.InvalidData, null);

                slotLimits.Add(slot.Id, slot);
            }

            var padIds = new HashSet<string>(StringComparer.Ordinal);
            var slotOccupancy = new Dictionary<string, int>(slots.Count, StringComparer.Ordinal);
            long netMassG = 0L;

            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (!IsValidId(pad.Id) ||
                    !padIds.Add(pad.Id) ||
                    !IsValidId(pad.SlotId) ||
                    !slotLimits.ContainsKey(pad.SlotId) ||
                    pad.ThicknessMm <= 0 ||
                    pad.LengthMm <= 0 ||
                    pad.MassG <= 0L)
                    return (fit.Status, Outcome.InvalidData, null);

                if (pad.MassG > long.MaxValue - netMassG)
                    return (fit.Status, Outcome.InvalidData, null);

                netMassG += pad.MassG;

                if (slotOccupancy.TryGetValue(pad.SlotId, out int count))
                    slotOccupancy[pad.SlotId] = count + 1;
                else
                    slotOccupancy.Add(pad.SlotId, 1);
            }

            if (pallet.TareMassG > long.MaxValue - netMassG)
                return (fit.Status, Outcome.InvalidData, null);

            long grossMassG = pallet.TareMassG + netMassG;

            var violations = new List<Violation>();
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                var slot = slotLimits[pad.SlotId];
                int occupancy = slotOccupancy[pad.SlotId];

                if (occupancy > 1)
                {
                    violations.Add(new Violation(
                        ViolationReason.SharedSlot,
                        pallet.Id,
                        pad.SlotId,
                        pad.Id,
                        occupancy,
                        1L));
                }

                if (pad.ThicknessMm > slot.MaxThicknessMm)
                {
                    violations.Add(new Violation(
                        ViolationReason.ThicknessExceeded,
                        pallet.Id,
                        pad.SlotId,
                        pad.Id,
                        pad.ThicknessMm,
                        slot.MaxThicknessMm));
                }

                if (pad.LengthMm > slot.MaxLengthMm)
                {
                    violations.Add(new Violation(
                        ViolationReason.LengthExceeded,
                        pallet.Id,
                        pad.SlotId,
                        pad.Id,
                        pad.LengthMm,
                        slot.MaxLengthMm));
                }
            }

            violations.Sort((a, b) =>
            {
                int padCmp = string.CompareOrdinal(a.PadId, b.PadId);
                if (padCmp != 0)
                    return padCmp;

                int slotCmp = string.CompareOrdinal(a.SlotId, b.SlotId);
                if (slotCmp != 0)
                    return slotCmp;

                return a.Reason.CompareTo(b.Reason);
            });

            if (grossMassG > pallet.MaxGrossMassG)
            {
                violations.Add(new Violation(
                    ViolationReason.GrossMassExceeded,
                    pallet.Id,
                    null,
                    null,
                    grossMassG,
                    pallet.MaxGrossMassG));
            }

            var status = violations.Count == 0 ? Outcome.Valid : Outcome.Infeasible;
            return (fit.Status, status, new Report(
                pallet.Id,
                pallet.TareMassG,
                netMassG,
                grossMassG,
                pallet.MaxGrossMassG,
                violations));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
