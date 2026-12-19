using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoRuns
    {
        public readonly struct Run
        {
            public readonly string Id;
            public readonly long StartMinute, EndMinute;
            public readonly int ReservedSeats;

            public Run(string id, long startMinute, long endMinute, int reservedSeats)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
                ReservedSeats = reservedSeats;
            }
        }

        public enum Outcome { Blocked, Invalid, Infeasible, Scheduled }

        public sealed class Plan
        {
            public IReadOnlyList<string> SelectedIds { get; }
            public long LostSeats { get; }

            internal Plan(List<string> ids, long lost)
            {
                SelectedIds = ids.AsReadOnly();
                LostSeats = lost;
            }
        }

        // Brak dostępnego seansu oznacza utratę wszystkich rezerwacji.
        public static (CargoFit.Verdict Fit, Outcome Status, Plan Result) Select(
            CargoFit.Feature? declared, long readyMinute, long resetMinutes, IReadOnlyList<Run> runs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);
            if (runs == null || readyMinute < 0 || resetMinutes < 0)
                return (fit, Outcome.Invalid, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var available = new List<Run>();
            long total = 0;
            for (int i = 0; i < runs.Count; i++)
            {
                Run run = runs[i];
                if (string.IsNullOrWhiteSpace(run.Id) || !seen.Add(run.Id) ||
                    run.StartMinute < 0 || run.EndMinute <= run.StartMinute || run.ReservedSeats < 0)
                    return (fit, Outcome.Invalid, null);

                // Liczba definicji i miejsca na seans są typu int, więc suma mieści się w long.
                total += run.ReservedSeats;
                if (run.StartMinute >= readyMinute) available.Add(run);
            }

            available.Sort((a, b) => a.StartMinute.CompareTo(b.StartMinute));
            int n = available.Count;
            var best = new long[n];
            var first = new int[n];
            var next = new int[n];
            // Optimum każdego sufiksu. Przy remisie wystarczy pierwsze ID, bo są unikalne.
            for (int i = n - 1; i >= 0; i--)
            {
                Run run = available[i];
                int low = i + 1, high = n;
                while (low < high)
                {
                    int mid = low + (high - low) / 2;
                    // Różnica chroni przed przepełnieniem końca z resetem.
                    if (available[mid].StartMinute - run.EndMinute < resetMinutes) low = mid + 1;
                    else high = mid;
                }

                next[i] = low;
                long take = run.ReservedSeats + (low < n ? best[low] : 0L);
                if (i + 1 < n && (best[i + 1] > take ||
                    (best[i + 1] == take && string.CompareOrdinal(available[first[i + 1]].Id, run.Id) < 0)))
                {
                    best[i] = best[i + 1];
                    first[i] = first[i + 1];
                }
                else
                {
                    best[i] = take;
                    first[i] = i;
                }
            }

            var ids = new List<string>();
            if (n == 0) return (fit, Outcome.Infeasible, new Plan(ids, total));
            for (int i = 0; i < n; i = next[first[i]])
                ids.Add(available[first[i]].Id);
            return (fit, Outcome.Scheduled, new Plan(ids, total - best[0]));
        }
    }
}
