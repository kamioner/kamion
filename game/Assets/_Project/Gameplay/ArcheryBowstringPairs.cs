using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10202 · Cięciwy do łuków: według długości łuku w mm i typu zakończenia zestawia
    // pasujące cięciwy (oba pola muszą być równe). Podaje maksimum kompletów i reszty
    // każdego rodzaju (długość + typ zakończenia). Cięciw różnych długości ani typów
    // nie wolno łączyć nawet przy niedoborze jednej sztuki — rodzaje są niezależne.
    // Próba graniczna: równa długość, ale niezgodny typ zakończenia (brak pary).
    // Długości w mm (dodatnie long, tylko porównania — bez arytmetyki, bez przepełnień).
    // Kolejność zdarzeń na wejściu jest zachowana przy parowaniu; pozostałe remisy
    // rozstrzygane po ID ordinal. Wejście nie jest modyfikowane.
    public static class ArcheryBowstringPairs
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Complete }

        public readonly struct Bow
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly string EndType;

            public Bow(string id, long lengthMm, string endType)
            {
                Id = id;
                LengthMm = lengthMm;
                EndType = endType;
            }
        }

        public readonly struct Bowstring
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly string EndType;

            public Bowstring(string id, long lengthMm, string endType)
            {
                Id = id;
                LengthMm = lengthMm;
                EndType = endType;
            }
        }

        public readonly struct Pairing
        {
            public readonly string BowId;
            public readonly string StringId;

            internal Pairing(string bowId, string stringId)
            {
                BowId = bowId;
                StringId = stringId;
            }
        }

        public sealed class KindReport
        {
            public readonly long LengthMm;
            public readonly string EndType;
            public readonly long BowCount;
            public readonly long StringCount;
            public readonly long Sets;
            public readonly long LeftoverBows;
            public readonly long LeftoverStrings;
            public readonly IReadOnlyList<Pairing> Pairs;
            public readonly IReadOnlyList<string> UnmatchedBowIds;
            public readonly IReadOnlyList<string> UnmatchedStringIds;

            internal KindReport(
                long lengthMm,
                string endType,
                long bowCount,
                long stringCount,
                long sets,
                List<Pairing> pairs,
                List<string> unmatchedBowIds,
                List<string> unmatchedStringIds)
            {
                LengthMm = lengthMm;
                EndType = endType;
                BowCount = bowCount;
                StringCount = stringCount;
                Sets = sets;
                LeftoverBows = bowCount - sets;
                LeftoverStrings = stringCount - sets;
                Pairs = pairs.AsReadOnly();
                UnmatchedBowIds = unmatchedBowIds.AsReadOnly();
                UnmatchedStringIds = unmatchedStringIds.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public readonly long TotalSets;
            public readonly long TotalLeftoverBows;
            public readonly long TotalLeftoverStrings;
            public readonly IReadOnlyList<KindReport> Kinds;

            internal Report(
                long totalSets,
                long totalLeftoverBows,
                long totalLeftoverStrings,
                List<KindReport> kinds)
            {
                TotalSets = totalSets;
                TotalLeftoverBows = totalLeftoverBows;
                TotalLeftoverStrings = totalLeftoverStrings;
                Kinds = kinds.AsReadOnly();
            }
        }

        private sealed class KindState
        {
            public readonly long LengthMm;
            public readonly string EndType;
            public readonly List<Bow> Bows;
            public readonly List<Bowstring> Strings;

            public KindState(long lengthMm, string endType)
            {
                LengthMm = lengthMm;
                EndType = endType;
                Bows = new List<Bow>();
                Strings = new List<Bowstring>();
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolekcje, puste/błędne/duplikatowe ID, niedodatnia długość,
        // pusty typ zakończenia) dają InvalidData bez wyniku.
        // Komplet = każdy łuk dostał cięciwę własnego rodzaju (nadmiarowe cięciwy zostają
        // jako reszta); choć jeden łuk bez pary to poprawny wynik Infeasible z resztami.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Bow> bows,
            IReadOnlyList<Bowstring> bowstrings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (bows == null || bowstrings == null)
                return (fit.Status, Outcome.InvalidData, null);

            var kinds = new Dictionary<(long LengthMm, string EndType), KindState>();
            var bowIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < bows.Count; i++)
            {
                var bow = bows[i];
                if (!IsValidId(bow.Id) || !bowIds.Add(bow.Id) ||
                    bow.LengthMm <= 0L || !IsValidId(bow.EndType))
                    return (fit.Status, Outcome.InvalidData, null);

                var key = (bow.LengthMm, bow.EndType);
                if (!kinds.TryGetValue(key, out var state))
                {
                    state = new KindState(bow.LengthMm, bow.EndType);
                    kinds.Add(key, state);
                }
                state.Bows.Add(bow);
            }

            var stringIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < bowstrings.Count; i++)
            {
                var bowstring = bowstrings[i];
                if (!IsValidId(bowstring.Id) || !stringIds.Add(bowstring.Id) ||
                    bowstring.LengthMm <= 0L || !IsValidId(bowstring.EndType))
                    return (fit.Status, Outcome.InvalidData, null);

                var key = (bowstring.LengthMm, bowstring.EndType);
                if (!kinds.TryGetValue(key, out var state))
                {
                    state = new KindState(bowstring.LengthMm, bowstring.EndType);
                    kinds.Add(key, state);
                }
                state.Strings.Add(bowstring);
            }

            // Rodzaje sortowane po długości rosnąco, remis po typie zakończenia ordinal.
            var kindList = new List<KindState>(kinds.Values);
            kindList.Sort((a, b) =>
            {
                int byLength = a.LengthMm.CompareTo(b.LengthMm);
                return byLength != 0 ? byLength : string.CompareOrdinal(a.EndType, b.EndType);
            });

            long totalSets = 0L;
            long totalLeftoverBows = 0L;
            long totalLeftoverStrings = 0L;
            var reports = new List<KindReport>(kindList.Count);
            foreach (var state in kindList)
            {
                // Liczności to rozmiary list (<= int.MaxValue); suma kompletów po rodzajach
                // nie przekracza liczby łuków, więc long nie przepełni się.
                long bowCount = state.Bows.Count;
                long stringCount = state.Strings.Count;
                long sets = Math.Min(bowCount, stringCount);

                // Parowanie w kolejności zdarzeń na wejściu: i-ty łuk z i-tą cięciwą rodzaju.
                var pairs = new List<Pairing>((int)sets);
                var unmatchedBows = new List<string>();
                var unmatchedStrings = new List<string>();
                for (int i = 0; i < state.Bows.Count; i++)
                {
                    if (i < sets)
                        pairs.Add(new Pairing(state.Bows[i].Id, state.Strings[i].Id));
                    else
                        unmatchedBows.Add(state.Bows[i].Id);
                }
                for (int i = 0; i < state.Strings.Count; i++)
                {
                    if (i >= sets)
                        unmatchedStrings.Add(state.Strings[i].Id);
                }

                // Reszty sortowane po ID ordinal.
                unmatchedBows.Sort(StringComparer.Ordinal);
                unmatchedStrings.Sort(StringComparer.Ordinal);

                totalSets += sets;
                totalLeftoverBows += bowCount - sets;
                totalLeftoverStrings += stringCount - sets;
                reports.Add(new KindReport(
                    state.LengthMm, state.EndType, bowCount, stringCount, sets,
                    pairs, unmatchedBows, unmatchedStrings));
            }

            var status = totalLeftoverBows == 0L ? Outcome.Complete : Outcome.Infeasible;
            return (fit.Status, status, new Report(totalSets, totalLeftoverBows, totalLeftoverStrings, reports));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
