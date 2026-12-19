using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10205 · Stojaki regulowane: przydziela stojaki o domkniętych przedziałach
    // dopuszczalnej szerokości tarczownicy [MinWidth, MaxWidth] do tarczownic.
    // Tarczownice przetwarzane są rosnąco po szerokości (remis po ID ordinal);
    // dla każdej wybierany jest wolny pasujący stojak z najniższym górnym limitem
    // (remis po ID stojaka ordinal). Wypisuje pary i braki (nieprzydzielone tarczownice).
    // Szerokości w mm (nieujemne liczby całkowite). Wejście nie jest modyfikowane.
    public static class ArcheryStandSpan
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Assigned }

        public readonly struct Stand
        {
            public readonly string Id;
            public readonly long MinWidth; // mm, domknięty przedział [MinWidth, MaxWidth]
            public readonly long MaxWidth; // mm

            public Stand(string id, long minWidth, long maxWidth)
            {
                Id = id;
                MinWidth = minWidth;
                MaxWidth = maxWidth;
            }
        }

        public readonly struct Target
        {
            public readonly string Id;
            public readonly long Width; // mm

            public Target(string id, long width)
            {
                Id = id;
                Width = width;
            }
        }

        public sealed class Assignment
        {
            public readonly string StandId;
            public readonly string TargetId;
            public readonly long TargetWidth; // mm

            internal Assignment(string standId, string targetId, long targetWidth)
            {
                StandId = standId;
                TargetId = targetId;
                TargetWidth = targetWidth;
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<Assignment> Pairs; // kolejność przetwarzania tarczownic
            public readonly IReadOnlyList<Target> Missing;   // nieprzydzielone tarczownice, kolejność przetwarzania
            public readonly int PairCount;
            public readonly int MissingCount;

            internal Report(List<Assignment> pairs, List<Target> missing)
            {
                Pairs = pairs.AsReadOnly();
                Missing = missing.AsReadOnly();
                PairCount = pairs.Count;
                MissingCount = missing.Count;
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolekcje, puste/białe/nieprzycięte/duplikatowe ID,
        // szerokość <= 0, MinWidth > MaxWidth) dają InvalidData bez wyniku.
        // Brak wolnego pasującego stojaka dla części tarczownic to poprawny wynik
        // Infeasible z listą braków; pełny przydział daje Assigned.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Stand> stands,
            IReadOnlyList<Target> targets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (stands == null || targets == null)
                return (fit.Status, Outcome.InvalidData, null);

            var standIds = new HashSet<string>(stands.Count, StringComparer.Ordinal);
            var standList = new List<Stand>(stands.Count);
            for (int i = 0; i < stands.Count; i++)
            {
                var stand = stands[i];
                if (!IsValidId(stand.Id) || !standIds.Add(stand.Id) ||
                    stand.MinWidth <= 0L || stand.MaxWidth < stand.MinWidth)
                    return (fit.Status, Outcome.InvalidData, null);
                standList.Add(stand);
            }

            var targetIds = new HashSet<string>(targets.Count, StringComparer.Ordinal);
            var targetList = new List<Target>(targets.Count);
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (!IsValidId(target.Id) || !targetIds.Add(target.Id) || target.Width <= 0L)
                    return (fit.Status, Outcome.InvalidData, null);
                targetList.Add(target);
            }

            // Indeksy tarczownic: rosnąco po szerokości, remis po ID ordinal.
            // Wejście nie jest sortowane (kopia indeksów).
            var order = new int[targetList.Count];
            for (int i = 0; i < order.Length; i++)
                order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int byWidth = targetList[a].Width.CompareTo(targetList[b].Width);
                return byWidth != 0 ? byWidth : string.CompareOrdinal(targetList[a].Id, targetList[b].Id);
            });

            var used = new bool[standList.Count];
            var pairs = new List<Assignment>(targetList.Count);
            var missing = new List<Target>();
            for (int k = 0; k < order.Length; k++)
            {
                var target = targetList[order[k]];
                int best = -1;
                for (int s = 0; s < standList.Count; s++)
                {
                    if (used[s])
                        continue;
                    var stand = standList[s];
                    // Przedział domknięty: granice wchodzą.
                    if (target.Width < stand.MinWidth || target.Width > stand.MaxWidth)
                        continue;
                    // Najniższy górny limit, remis po ID stojaka ordinal.
                    if (best < 0 ||
                        stand.MaxWidth < standList[best].MaxWidth ||
                        (stand.MaxWidth == standList[best].MaxWidth &&
                         string.CompareOrdinal(stand.Id, standList[best].Id) < 0))
                        best = s;
                }

                if (best < 0)
                    missing.Add(target);
                else
                {
                    used[best] = true;
                    pairs.Add(new Assignment(standList[best].Id, target.Id, target.Width));
                }
            }

            var status = missing.Count == 0 ? Outcome.Assigned : Outcome.Infeasible;
            return (fit.Status, status, new Report(pairs, missing));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
