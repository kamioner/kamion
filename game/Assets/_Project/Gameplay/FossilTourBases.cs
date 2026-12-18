using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourBases
    {
        public readonly struct Specimen
        {
            public readonly string Id;
            public readonly long MassG, MountG;

            public Specimen(string id, long massG, long mountG)
            {
                Id = id;
                MassG = massG;
                MountG = mountG;
            }
        }

        public readonly struct Support
        {
            public readonly string Id;
            public readonly long LimitG;

            public Support(string id, long limitG)
            {
                Id = id;
                LimitG = limitG;
            }
        }

        public readonly struct Base
        {
            public readonly string Id;
            public readonly IReadOnlyList<Specimen> Specimens;
            public readonly IReadOnlyList<Support> Supports;

            public Base(string id, IReadOnlyList<Specimen> specimens, IReadOnlyList<Support> supports)
            {
                Id = id;
                Specimens = specimens;
                Supports = supports;
            }
        }

        public readonly struct Load
        {
            public readonly string BaseId;
            // Each support carries exactly TotalG / SupportCount grams.
            public readonly long TotalG;
            public readonly int SupportCount;
            public readonly IReadOnlyList<string> OverloadedIds;

            internal Load(string baseId, long totalG, int supportCount, List<string> overloaded)
            {
                BaseId = baseId;
                TotalG = totalG;
                SupportCount = supportCount;
                OverloadedIds = overloaded.AsReadOnly();
            }
        }

        public enum Outcome { InvalidData, Overloaded, Feasible }

        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Load> Loads) Check(
            CargoFit.Feature? declared, IReadOnlyList<Base> bases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (bases == null || bases.Count == 0)
                return (fit.Status, Outcome.InvalidData, null);

            var baseIds = new HashSet<string>(StringComparer.Ordinal);
            var specimenIds = new HashSet<string>(StringComparer.Ordinal);
            var loads = new List<Load>();
            var status = Outcome.Feasible;
            foreach (var stand in bases)
            {
                if (string.IsNullOrWhiteSpace(stand.Id) || !baseIds.Add(stand.Id) ||
                    stand.Specimens == null || stand.Supports == null || stand.Supports.Count == 0)
                    return (fit.Status, Outcome.InvalidData, null);

                long total = 0;
                foreach (var item in stand.Specimens)
                {
                    if (string.IsNullOrWhiteSpace(item.Id) || !specimenIds.Add(item.Id) ||
                        item.MassG <= 0 || item.MountG < 0 ||
                        item.MassG > long.MaxValue - total ||
                        item.MountG > long.MaxValue - total - item.MassG)
                        return (fit.Status, Outcome.InvalidData, null);

                    total += item.MassG + item.MountG;
                }

                int count = stand.Supports.Count;
                long whole = Math.DivRem(total, count, out long remainder);
                var supportIds = new HashSet<string>(StringComparer.Ordinal);
                var overloaded = new List<string>();
                foreach (var point in stand.Supports)
                {
                    if (string.IsNullOrWhiteSpace(point.Id) || !supportIds.Add(point.Id) || point.LimitG < 0)
                        return (fit.Status, Outcome.InvalidData, null);

                    if (whole > point.LimitG || (whole == point.LimitG && remainder != 0))
                        overloaded.Add(point.Id);
                }

                if (overloaded.Count > 0) status = Outcome.Overloaded;
                loads.Add(new Load(stand.Id, total, count, overloaded));
            }
            return (fit.Status, status, loads.AsReadOnly());
        }
    }
}
