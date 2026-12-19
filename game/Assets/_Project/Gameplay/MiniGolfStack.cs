using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfStack
    {
        public readonly struct Plate
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly long LimitG;

            public Plate(string id, long massG, long limitG)
            {
                Id = id;
                MassG = massG;
                LimitG = limitG;
            }
        }

        public readonly struct Load
        {
            public readonly string Id;
            public readonly long AboveG;
            public readonly long LimitG;
            public bool Exceeded => AboveG > LimitG;

            internal Load(Plate plate, long aboveG)
            {
                Id = plate.Id;
                AboveG = aboveG;
                LimitG = plate.LimitG;
            }
        }

        public enum Outcome { InvalidData, WithinLimits, Overloaded }

        // Spacer i lies between plates i and i+1. Both plates and results start at the bottom.
        public static (CargoFit.Verdict Verdict, Outcome? Status, IReadOnlyList<Load> Loads) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Plate> plates, IReadOnlyList<long> spacersG)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (plates == null || plates.Count == 0 || spacersG == null || spacersG.Count != plates.Count - 1)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var loads = new Load[plates.Count];
            var status = Outcome.WithinLimits;
            long above = 0;
            for (int i = loads.Length - 1; i >= 0; i--)
            {
                Plate plate = plates[i];
                if (string.IsNullOrWhiteSpace(plate.Id) || plate.Id.Trim() != plate.Id ||
                    !ids.Add(plate.Id) || plate.MassG <= 0 || plate.LimitG < 0)
                    return (verdict, Outcome.InvalidData, null);

                loads[i] = new Load(plate, above);
                if (loads[i].Exceeded)
                    status = Outcome.Overloaded;

                // The bottom plate's own mass contributes to no load.
                if (i == 0)
                    break;
                long spacer = spacersG[i - 1];
                if (spacer < 0 || plate.MassG > long.MaxValue - above ||
                    spacer > long.MaxValue - above - plate.MassG)
                    return (verdict, Outcome.InvalidData, null);
                above += plate.MassG + spacer;
            }
            return (verdict, status, Array.AsReadOnly(loads));
        }
    }
}
