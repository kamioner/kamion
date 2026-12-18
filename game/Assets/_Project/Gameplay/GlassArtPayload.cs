using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtPayload
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long TareG, GrossLimitG;
            public Pallet(string id, long tareG, long grossLimitG)
                => (Id, TareG, GrossLimitG) = (id, tareG, grossLimitG);
        }

        public readonly struct Crate
        {
            public readonly string Id, PalletId;
            public readonly long TareG;
            public readonly IReadOnlyList<string> PaneIds;
            public Crate(string id, string palletId, long tareG, IReadOnlyList<string> paneIds)
                => (Id, PalletId, TareG, PaneIds) = (id, palletId, tareG, paneIds);
        }

        public readonly struct Pane
        {
            public readonly string Id;
            public readonly long MassG;
            public Pane(string id, long massG) => (Id, MassG) = (id, massG);
        }

        public sealed class Result
        {
            public long TotalG { get; }
            public long MarginG { get; }
            public IReadOnlyList<(string PalletId, long ExcessG)> Overloads { get; }
            public bool Fits => MarginG >= 0 && Overloads.Count == 0;

            internal Result(long total, long capacity, List<(string, long)> overloads)
            {
                TotalG = total;
                MarginG = capacity - total;
                Overloads = overloads.AsReadOnly();
            }
        }

        // Pallets and crates travel on this trip. Panes form a catalogue.
        // Compatible with a null result means invalid input, including overflow.
        public static (CargoFit.Verdict Status, Result Payload) Check(
            CargoFit.Feature? declared, long capacityG, IReadOnlyList<Pallet> pallets,
            IReadOnlyList<Crate> crates, IReadOnlyList<Pane> panes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (capacityG < 0 || pallets == null || crates == null || panes == null)
                return (status, null);

            var gross = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.TareG < 0 ||
                    pallet.GrossLimitG < 0 || !gross.TryAdd(pallet.Id, pallet.TareG))
                    return (status, null);
            }

            var available = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var pane in panes)
            {
                if (string.IsNullOrWhiteSpace(pane.Id) || pane.MassG <= 0 ||
                    !available.TryAdd(pane.Id, pane.MassG))
                    return (status, null);
            }

            var crateIds = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                checked
                {
                    foreach (var crate in crates)
                    {
                        if (string.IsNullOrWhiteSpace(crate.Id) || !crateIds.Add(crate.Id) ||
                            crate.TareG < 0 || crate.PaneIds == null || crate.PalletId == null ||
                            !gross.TryGetValue(crate.PalletId, out long mass))
                            return (status, null);

                        mass += crate.TareG;
                        foreach (var id in crate.PaneIds)
                        {
                            // Removing from the local index prevents reuse across crates.
                            if (id == null || !available.Remove(id, out long paneMass))
                                return (status, null);
                            mass += paneMass;
                        }
                        gross[crate.PalletId] = mass;
                    }

                    long total = 0;
                    var overloads = new List<(string PalletId, long ExcessG)>();
                    foreach (var pallet in pallets)
                    {
                        long mass = gross[pallet.Id];
                        total += mass;
                        if (mass > pallet.GrossLimitG)
                            overloads.Add((pallet.Id, mass - pallet.GrossLimitG));
                    }
                    overloads.Sort((a, b) => string.CompareOrdinal(a.PalletId, b.PalletId));
                    return (status, new Result(total, capacityG, overloads));
                }
            }
            catch (OverflowException)
            {
                return (status, null);
            }
        }
    }
}
