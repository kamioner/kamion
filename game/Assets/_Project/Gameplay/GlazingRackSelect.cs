using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackSelect
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoMatch, Selected }

        public readonly struct Rack
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;
            public readonly long CapacityG;
            public readonly bool Available;

            public Rack(string id, int widthMm, int heightMm, long capacityG, bool available)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                CapacityG = capacityG;
                Available = available;
            }
        }

        public static (Status Status, (string RackId, long SpareG)? Plan) Select(
            int widthMm, int heightMm, long massG, IReadOnlyList<Rack> racks,
            CargoFit.Feature? declared)
        {
            if (widthMm <= 0 || heightMm <= 0 || massG <= 0 || racks == null)
                return (Status.InvalidInput, null);

            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (verdict == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Rack best = default;
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || rack.Id != rack.Id.Trim() ||
                    !ids.Add(rack.Id) || rack.WidthMm <= 0 || rack.HeightMm <= 0 || rack.CapacityG <= 0)
                    return (Status.InvalidInput, null);

                if (!rack.Available || rack.WidthMm < widthMm || rack.HeightMm < heightMm ||
                    rack.CapacityG < massG) continue;

                // For a fixed mass, ranking by capacity also ranks by spare capacity.
                if (best.Id == null || rack.CapacityG < best.CapacityG ||
                    (rack.CapacityG == best.CapacityG && string.CompareOrdinal(rack.Id, best.Id) < 0))
                    best = rack;
            }

            if (best.Id == null) return (Status.NoMatch, null);
            return (Status.Selected, (best.Id, checked(best.CapacityG - massG)));
        }
    }
}
