using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsSwap
    {
        public enum Branch { A, B }

        // W manifeście filia oznacza cel, w skanie miejsce odczytu.
        public readonly struct Entry
        {
            public readonly string Id;
            public readonly Branch Site;

            public Entry(string id, Branch site)
            {
                Id = id;
                Site = site;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<string> AToB { get; }
            public IReadOnlyList<string> BToA { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }

            internal Plan(List<string> aToB, List<string> bToA,
                List<string> missing, List<string> foreign)
            {
                AToB = aToB.AsReadOnly();
                BToA = bToA.AsReadOnly();
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
            }
        }

        // Skany opisują jeden stan magazynów. Pierwszy odczyt wyznacza kolejność.
        public static (CargoFit.Verdict Status, Plan Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Entry> manifest, IReadOnlyList<Entry> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var pending = new Dictionary<string, Branch>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                Validate(item, nameof(manifest));
                if (!pending.TryAdd(item.Id, item.Site))
                    throw new ArgumentException("Powtórzone ID w manifeście.", nameof(manifest));
            }

            var seen = new Dictionary<string, Branch>(StringComparer.Ordinal);
            var aToB = new List<string>();
            var bToA = new List<string>();
            var foreign = new List<string>();
            foreach (var scan in scans)
            {
                Validate(scan, nameof(scans));
                if (seen.TryGetValue(scan.Id, out var previous))
                {
                    if (previous != scan.Site)
                        throw new ArgumentException("Sprzeczne lokalizacje skrzyni.", nameof(scans));
                    continue;
                }

                seen.Add(scan.Id, scan.Site);
                if (!pending.Remove(scan.Id, out var destination))
                    foreign.Add(scan.Id);
                else if (destination != scan.Site)
                    (scan.Site == Branch.A ? aToB : bToA).Add(scan.Id);
            }

            var missing = new List<string>(pending.Keys);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Plan(aToB, bToA, missing, foreign));
        }

        private static void Validate(Entry item, string parameter)
        {
            if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim())
                throw new ArgumentException("Nieprawidłowe ID skrzyni.", parameter);
            if (item.Site != Branch.A && item.Site != Branch.B)
                throw new ArgumentOutOfRangeException(parameter, "Nieznana filia.");
        }
    }
}
