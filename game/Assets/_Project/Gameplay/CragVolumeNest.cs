using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragVolumeNest
    {
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Planned }

        public readonly struct Volume
        {
            public readonly string Id, Family;
            public readonly int DiameterMm, HeightMm, ProtrusionMm;

            public Volume(string id, string family, int diameterMm, int heightMm, int protrusionMm)
            {
                Id = id;
                Family = family;
                DiameterMm = diameterMm;
                HeightMm = heightMm;
                ProtrusionMm = protrusionMm;
            }
        }

        public sealed class Stack
        {
            public IReadOnlyList<string> Ids { get; }
            public int HeightMm { get; }

            internal Stack(List<string> ids, int heightMm)
            {
                Ids = ids.AsReadOnly();
                HeightMm = heightMm;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Stack> Stacks;

            internal Result(CargoFit.Verdict verdict, Outcome status, List<Stack> stacks = null)
            {
                Verdict = verdict;
                Status = status;
                Stacks = stacks?.AsReadOnly();
            }
        }

        // Clearance is the minimum difference between consecutive diameters.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Volume> volumes,
            int clearanceMm, int heightLimitMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.CargoBlocked);

            if (volumes == null || clearanceMm < 0 || heightLimitMm <= 0)
                return new Result(verdict, Outcome.InvalidData);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            bool tooTall = false;
            foreach (var item in volumes)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !seen.Add(item.Id) ||
                    string.IsNullOrWhiteSpace(item.Family) || item.DiameterMm <= 0 ||
                    item.HeightMm <= 0 || item.ProtrusionMm < 0 || item.ProtrusionMm > item.HeightMm)
                    return new Result(verdict, Outcome.InvalidData);
                tooTall |= item.HeightMm > heightLimitMm;
            }
            if (tooTall)
                return new Result(verdict, Outcome.Infeasible);

            var stacks = new List<Stack>();
            List<string> ids = null;
            Volume previous = default;
            int height = 0;
            foreach (var item in volumes)
            {
                if (ids != null && string.Equals(previous.Family, item.Family, StringComparison.Ordinal) &&
                    previous.DiameterMm - item.DiameterMm >= clearanceMm &&
                    item.ProtrusionMm <= heightLimitMm - height)
                {
                    height += item.ProtrusionMm;
                }
                else
                {
                    if (ids != null) stacks.Add(new Stack(ids, height));
                    ids = new List<string>();
                    height = item.HeightMm;
                }
                ids.Add(item.Id);
                previous = item;
            }
            if (ids != null) stacks.Add(new Stack(ids, height));
            return new Result(verdict, Outcome.Planned, stacks);
        }
    }
}
