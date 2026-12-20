using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10107 · Tablice taktyczne w gniazdach: sprawdza podany przydział tablic
    // do gniazd skrzyni paletowej według szerokości (mm), wysokości (mm),
    // wyłączności gniazda oraz łącznej masy z tarą skrzyni (g). Zwraca wszystkie
    // naruszenia z identyfikatorami (remisy rozstrzygane po ID ordinal).
    // Wejście nie jest modyfikowane. Limity są domknięte (wartość równa limitowi pasuje).
    public static class HandballBoardSlots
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
            WidthExceeded,
            HeightExceeded,
            GrossMassExceeded
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long TareMassG;
            public readonly long MaxGrossMassG;

            public Crate(string id, long tareMassG, long maxGrossMassG)
            {
                Id = id;
                TareMassG = tareMassG;
                MaxGrossMassG = maxGrossMassG;
            }
        }

        public readonly struct Slot
        {
            public readonly string Id;
            public readonly int MaxWidthMm;
            public readonly int MaxHeightMm;

            public Slot(string id, int maxWidthMm, int maxHeightMm)
            {
                Id = id;
                MaxWidthMm = maxWidthMm;
                MaxHeightMm = maxHeightMm;
            }
        }

        public readonly struct Board
        {
            public readonly string Id;
            public readonly string SlotId;
            public readonly int WidthMm;
            public readonly int HeightMm;
            public readonly long MassG;

            public Board(string id, string slotId, int widthMm, int heightMm, long massG)
            {
                Id = id;
                SlotId = slotId;
                WidthMm = widthMm;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        public readonly struct Violation
        {
            public readonly ViolationReason Reason;
            public readonly string CrateId;
            public readonly string SlotId;
            public readonly string BoardId;
            public readonly long Actual;
            public readonly long Limit;

            internal Violation(
                ViolationReason reason,
                string crateId,
                string slotId,
                string boardId,
                long actual,
                long limit)
            {
                Reason = reason;
                CrateId = crateId;
                SlotId = slotId;
                BoardId = boardId;
                Actual = actual;
                Limit = limit;
            }
        }

        public sealed class Report
        {
            public readonly string CrateId;
            public readonly long TareMassG;
            public readonly long NetMassG;
            public readonly long GrossMassG;
            public readonly long MaxGrossMassG;
            public readonly long ExcessMassG;
            public readonly bool IsValid;
            public readonly IReadOnlyList<Violation> Violations;

            internal Report(
                string crateId,
                long tareMassG,
                long netMassG,
                long grossMassG,
                long maxGrossMassG,
                List<Violation> violations)
            {
                CrateId = crateId;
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
        // Naruszenia szerokości, wysokości, współdzielenia gniazda lub łącznej masy z tarą
        // dają Infeasible z kompletnym raportem i wszystkimi naruszeniami.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            Crate crate,
            IReadOnlyList<Slot> slots,
            IReadOnlyList<Board> boards)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (slots == null || boards == null)
                return (fit.Status, Outcome.InvalidData, null);

            if (!IsValidId(crate.Id) || crate.TareMassG < 0L || crate.MaxGrossMassG <= 0L)
                return (fit.Status, Outcome.InvalidData, null);

            var slotLimits = new Dictionary<string, Slot>(slots.Count, StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (!IsValidId(slot.Id) ||
                    slot.MaxWidthMm <= 0 ||
                    slot.MaxHeightMm <= 0 ||
                    slotLimits.ContainsKey(slot.Id))
                    return (fit.Status, Outcome.InvalidData, null);

                slotLimits.Add(slot.Id, slot);
            }

            var boardIds = new HashSet<string>(StringComparer.Ordinal);
            var slotOccupancy = new Dictionary<string, int>(slots.Count, StringComparer.Ordinal);
            long netMassG = 0L;

            for (int i = 0; i < boards.Count; i++)
            {
                var board = boards[i];
                if (!IsValidId(board.Id) ||
                    !boardIds.Add(board.Id) ||
                    !IsValidId(board.SlotId) ||
                    !slotLimits.ContainsKey(board.SlotId) ||
                    board.WidthMm <= 0 ||
                    board.HeightMm <= 0 ||
                    board.MassG <= 0L)
                    return (fit.Status, Outcome.InvalidData, null);

                if (board.MassG > long.MaxValue - netMassG)
                    return (fit.Status, Outcome.InvalidData, null);

                netMassG += board.MassG;

                if (slotOccupancy.TryGetValue(board.SlotId, out int count))
                    slotOccupancy[board.SlotId] = count + 1;
                else
                    slotOccupancy.Add(board.SlotId, 1);
            }

            if (crate.TareMassG > long.MaxValue - netMassG)
                return (fit.Status, Outcome.InvalidData, null);

            long grossMassG = crate.TareMassG + netMassG;

            var violations = new List<Violation>();
            for (int i = 0; i < boards.Count; i++)
            {
                var board = boards[i];
                var slot = slotLimits[board.SlotId];
                int occupancy = slotOccupancy[board.SlotId];

                if (occupancy > 1)
                {
                    violations.Add(new Violation(
                        ViolationReason.SharedSlot,
                        crate.Id,
                        board.SlotId,
                        board.Id,
                        occupancy,
                        1L));
                }

                if (board.WidthMm > slot.MaxWidthMm)
                {
                    violations.Add(new Violation(
                        ViolationReason.WidthExceeded,
                        crate.Id,
                        board.SlotId,
                        board.Id,
                        board.WidthMm,
                        slot.MaxWidthMm));
                }

                if (board.HeightMm > slot.MaxHeightMm)
                {
                    violations.Add(new Violation(
                        ViolationReason.HeightExceeded,
                        crate.Id,
                        board.SlotId,
                        board.Id,
                        board.HeightMm,
                        slot.MaxHeightMm));
                }
            }

            violations.Sort((a, b) =>
            {
                int boardCmp = string.CompareOrdinal(a.BoardId, b.BoardId);
                if (boardCmp != 0)
                    return boardCmp;

                int slotCmp = string.CompareOrdinal(a.SlotId, b.SlotId);
                if (slotCmp != 0)
                    return slotCmp;

                return a.Reason.CompareTo(b.Reason);
            });

            if (grossMassG > crate.MaxGrossMassG)
            {
                violations.Add(new Violation(
                    ViolationReason.GrossMassExceeded,
                    crate.Id,
                    null,
                    null,
                    grossMassG,
                    crate.MaxGrossMassG));
            }

            var status = violations.Count == 0 ? Outcome.Valid : Outcome.Infeasible;
            return (fit.Status, status, new Report(
                crate.Id,
                crate.TareMassG,
                netMassG,
                grossMassG,
                crate.MaxGrossMassG,
                violations));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
