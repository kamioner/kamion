using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class PetanqueLaneSpanFit
    {
        public readonly struct Lane
        {
            public readonly string Id;
            public readonly int LengthMm;

            public Lane(string id, int lengthMm) => (Id, LengthMm) = (id, lengthMm);
        }

        public readonly struct Beam
        {
            public readonly string Id;
            public readonly int MinMm, MaxMm;

            public Beam(string id, int minMm, int maxMm) =>
                (Id, MinMm, MaxMm) = (id, minMm, maxMm);
        }

        public sealed class Result
        {
            public IReadOnlyList<(string LaneId, string BeamId)> Pairs { get; }
            public IReadOnlyList<string> MissingLaneIds { get; }

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                MissingLaneIds = missing.AsReadOnly();
            }
        }

        // Invalid data throws after the cargo check. A shortage is a valid partial result.
        public static (CargoFit.Verdict Status, Result Allocation) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Lane> lanes, IReadOnlyList<Beam> beams)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            if (beams == null) throw new ArgumentNullException(nameof(beams));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lane in lanes)
                if (string.IsNullOrWhiteSpace(lane.Id) || !ids.Add(lane.Id) || lane.LengthMm <= 0)
                    throw new ArgumentException("Expected unique IDs and positive lengths.", nameof(lanes));

            ids.Clear();
            foreach (var beam in beams)
                if (string.IsNullOrWhiteSpace(beam.Id) || !ids.Add(beam.Id) ||
                    beam.MinMm <= 0 || beam.MaxMm < beam.MinMm)
                    throw new ArgumentException("Expected unique IDs and positive closed ranges.", nameof(beams));

            var pending = beams.OrderBy(b => b.MinMm).ToArray();
            var free = new SortedSet<Beam>(Comparer<Beam>.Create((a, b) =>
            {
                int limit = a.MaxMm.CompareTo(b.MaxMm);
                return limit != 0 ? limit : string.CompareOrdinal(a.Id, b.Id);
            }));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var lane in lanes.OrderBy(l => l.LengthMm).ThenBy(l => l.Id, StringComparer.Ordinal))
            {
                while (next < pending.Length && pending[next].MinMm <= lane.LengthMm)
                    free.Add(pending[next++]);

                // Later lanes are at least as long, so expired beams cannot be reused.
                while (free.Count > 0 && free.Min.MaxMm < lane.LengthMm)
                    free.Remove(free.Min);

                if (free.Count == 0)
                    missing.Add(lane.Id);
                else
                {
                    var beam = free.Min;
                    free.Remove(beam);
                    pairs.Add((lane.Id, beam.Id));
                }
            }
            return (status, new Result(pairs, missing));
        }
    }
}
