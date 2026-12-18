using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraHire
    {
        // BaseGrosze covers the whole batch for IncludedMinutes from StartMinute.
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly int Pieces;
            public readonly long StartMinute, IncludedMinutes, UnitMinutes;
            public readonly long BaseGrosze, PerPiecePerUnitGrosze;
            public readonly long EarlyMinute, LateMinute;

            public Batch(string id, int pieces, long startMinute, long includedMinutes,
                long unitMinutes, long baseGrosze, long perPiecePerUnitGrosze,
                long earlyMinute, long lateMinute)
            {
                Id = id;
                Pieces = pieces;
                StartMinute = startMinute;
                IncludedMinutes = includedMinutes;
                UnitMinutes = unitMinutes;
                BaseGrosze = baseGrosze;
                PerPiecePerUnitGrosze = perPiecePerUnitGrosze;
                EarlyMinute = earlyMinute;
                LateMinute = lateMinute;
            }
        }

        public readonly struct Charge
        {
            public readonly long Units, TotalGrosze;

            internal Charge(Batch batch, long minute)
            {
                long extra = minute - batch.StartMinute - batch.IncludedMinutes;
                Units = extra <= 0 ? 0 : 1 + (extra - 1) / batch.UnitMinutes;
                TotalGrosze = checked(batch.BaseGrosze +
                    Units * batch.PerPiecePerUnitGrosze * batch.Pieces);
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string Id, Charge Early, Charge Late)> Lines { get; }
            public long EarlyHireGrosze { get; }
            public long LateHireGrosze { get; }
            public long ExtraTripGrosze { get; }
            public long NetSavingGrosze => LateHireGrosze - EarlyHireGrosze - ExtraTripGrosze;

            internal Plan(List<(string Id, Charge Early, Charge Late)> lines, long trip)
            {
                Lines = lines.AsReadOnly();
                ExtraTripGrosze = trip;
                foreach (var line in lines)
                {
                    EarlyHireGrosze = checked(EarlyHireGrosze + line.Early.TotalGrosze);
                    LateHireGrosze = checked(LateHireGrosze + line.Late.TotalGrosze);
                }
            }
        }

        public static (CargoFit.Verdict Status, Plan Plan) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, long extraTripGrosze)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (batches.Count == 0) throw new ArgumentException("No batches.", nameof(batches));
            if (extraTripGrosze < 0) throw new ArgumentOutOfRangeException(nameof(extraTripGrosze));

            var lines = new List<(string Id, Charge Early, Charge Late)>(batches.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id))
                    throw new ArgumentException("Missing or duplicate batch ID.", nameof(batches));
                if (batch.Pieces <= 0 || batch.StartMinute < 0 || batch.IncludedMinutes < 0 ||
                    batch.UnitMinutes <= 0 || batch.BaseGrosze < 0 || batch.PerPiecePerUnitGrosze < 0 ||
                    batch.EarlyMinute < batch.StartMinute || batch.LateMinute < batch.EarlyMinute)
                    throw new ArgumentOutOfRangeException(nameof(batches), batch.Id);

                lines.Add((batch.Id, new Charge(batch, batch.EarlyMinute),
                    new Charge(batch, batch.LateMinute)));
            }
            lines.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            return (status, new Plan(lines, extraTripGrosze));
        }
    }
}
