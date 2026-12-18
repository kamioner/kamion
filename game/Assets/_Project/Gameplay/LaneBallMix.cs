using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneBallMix
    {
        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly int MinG, MaxG;

            public Reservation(string id, int minG, int maxG)
            {
                Id = id;
                MinG = minG;
                MaxG = maxG;
            }
        }

        public readonly struct Ball
        {
            public readonly string Id;
            public readonly int MassG;

            public Ball(string id, int massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        // One reservation per person. A null BallId means no suitable ball remained.
        public readonly struct Allocation
        {
            public readonly string PersonId, BallId;

            internal Allocation(string personId, string ballId)
            {
                PersonId = personId;
                BallId = ballId;
            }
        }

        // Invalid definitions throw before allocation. Results follow reservation input order.
        public static (CargoFit.Verdict Status, IReadOnlyList<Allocation> Allocations) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Reservation> reservations, IReadOnlyList<Ball> balls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (reservations == null) throw new ArgumentNullException(nameof(reservations));
            if (balls == null) throw new ArgumentNullException(nameof(balls));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[reservations.Count];
            for (int i = 0; i < order.Length; i++)
            {
                var person = reservations[i];
                if (string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id))
                    throw new ArgumentException("Missing or duplicate person ID.", nameof(reservations));
                if (person.MinG <= 0 || person.MaxG < person.MinG)
                    throw new ArgumentOutOfRangeException(nameof(reservations));
                order[i] = i;
            }

            ids.Clear();
            var available = new SortedSet<Ball>(Comparer<Ball>.Create((a, b) =>
            {
                int mass = a.MassG.CompareTo(b.MassG);
                return mass != 0 ? mass : string.CompareOrdinal(a.Id, b.Id);
            }));
            foreach (var ball in balls)
            {
                if (string.IsNullOrWhiteSpace(ball.Id) || !ids.Add(ball.Id))
                    throw new ArgumentException("Missing or duplicate ball ID.", nameof(balls));
                if (ball.MassG <= 0) throw new ArgumentOutOfRangeException(nameof(balls));
                available.Add(ball);
            }

            Array.Sort(order, (i, j) =>
            {
                var a = reservations[i];
                var b = reservations[j];
                int limit = a.MaxG.CompareTo(b.MaxG);
                return limit != 0 ? limit : string.CompareOrdinal(a.Id, b.Id);
            });

            var result = new Allocation[order.Length];
            foreach (int i in order)
            {
                var person = reservations[i];
                // Null sorts before every valid ID. Use the actual last ball even at int.MaxValue.
                Ball first = new Ball(null, person.MinG);
                Ball candidate = available.Count == 0 || available.Max.MassG < person.MinG
                    ? default
                    : available.GetViewBetween(first, available.Max).Min;
                if (candidate.Id != null && candidate.MassG <= person.MaxG)
                {
                    available.Remove(candidate);
                    result[i] = new Allocation(person.Id, candidate.Id);
                }
                else result[i] = new Allocation(person.Id, null);
            }
            return (fit.Status, result);
        }
    }
}

