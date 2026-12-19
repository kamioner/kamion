using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressHireRefund
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long DepositGrosz;
            public readonly bool Returned;
            public readonly long DamageGrosz;

            public Crate(string id, long depositGrosz, bool returned, long damageGrosz)
            {
                Id = id;
                DepositGrosz = depositGrosz;
                Returned = returned;
                DamageGrosz = damageGrosz;
            }
        }

        public readonly struct Line
        {
            public readonly string Id;
            public readonly long RefundGrosz;
            public readonly long DeductionGrosz;

            internal Line(Crate crate)
            {
                Id = crate.Id;
                DeductionGrosz = crate.Returned
                    ? Math.Min(crate.DamageGrosz, crate.DepositGrosz)
                    : crate.DepositGrosz;
                RefundGrosz = crate.DepositGrosz - DeductionGrosz;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Line> Lines { get; }
            public long RefundGrosz { get; }
            public long DeductionGrosz { get; }

            internal Plan(List<Line> lines, long refund, long deduction)
            {
                Lines = lines.AsReadOnly();
                RefundGrosz = refund;
                DeductionGrosz = deduction;
            }
        }

        public static (CargoFit.Verdict Status, Plan Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (crates == null) throw new ArgumentNullException(nameof(crates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var lines = new List<Line>(crates.Count);
            long refund = 0, deduction = 0;
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id))
                    throw new ArgumentException("Expected unique nonblank crate IDs.", nameof(crates));
                if (crate.DepositGrosz < 0 || crate.DamageGrosz < 0)
                    throw new ArgumentOutOfRangeException(nameof(crates), "Amounts must be nonnegative.");

                var line = new Line(crate);
                checked
                {
                    refund += line.RefundGrosz;
                    deduction += line.DeductionGrosz;
                }
                lines.Add(line);
            }

            lines.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit.Status, new Plan(lines, refund, deduction));
        }
    }
}
