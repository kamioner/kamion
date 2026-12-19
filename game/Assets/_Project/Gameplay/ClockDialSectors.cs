using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialSectors
    {
        public readonly struct Sector
        {
            public readonly int Number;
            public readonly int Revision;

            public Sector(int number, int revision)
            {
                Number = number;
                Revision = revision;
            }
        }

        public readonly struct Dial
        {
            public readonly string Id;
            public readonly int Count;
            public readonly int Revision;
            public readonly IReadOnlyList<Sector> Sectors;

            public Dial(string id, int count, int revision, IReadOnlyList<Sector> sectors)
            {
                Id = id;
                Count = count;
                Revision = revision;
                Sectors = sectors;
            }
        }

        public enum Status { Ready, Blocked, InvalidData }

        public sealed class Report
        {
            public string Id { get; }
            public Status State { get; }
            public IReadOnlyList<Sector> Duplicates { get; }
            public IReadOnlyList<Sector> Foreign { get; }
            public IReadOnlyList<Sector> OutOfRange { get; }
            public int MissingCount => count - present.Count;

            private readonly int count;
            private readonly SortedSet<int> present = new SortedSet<int>();

            // Enumerate gaps on demand even for sparse manifests with N = int.MaxValue.
            public IEnumerable<int> Missing()
            {
                long next = 1;
                foreach (int number in present)
                {
                    while (next < number) yield return (int)next++;
                    next++;
                }
                while (next <= count) yield return (int)next++;
            }

            internal Report(Dial dial)
            {
                Id = dial.Id;
                count = dial.Count;
                var seen = new HashSet<int>();
                var duplicates = new List<Sector>();
                var foreign = new List<Sector>();
                var outside = new List<Sector>();
                foreach (Sector sector in dial.Sectors)
                {
                    if (sector.Revision <= 0)
                        throw new ArgumentException("Sector revision must be positive.", nameof(dial));

                    bool inRange = sector.Number >= 1 && sector.Number <= count;
                    if (!inRange) outside.Add(sector);
                    else if (!seen.Add(sector.Number)) duplicates.Add(sector);

                    if (sector.Revision != dial.Revision) foreign.Add(sector);
                    else if (inRange) present.Add(sector.Number);
                }

                Duplicates = duplicates.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                OutOfRange = outside.AsReadOnly();
                State = outside.Count > 0 ? Status.InvalidData :
                    MissingCount > 0 || duplicates.Count > 0 || foreign.Count > 0
                        ? Status.Blocked : Status.Ready;
            }
        }

        // Preserve manifest order. Malformed declarations cannot identify a valid batch.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Report> Reports) Check(
            CargoFit.Feature? declared, IReadOnlyList<Dial> dials)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (dials == null) throw new ArgumentNullException(nameof(dials));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var reports = new List<Report>();
            foreach (Dial dial in dials)
            {
                if (string.IsNullOrWhiteSpace(dial.Id) || dial.Id != dial.Id.Trim() ||
                    !ids.Add(dial.Id) || dial.Count <= 0 || dial.Revision <= 0 || dial.Sectors == null)
                    throw new ArgumentException("Invalid dial declaration or repeated ID.", nameof(dials));
                reports.Add(new Report(dial));
            }
            return (fit.Status, reports.AsReadOnly());
        }
    }
}
