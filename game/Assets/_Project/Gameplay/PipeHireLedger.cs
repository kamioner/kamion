using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Read-only estimate for one contract, in simulation minutes and PLN grosze.</summary>
    public static class PipeHireLedger
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long DueMinute;
            public readonly long? ReturnedMinute;

            public Crate(string id, long dueMinute, long? returnedMinute = null)
            {
                Id = id;
                DueMinute = dueMinute;
                ReturnedMinute = returnedMinute;
            }
        }

        public readonly struct Charge
        {
            public readonly string Id;
            public readonly long Periods;
            public readonly long Grosze;

            internal Charge(string id, long periods, long grosze)
            {
                Id = id;
                Periods = periods;
                Grosze = grosze;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Charge> Charges { get; }
            public long TotalGrosze { get; }

            internal Report(List<Charge> charges, long total)
            {
                Charges = charges.AsReadOnly();
                TotalGrosze = total;
            }
        }

        // Invalid contract or crate data throws ArgumentException. A blocked trip has no report.
        public static (CargoFit.Verdict Status, Report Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates, long reportMinute,
            long periodMinutes, long rateGrosze, long capGrosze)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (reportMinute < 0) throw new ArgumentOutOfRangeException(nameof(reportMinute));
            if (periodMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(periodMinutes));
            if (rateGrosze < 0) throw new ArgumentOutOfRangeException(nameof(rateGrosze));
            if (capGrosze < 0) throw new ArgumentOutOfRangeException(nameof(capGrosze));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var charges = new List<Charge>(crates.Count);
            long total = 0;
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id ||
                    !ids.Add(crate.Id))
                    throw new ArgumentException("Expected a unique, trimmed crate ID.", nameof(crates));
                if (crate.DueMinute < 0 || crate.ReturnedMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(crates));

                long end = Math.Min(reportMinute, crate.ReturnedMinute ?? reportMinute);
                long late = end - crate.DueMinute;
                long periods = late <= 0 ? 0 : 1 + (late - 1) / periodMinutes;
                // Compare before multiplying so the uncapped amount need not fit in Int64.
                long fee = periods > 0 && rateGrosze > capGrosze / periods
                    ? capGrosze : periods * rateGrosze;
                total = checked(total + fee);
                charges.Add(new Charge(crate.Id, periods, fee));
            }
            return (fit.Status, new Report(charges, total));
        }
    }
}
