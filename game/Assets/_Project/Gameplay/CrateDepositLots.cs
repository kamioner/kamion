using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateDepositLots
    {
        public readonly struct Lot
        {
            public readonly string Id, CompanyId, TypeId;
            public readonly long IssuedAtSeconds, OpenUnits, UnitGrosze;

            public Lot(string id, string companyId, string typeId, long issuedAtSeconds,
                long openUnits, long unitGrosze)
            {
                Id = id;
                CompanyId = companyId;
                TypeId = typeId;
                IssuedAtSeconds = issuedAtSeconds;
                OpenUnits = openUnits;
                UnitGrosze = unitGrosze;
            }
        }

        public readonly struct Line
        {
            public readonly Lot Source;
            public readonly long Applied, Remaining, Grosze;

            internal Line(Lot source, long applied)
            {
                Source = source;
                Applied = applied;
                Remaining = source.OpenUnits - applied;
                Grosze = checked(applied * source.UnitGrosze);
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyList<Line> Lines { get; }
            public long TotalGrosze { get; }
            public long Uncovered { get; }

            internal Result(CargoFit.Verdict status, IReadOnlyList<Line> lines,
                long totalGrosze, long uncovered)
            {
                Status = status;
                Lines = lines;
                TotalGrosze = totalGrosze;
                Uncovered = uncovered;
            }
        }

        // One accepted batch. Include every matching lot already issued at return time,
        // even untouched balances. Numeric results are meaningful only for Compatible.
        public static Result Calculate(CargoFit.Feature? declared, string companyId, string typeId,
            long returnedAtSeconds, long acceptedUnits, IReadOnlyList<Lot> lots)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, Array.Empty<Line>(), 0, 0);

            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (returnedAtSeconds < 0) throw new ArgumentOutOfRangeException(nameof(returnedAtSeconds));
            if (acceptedUnits < 0) throw new ArgumentOutOfRangeException(nameof(acceptedUnits));
            if (string.IsNullOrWhiteSpace(companyId) || string.IsNullOrWhiteSpace(typeId))
                throw new ArgumentException("Company and crate type are required.");

            var ordinal = StringComparer.Ordinal;
            var ids = new HashSet<string>(ordinal);
            var eligible = new List<Lot>();
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.CompanyId) || string.IsNullOrWhiteSpace(lot.TypeId)
                    || string.IsNullOrWhiteSpace(lot.Id) || lot.IssuedAtSeconds < 0
                    || lot.OpenUnits <= 0 || lot.UnitGrosze < 0)
                    throw new ArgumentException("Invalid open lot.", nameof(lots));

                if (!ordinal.Equals(companyId, lot.CompanyId) || !ordinal.Equals(typeId, lot.TypeId)
                    || lot.IssuedAtSeconds > returnedAtSeconds) continue;
                if (!ids.Add(lot.Id)) throw new ArgumentException("Duplicate lot ID.", nameof(lots));
                eligible.Add(lot);
            }

            eligible.Sort((left, right) =>
            {
                int time = left.IssuedAtSeconds.CompareTo(right.IssuedAtSeconds);
                return time != 0 ? time : ordinal.Compare(left.Id, right.Id);
            });

            long total = 0, uncovered = acceptedUnits;
            var lines = new List<Line>(eligible.Count);
            foreach (var lot in eligible)
            {
                var line = new Line(lot, Math.Min(uncovered, lot.OpenUnits));
                total = checked(total + line.Grosze);
                uncovered -= line.Applied;
                lines.Add(line);
            }
            return new Result(status, lines.AsReadOnly(), total, uncovered);
        }
    }
}
