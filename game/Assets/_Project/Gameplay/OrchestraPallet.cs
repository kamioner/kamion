using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraPallet
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Planned }

        public readonly struct Case
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly long MassG;

            public Case(string id, long lengthMm, long massG)
            {
                Id = id;
                LengthMm = lengthMm;
                MassG = massG;
            }
        }

        public readonly struct Group
        {
            public readonly IReadOnlyList<string> CaseIds;
            public readonly long SpareMm;
            public readonly long SpareG;

            internal Group(List<string> ids, long spareMm, long spareG)
            {
                CaseIds = ids.AsReadOnly();
                SpareMm = spareMm;
                SpareG = spareG;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Group> Groups) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Case> cases,
            long lengthMm, long maxGrossG, long tareG, long gapMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (cases == null || lengthMm <= 0 || maxGrossG <= 0 || tareG < 0 || gapMm < 0)
                return (fit, Outcome.InvalidData, null);

            // Validate the entire manifest before reporting an impossible load.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in cases)
                if (string.IsNullOrWhiteSpace(item.Id) || !seen.Add(item.Id) ||
                    item.LengthMm <= 0 || item.MassG <= 0)
                    return (fit, Outcome.InvalidData, null);

            long payloadG = maxGrossG - tareG;
            long spareG = payloadG;
            long spareMm = lengthMm;
            var groups = new List<Group>();
            var ids = new List<string>();
            foreach (var item in cases)
            {
                if (item.LengthMm > lengthMm || item.MassG > payloadG)
                    return (fit, Outcome.Infeasible, null);

                // Compare against remaining space without summing potentially huge values.
                if (ids.Count > 0)
                {
                    if (item.MassG > spareG || item.LengthMm > spareMm - gapMm)
                    {
                        groups.Add(new Group(ids, spareMm, spareG));
                        ids = new List<string>();
                        spareMm = lengthMm;
                        spareG = payloadG;
                    }
                    else
                        spareMm -= gapMm;
                }

                ids.Add(item.Id);
                spareMm -= item.LengthMm;
                spareG -= item.MassG;
            }

            if (ids.Count > 0)
                groups.Add(new Group(ids, spareMm, spareG));
            return (fit, Outcome.Planned, groups.AsReadOnly());
        }
    }
}
