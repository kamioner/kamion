using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourRacks
    {
        public readonly struct Rack
        {
            public readonly string Id;
            public readonly int Slots;
            public readonly long TareG, MaxGrossG;

            public Rack(string id, int slots, long tareG, long maxGrossG)
            {
                Id = id;
                Slots = slots;
                TareG = tareG;
                MaxGrossG = maxGrossG;
            }
        }

        public readonly struct Load
        {
            public readonly string RackId;
            public readonly int Panels;
            public readonly long NetG, GrossG;

            internal Load(Rack rack, int panels, long panelG)
            {
                RackId = rack.Id;
                Panels = panels;
                NetG = checked(panels * panelG);
                GrossG = checked(rack.TareG + NetG);
            }
        }

        public enum Outcome { InvalidData, Infeasible, Packed }

        // A blocked course has no outcome. Only a complete plan has loads.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Load> Loads) Pack(
            CargoFit.Feature? declared, int panels, long panelG, IReadOnlyList<Rack> racks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (panels < 0 || panelG <= 0 || racks == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || !ids.Add(rack.Id) ||
                    rack.Slots <= 0 || rack.TareG < 0 || rack.MaxGrossG <= 0 ||
                    rack.TareG > rack.MaxGrossG)
                    return (fit, Outcome.InvalidData, null);
            }

            // Preserve loading order. Divide before multiplying to bound both masses.
            var loads = new List<Load>();
            foreach (var rack in racks)
            {
                if (panels == 0) break;
                long byMass = (rack.MaxGrossG - rack.TareG) / panelG;
                int count = (int)Math.Min(byMass, Math.Min(panels, rack.Slots));
                if (count == 0) continue;
                loads.Add(new Load(rack, count, panelG));
                panels -= count;
            }

            if (panels > 0) return (fit, Outcome.Infeasible, null);
            return (fit, Outcome.Packed, loads.AsReadOnly());
        }
    }
}
