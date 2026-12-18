using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakPaddles
    {
        public readonly struct Participant
        {
            public readonly string Id;
            public readonly int MinMm, MaxMm;

            public Participant(string id, int minMm, int maxMm)
            {
                Id = id;
                MinMm = minMm;
                MaxMm = maxMm;
            }
        }

        public readonly struct Paddle
        {
            public readonly string Id;
            public readonly int LengthMm;

            public Paddle(string id, int lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string ParticipantId, string PaddleId)> Pairs { get; }
            public IReadOnlyList<string> Unassigned { get; }

            internal Plan(List<(string, string)> pairs, List<string> unassigned)
            {
                Pairs = pairs.AsReadOnly();
                Unassigned = unassigned.AsReadOnly();
            }
        }

        // Brak planu oznacza blokadę transportu. Niedobór sprzętu daje plan częściowy.
        public static (CargoFit.Verdict Status, Plan Plan) Assign(CargoFit.Feature? declared,
            IReadOnlyList<Participant> participants, IReadOnlyList<Paddle> paddles)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (participants == null) throw new ArgumentNullException(nameof(participants));
            if (paddles == null) throw new ArgumentNullException(nameof(paddles));

            var people = new List<Participant>(participants);
            var stock = new List<Paddle>(paddles);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var person in people)
            {
                if (string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id))
                    throw new ArgumentException("Puste lub powtórzone ID uczestnika.", nameof(participants));
                if (person.MinMm <= 0 || person.MaxMm < person.MinMm)
                    throw new ArgumentOutOfRangeException(nameof(participants));
            }
            ids.Clear();
            foreach (var paddle in stock)
            {
                if (string.IsNullOrWhiteSpace(paddle.Id) || !ids.Add(paddle.Id))
                    throw new ArgumentException("Puste lub powtórzone ID wiosła.", nameof(paddles));
                if (paddle.LengthMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(paddles));
            }

            people.Sort((a, b) => a.MinMm.CompareTo(b.MinMm));
            stock.Sort((a, b) => a.LengthMm != b.LengthMm
                ? a.LengthMm.CompareTo(b.LengthMm) : string.CompareOrdinal(a.Id, b.Id));
            var waiting = new SortedSet<Participant>(Comparer<Participant>.Create((a, b) =>
                a.MaxMm != b.MaxMm ? a.MaxMm.CompareTo(b.MaxMm) : string.CompareOrdinal(a.Id, b.Id)));
            var pairs = new List<(string, string)>();
            var unassigned = new List<string>();
            int next = 0;
            foreach (var paddle in stock)
            {
                while (next < people.Count && people[next].MinMm <= paddle.LengthMm)
                    waiting.Add(people[next++]);

                // Najmniejsza górna granica ma pierwszeństwo. Przy zamianie w planie
                // optymalnym druga osoba zaakceptuje też dłuższe wiosło pierwszej.
                while (waiting.Count > 0)
                {
                    var person = waiting.Min;
                    waiting.Remove(person);
                    if (person.MaxMm < paddle.LengthMm)
                    {
                        unassigned.Add(person.Id);
                        continue;
                    }
                    pairs.Add((person.Id, paddle.Id));
                    break;
                }
            }

            foreach (var person in waiting) unassigned.Add(person.Id);
            while (next < people.Count) unassigned.Add(people[next++].Id);
            unassigned.Sort(StringComparer.Ordinal);
            return (status, new Plan(pairs, unassigned));
        }
    }
}
