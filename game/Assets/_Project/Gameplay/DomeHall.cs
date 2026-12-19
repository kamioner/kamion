using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeHall
    {
        public readonly struct Hall
        {
            public readonly string Id;
            public readonly int WidthMm, LengthMm, HeightMm;
            public readonly bool IsFree;

            public Hall(string id, int widthMm, int lengthMm, int heightMm, bool isFree)
            {
                Id = id;
                WidthMm = widthMm;
                LengthMm = lengthMm;
                HeightMm = heightMm;
                IsFree = isFree;
            }

            public long AreaMm2 => (long)WidthMm * LengthMm;
        }

        [Flags]
        public enum Reason
        {
            None = 0,
            Occupied = 1,
            TooNarrow = 2,
            TooShort = 4,
            LowCeiling = 8
        }

        public sealed class Selection
        {
            // Null means the search completed with no feasible hall.
            public Hall? Winner { get; }
            public IReadOnlyList<(string Id, Reason Reasons)> Rejected { get; }

            internal Selection(Hall? winner, List<(string, Reason)> rejected)
            {
                Winner = winner;
                Rejected = rejected.AsReadOnly();
            }
        }

        // Availability for the requested visit is supplied by the caller.
        public static (CargoFit.Verdict Status, Selection Result) Choose(
            CargoFit.Feature? declared, int diameterMm, int marginMm,
            int requiredHeightMm, IReadOnlyList<Hall> halls)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (halls == null) throw new ArgumentNullException(nameof(halls));
            if (diameterMm <= 0) throw new ArgumentOutOfRangeException(nameof(diameterMm));
            if (marginMm < 0) throw new ArgumentOutOfRangeException(nameof(marginMm));
            if (requiredHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(requiredHeightMm));

            long span = diameterMm + 2L * marginMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new List<(string, Reason)>();
            Hall? winner = null;
            foreach (var hall in halls)
            {
                if (string.IsNullOrWhiteSpace(hall.Id) || hall.Id != hall.Id.Trim() || !ids.Add(hall.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed hall IDs.", nameof(halls));
                if (hall.WidthMm <= 0 || hall.LengthMm <= 0 || hall.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(halls), hall.Id);

                var reasons = hall.IsFree ? Reason.None : Reason.Occupied;
                if (hall.WidthMm < span) reasons |= Reason.TooNarrow;
                if (hall.LengthMm < span) reasons |= Reason.TooShort;
                if (hall.HeightMm < requiredHeightMm) reasons |= Reason.LowCeiling;
                if (reasons != Reason.None)
                {
                    rejected.Add((hall.Id, reasons));
                    continue;
                }

                if (!winner.HasValue || hall.AreaMm2 < winner.Value.AreaMm2 ||
                    (hall.AreaMm2 == winner.Value.AreaMm2 &&
                     string.CompareOrdinal(hall.Id, winner.Value.Id) < 0))
                    winner = hall;
            }

            return (status, new Selection(winner, rejected));
        }
    }
}
