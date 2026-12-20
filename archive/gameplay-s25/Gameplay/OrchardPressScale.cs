using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressScale
    {
        public enum Status { Unknown, Incompatible, InvalidData, WithinTolerance, OutsideTolerance }

        public readonly struct Packaging
        {
            public readonly string Id;
            public readonly long TareKg;

            public Packaging(string id, long tareKg)
            {
                Id = id;
                TareKg = tareKg;
            }
        }

        public readonly struct Load
        {
            public readonly string PackagingId;
            public readonly long Count;

            public Load(string packagingId, long count)
            {
                PackagingId = packagingId;
                Count = count;
            }
        }

        // A positive difference means more fruit than stated on the orchard ticket.
        public static (Status Outcome, long? NetKg, long? DifferenceKg) Weigh(
            CargoFit.Feature? declared, long loadedKg, long emptyKg, long ticketKg,
            long toleranceKg, IReadOnlyList<Packaging> definitions, IReadOnlyList<Load> loads)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    null, null);

            if (emptyKg <= 0 || loadedKg < emptyKg || ticketKg < 0 || toleranceKg < 0 ||
                definitions == null || loads == null)
                return (Status.InvalidData, null, null);

            var tares = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var type in definitions)
            {
                if (string.IsNullOrWhiteSpace(type.Id) || type.TareKg <= 0 || tares.ContainsKey(type.Id))
                    return (Status.InvalidData, null, null);
                tares.Add(type.Id, type.TareKg);
            }

            long netKg = loadedKg - emptyKg;
            foreach (var load in loads)
            {
                // Bound each product by the remaining mass before multiplying.
                if (string.IsNullOrWhiteSpace(load.PackagingId) || load.Count <= 0 ||
                    !tares.TryGetValue(load.PackagingId, out long tareKg) || load.Count > netKg / tareKg)
                    return (Status.InvalidData, null, null);
                netKg -= load.Count * tareKg;
            }

            long differenceKg = netKg - ticketKg;
            return (Math.Abs(differenceKg) <= toleranceKg ? Status.WithinTolerance : Status.OutsideTolerance,
                netKg, differenceKg);
        }
    }
}
