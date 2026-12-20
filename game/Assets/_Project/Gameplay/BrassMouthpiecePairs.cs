using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassMouthpiecePairs
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly int CaliberMm;
            public readonly string Finish;

            public Item(string id, int caliberMm, string finish)
            {
                Id = id;
                CaliberMm = caliberMm;
                Finish = finish;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string MouthpieceId, string MuteId)> Pairs { get; }
            public int CompleteSets => Pairs.Count;
            public IReadOnlyList<string> RemainingMouthpieces { get; }
            public IReadOnlyList<string> RemainingMutes { get; }

            internal Result(List<(string, string)> pairs, List<string> mouths, List<string> mutes)
            {
                Pairs = pairs.AsReadOnly();
                RemainingMouthpieces = mouths.AsReadOnly();
                RemainingMutes = mutes.AsReadOnly();
            }
        }

        // Jedna pozycja to jedna sztuka. Brak dopasowań daje poprawny wynik z zerem par.
        public static (CargoFit.Verdict Status, Result Value) Match(CargoFit.Feature? declared,
            IReadOnlyList<Item> mouthpieces, IReadOnlyList<Item> mutes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var mouths = SortedCopy(mouthpieces, ids, nameof(mouthpieces));
            var sortedMutes = SortedCopy(mutes, ids, nameof(mutes));
            var available = new Dictionary<(int, string), Queue<string>>();
            foreach (var mute in sortedMutes)
            {
                var key = (mute.CaliberMm, mute.Finish);
                if (!available.TryGetValue(key, out var queue))
                    available.Add(key, queue = new Queue<string>());
                queue.Enqueue(mute.Id);
            }

            // Grupy są rozłączne. W każdej zużywamy dokładnie min(ustniki, tłumiki).
            var pairs = new List<(string, string)>();
            var remainingMouths = new List<string>();
            foreach (var mouth in mouths)
            {
                if (available.TryGetValue((mouth.CaliberMm, mouth.Finish), out var queue)
                    && queue.Count > 0)
                    pairs.Add((mouth.Id, queue.Dequeue()));
                else
                    remainingMouths.Add(mouth.Id);
            }

            var remainingMutes = new List<string>();
            foreach (var queue in available.Values) remainingMutes.AddRange(queue);
            remainingMutes.Sort(StringComparer.Ordinal);
            return (status, new Result(pairs, remainingMouths, remainingMutes));
        }

        private static List<Item> SortedCopy(IReadOnlyList<Item> items, HashSet<string> ids, string name)
        {
            if (items == null) throw new ArgumentNullException(name);
            var copy = new List<Item>();
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Każda sztuka wymaga unikalnego ID.", name);
                if (item.CaliberMm <= 0)
                    throw new ArgumentOutOfRangeException(name, "Kaliber musi być dodatni.");
                if (string.IsNullOrWhiteSpace(item.Finish))
                    throw new ArgumentException("Brak klasy wykończenia.", name);
                copy.Add(item);
            }
            copy.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return copy;
        }
    }
}
