using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomStack
    {
        public readonly struct Package
        {
            public readonly string Id;
            public readonly long MassGrams;
            public readonly long LimitGrams;

            public Package(string id, long massGrams, long limitGrams)
            {
                Id = id;
                MassGrams = massGrams;
                LimitGrams = limitGrams;
            }
        }

        public sealed class Report
        {
            public long TotalGrams { get; }
            public IReadOnlyList<(string Id, long LoadGrams, long ExcessGrams)> Overloads { get; }
            public bool Feasible => Overloads.Count == 0;

            internal Report(long totalGrams, List<(string, long, long)> overloads)
            {
                TotalGrams = totalGrams;
                Overloads = overloads.AsReadOnly();
            }
        }

        // Missing report means CargoFit blocked the operation. Invalid input throws.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, long palletGrams, IReadOnlyList<Package> topToBottom)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (palletGrams < 0) throw new ArgumentOutOfRangeException(nameof(palletGrams));
            if (topToBottom == null) throw new ArgumentNullException(nameof(topToBottom));
            if (topToBottom.Count == 0)
                throw new ArgumentException("Empty stack.", nameof(topToBottom));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var overloads = new List<(string, long, long)>();
            long above = 0;
            foreach (var package in topToBottom)
            {
                if (string.IsNullOrWhiteSpace(package.Id) || package.Id != package.Id.Trim() ||
                    !ids.Add(package.Id))
                    throw new ArgumentException("Invalid or duplicate package ID.", nameof(topToBottom));
                if (package.MassGrams <= 0 || package.LimitGrams < 0)
                    throw new ArgumentOutOfRangeException(nameof(topToBottom));

                if (above > package.LimitGrams)
                    overloads.Add((package.Id, above, above - package.LimitGrams));
                above = checked(above + package.MassGrams);
            }

            return (fit.Status, new Report(checked(above + palletGrams), overloads));
        }
    }
}
