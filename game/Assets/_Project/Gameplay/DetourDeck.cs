using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourDeck
    {
        public readonly struct Rack
        {
            public readonly string Id;
            public readonly string StopId;
            public readonly int LengthMm;

            public Rack(string id, string stopId, int lengthMm)
            {
                Id = id;
                StopId = stopId;
                LengthMm = lengthMm;
            }
        }

        public sealed class Result
        {
            public long RequiredMm { get; }
            public long ShortfallMm { get; }
            public bool Fits => ShortfallMm == 0;
            public IReadOnlyList<Rack> LoadingOrder { get; }

            internal Result(long requiredMm, int deckMm, List<Rack> order)
            {
                RequiredMm = requiredMm;
                ShortfallMm = Math.Max(0L, requiredMm - deckMm);
                LoadingOrder = order.AsReadOnly();
            }
        }

        // Only compatible vehicles are evaluated. Invalid manifests throw;
        // insufficient space returns the shortfall with no loading instructions.
        public static (CargoFit.Verdict Verdict, Result Plan) PlanLoading(
            CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<Rack> racks, int deckMm, int gapMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (racks == null) throw new ArgumentNullException(nameof(racks));
            if (deckMm <= 0) throw new ArgumentOutOfRangeException(nameof(deckMm));
            if (gapMm < 0) throw new ArgumentOutOfRangeException(nameof(gapMm));

            var groups = new Dictionary<string, List<Rack>>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop) || groups.ContainsKey(stop))
                    throw new ArgumentException("Expected unique, nonblank stop IDs.", nameof(stops));
                groups.Add(stop, new List<Rack>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long requiredMm = 0;
            foreach (Rack rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || !ids.Add(rack.Id))
                    throw new ArgumentException("Expected unique, nonblank rack IDs.", nameof(racks));
                if (string.IsNullOrWhiteSpace(rack.StopId) ||
                    !groups.TryGetValue(rack.StopId, out var group))
                    throw new ArgumentException("Unknown rack stop.", nameof(racks));
                if (rack.LengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(racks));

                checked
                {
                    if (ids.Count > 1) requiredMm += gapMm;
                    requiredMm += rack.LengthMm;
                }
                group.Add(rack);
            }

            var order = new List<Rack>();
            if (requiredMm <= deckMm)
                for (int i = stops.Count - 1; i >= 0; i--)
                    order.AddRange(groups[stops[i]]);

            return (verdict, new Result(requiredMm, deckMm, order));
        }
    }
}
