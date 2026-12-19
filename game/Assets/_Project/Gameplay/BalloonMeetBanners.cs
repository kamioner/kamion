using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetBanners
    {
        public readonly struct Sector
        {
            public readonly string Code;
            public readonly int Version;
            public readonly bool Active;

            public Sector(string code, int version, bool active)
            {
                Code = code;
                Version = version;
                Active = active;
            }
        }

        public readonly struct Banner
        {
            public readonly string Id;
            public readonly string Code;
            public readonly int Version;

            public Banner(string id, string code, int version)
            {
                Id = id;
                Code = code;
                Version = version;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Banner> Issued { get; }
            public IReadOnlyList<Banner> Outdated { get; }
            public IReadOnlyList<Banner> Surplus { get; }
            public IReadOnlyList<Sector> Missing { get; }
            public bool Complete => Missing.Count == 0;

            internal Result(List<Banner> issued, List<Banner> outdated,
                List<Banner> surplus, List<Sector> missing)
            {
                Issued = issued.AsReadOnly();
                Outdated = outdated.AsReadOnly();
                Surplus = surplus.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // One current definition per code. Stock is a snapshot, not an event stream.
        public static (CargoFit.Verdict Status, Result Allocation) Issue(
            CargoFit.Feature? declared, IEnumerable<Sector> plan, IEnumerable<Banner> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var sectors = new SortedDictionary<string, Sector>(StringComparer.Ordinal);
            foreach (var sector in plan)
            {
                if (!ValidId(sector.Code) || sector.Version <= 0)
                    throw new ArgumentException("Invalid sector code or version.", nameof(plan));
                sectors.Add(sector.Code, sector);
            }

            var banners = new SortedDictionary<string, Banner>(StringComparer.Ordinal);
            foreach (var banner in stock)
            {
                if (!ValidId(banner.Id) || !ValidId(banner.Code) || banner.Version <= 0)
                    throw new ArgumentException("Invalid banner ID, code or version.", nameof(stock));
                banners.Add(banner.Id, banner);
            }

            var covered = new HashSet<string>(StringComparer.Ordinal);
            var issued = new List<Banner>();
            var outdated = new List<Banner>();
            var surplus = new List<Banner>();
            foreach (var banner in banners.Values)
            {
                if (!sectors.TryGetValue(banner.Code, out var sector) || sector.Version != banner.Version)
                    outdated.Add(banner);
                else if (sector.Active && covered.Add(sector.Code))
                    issued.Add(banner);
                else
                    surplus.Add(banner); // Includes current copies for closed sectors.
            }

            var missing = new List<Sector>();
            foreach (var sector in sectors.Values)
                if (sector.Active && !covered.Contains(sector.Code)) missing.Add(sector);
            return (fit.Status, new Result(issued, outdated, surplus, missing));
        }

        private static bool ValidId(string value) =>
            !string.IsNullOrWhiteSpace(value) && value == value.Trim();
    }
}
