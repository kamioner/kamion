using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayShelfLoad
    {
        public readonly struct Shelf
        {
            public readonly string Id;
            public readonly long LimitG;

            public Shelf(string id, long limitG)
            {
                Id = id;
                LimitG = limitG;
            }
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string ShelfId;
            public readonly long MassG;

            public Crate(string id, string shelfId, long massG)
            {
                Id = id;
                ShelfId = shelfId;
                MassG = massG;
            }
        }

        public readonly struct ShelfLoad
        {
            public readonly Shelf Shelf;
            public readonly long MassG;
            public long ExcessG => Math.Max(0L, MassG - Shelf.LimitG);

            internal ShelfLoad(Shelf shelf, long massG)
            {
                Shelf = shelf;
                MassG = massG;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<ShelfLoad> Shelves { get; }
            public long GrossG { get; }
            public long RackExcessG { get; }
            public bool Fits { get; }

            internal Result(List<ShelfLoad> loads, long grossG, long limitG)
            {
                Shelves = loads.AsReadOnly();
                GrossG = grossG;
                RackExcessG = Math.Max(0L, grossG - limitG);
                Fits = RackExcessG == 0 && !loads.Exists(load => load.ExcessG > 0);
            }
        }

        // Invalid definitions throw ArgumentException, unrepresentable totals throw
        // OverflowException. Overloads remain measurable even when both limits fail.
        public static (CargoFit.Verdict Verdict, Result Load) Check(
            CargoFit.Feature? declared, long tareG, long rackLimitG,
            IEnumerable<Shelf> shelves, IEnumerable<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (rackLimitG <= 0) throw new ArgumentOutOfRangeException(nameof(rackLimitG));
            if (shelves == null) throw new ArgumentNullException(nameof(shelves));
            if (crates == null) throw new ArgumentNullException(nameof(crates));

            var loads = new SortedDictionary<string, ShelfLoad>(StringComparer.Ordinal);
            foreach (var shelf in shelves)
            {
                if (string.IsNullOrWhiteSpace(shelf.Id) || shelf.LimitG <= 0)
                    throw new ArgumentException("Invalid shelf.", nameof(shelves));
                loads.Add(shelf.Id, new ShelfLoad(shelf, 0));
            }
            if (loads.Count == 0)
                throw new ArgumentException("Rack requires a shelf.", nameof(shelves));

            long grossG = tareG;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) || crate.MassG <= 0)
                    throw new ArgumentException("Invalid or duplicate crate.", nameof(crates));
                if (string.IsNullOrWhiteSpace(crate.ShelfId) ||
                    !loads.TryGetValue(crate.ShelfId, out var load))
                    throw new ArgumentException("Unknown shelf.", nameof(crates));

                checked
                {
                    grossG += crate.MassG;
                    loads[crate.ShelfId] = new ShelfLoad(load.Shelf, load.MassG + crate.MassG);
                }
            }

            return (verdict, new Result(new List<ShelfLoad>(loads.Values), grossG, rackLimitG));
        }
    }
}
