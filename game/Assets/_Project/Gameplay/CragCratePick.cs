using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Jedno wywołanie obejmuje zamknięte skrzynie jednego rodzaju chwytów.
    public static class CragCratePick
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int Holds;

            public Crate(string id, int holds)
            {
                Id = id;
                Holds = holds;
            }
        }

        public enum Outcome { Blocked, Invalid, Infeasible, Selected }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly IReadOnlyList<string> Ids;
            public readonly long Total;
            public readonly long Surplus;

            internal Result(CargoFit.Verdict verdict, Outcome status,
                string[] ids = null, long total = 0, long surplus = 0)
            {
                Verdict = verdict;
                Status = status;
                Ids = Array.AsReadOnly(ids ?? Array.Empty<string>());
                Total = total;
                Surplus = surplus;
            }
        }

        private sealed class Pick
        {
            public readonly string Id;
            public readonly Pick Next;
            public readonly int Count;

            public Pick(string id, Pick next)
            {
                Id = id;
                Next = next;
                Count = 1 + (next?.Count ?? 0);
            }
        }

        // S = liczba osiągalnych sum poniżej requested (łącznie z zerem).
        // O(n log n + n*S) czasu średnio dla słownika, O(n*S) pamięci
        // z trwałymi łańcuchami wyborów. S <= min(requested, 2^n).
        public static Result Select(CargoFit.Feature? declared, int requested, IReadOnlyList<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            var invalid = new Result(verdict, Outcome.Invalid);
            if (requested <= 0 || crates == null) return invalid;

            var sorted = new List<Crate>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            long available = 0; // co najwyżej int.MaxValue skrzyń po int.MaxValue sztuk
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id ||
                    !seen.Add(crate.Id) || crate.Holds <= 0)
                    return invalid;
                sorted.Add(crate);
                available += crate.Holds;
            }
            if (available < requested) return new Result(verdict, Outcome.Infeasible);

            // Przy równej sumie i liczbie skrzyń nowy zestaw zaczyna się
            // od mniejszego ID niż każdy zestaw z poprzedniej iteracji.
            sorted.Sort((x, y) => string.CompareOrdinal(y.Id, x.Id));
            var partial = new Dictionary<int, Pick> { [0] = null };
            var previous = new List<KeyValuePair<int, Pick>>();
            Pick best = null;
            long total = long.MaxValue;
            foreach (var crate in sorted)
            {
                previous.Clear();
                previous.AddRange(partial); // każdą skrzynię można użyć tylko raz
                foreach (var entry in previous)
                {
                    long sum = (long)entry.Key + crate.Holds;
                    int count = 1 + (entry.Value?.Count ?? 0);
                    if (sum >= requested)
                    {
                        // Dodatnie ilości wykluczają poprawę przez dalsze dokładanie.
                        if (sum < total || (sum == total && count <= best.Count))
                        {
                            total = sum;
                            best = new Pick(crate.Id, entry.Value);
                        }
                    }
                    else if (!partial.TryGetValue((int)sum, out var old) || count <= old.Count)
                        partial[(int)sum] = new Pick(crate.Id, entry.Value);
                }
            }

            var ids = new string[best.Count];
            for (int i = 0; i < ids.Length; i++, best = best.Next)
                ids[i] = best.Id;
            return new Result(verdict, Outcome.Selected, ids, total, total - requested);
        }
    }
}
