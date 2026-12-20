using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetProgramLotOrder
    {
        public readonly struct Entry
        {
            public readonly string Id, Title, Language;
            public readonly int Copies;

            public Entry(string id, string title, string language, int copies)
            {
                Id = id;
                Title = title;
                Language = language;
                Copies = copies;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string StageId, string LotId)> Issued { get; }
            public IReadOnlyList<string> Unfulfilled { get; }

            internal Result(List<(string, string)> issued, List<string> unfulfilled)
            {
                Issued = issued.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        // Entry.Id identifies a lot in stock or a stage in the request queue.
        public static (CargoFit.Verdict Status, Result Outcome) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Entry> lots, IReadOnlyList<Entry> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            Validate(lots, nameof(lots));
            Validate(requests, nameof(requests));
            var remaining = new int[lots.Count];
            for (int i = 0; i < lots.Count; i++)
                remaining[i] = lots[i].Copies;

            var issued = new List<(string, string)>();
            var unfulfilled = new List<string>();
            foreach (var request in requests)
            {
                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    if (remaining[i] < request.Copies || lots[i].Title != request.Title ||
                        lots[i].Language != request.Language)
                        continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] && string.CompareOrdinal(lots[i].Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(request.Id);
                    continue;
                }

                remaining[best] = checked(remaining[best] - request.Copies);
                issued.Add((request.Id, lots[best].Id));
            }
            return (status, new Result(issued, unfulfilled));
        }

        private static void Validate(IReadOnlyList<Entry> entries, string parameter)
        {
            if (entries == null)
                throw new ArgumentNullException(parameter);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id) ||
                    string.IsNullOrWhiteSpace(entry.Title) || string.IsNullOrWhiteSpace(entry.Language))
                    throw new ArgumentException("Expected unique IDs and nonblank title and language.", parameter);
                if (entry.Copies <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Copy count must be positive.");
            }
        }
    }
}
