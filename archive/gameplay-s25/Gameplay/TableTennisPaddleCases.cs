using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class TableTennisPaddleCases
    {
        public enum Outcome { InvalidData, Incomplete, Complete }

        public readonly struct Paddle
        {
            public readonly string Id;
            public readonly long MassG;

            public Paddle(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public readonly struct Case
        {
            public readonly string Id;
            public readonly long LimitG;

            public Case(string id, long limitG)
            {
                Id = id;
                LimitG = limitG;
            }
        }

        public sealed class Plan
        {
            public Outcome Status { get; }
            public IReadOnlyList<(string PaddleId, string CaseId)> Pairs { get; }
            public IReadOnlyList<string> Unsent { get; }

            internal Plan(Outcome status, List<(string, string)> pairs, List<string> unsent)
            {
                Status = status;
                Pairs = pairs.AsReadOnly();
                Unsent = unsent.AsReadOnly();
            }

            internal static Plan Invalid() =>
                new Plan(Outcome.InvalidData, new List<(string, string)>(), new List<string>());
        }

        // Heaviest paddle first. Each takes the free case with the smallest sufficient
        // limit; mass equal to the limit fits. Comparisons of Int64 grams cannot overflow.
        // Invalid definitions and a partial shipment stay distinct after the cargo gate.
        public static (CargoFit.Verdict Status, Plan Assignment) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Paddle> paddles, IReadOnlyList<Case> cases)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (paddles == null || cases == null) return (status, Plan.Invalid());

            var orderedPaddles = CopyPaddles(paddles);
            var orderedCases = CopyCases(cases);
            if (orderedPaddles == null || orderedCases == null)
                return (status, Plan.Invalid());

            orderedPaddles.Sort((a, b) =>
            {
                int mass = b.MassG.CompareTo(a.MassG);
                return mass != 0 ? mass : string.CompareOrdinal(a.Id, b.Id);
            });
            orderedCases.Sort((a, b) =>
            {
                int limit = b.LimitG.CompareTo(a.LimitG);
                return limit != 0 ? limit : string.CompareOrdinal(a.Id, b.Id);
            });

            var free = new SortedSet<Case>(Comparer<Case>.Create((a, b) =>
            {
                int limit = a.LimitG.CompareTo(b.LimitG);
                return limit != 0 ? limit : string.CompareOrdinal(a.Id, b.Id);
            }));
            var pairs = new List<(string, string)>();
            var unsent = new List<string>();
            int next = 0;
            foreach (var paddle in orderedPaddles)
            {
                while (next < orderedCases.Count && orderedCases[next].LimitG >= paddle.MassG)
                    free.Add(orderedCases[next++]);

                if (free.Count == 0)
                {
                    unsent.Add(paddle.Id);
                    continue;
                }

                var chosen = free.Min;
                free.Remove(chosen);
                pairs.Add((paddle.Id, chosen.Id));
            }

            var outcome = unsent.Count == 0 ? Outcome.Complete : Outcome.Incomplete;
            return (status, new Plan(outcome, pairs, unsent));
        }

        private static List<Paddle> CopyPaddles(IReadOnlyList<Paddle> paddles)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Paddle>(paddles.Count);
            foreach (var paddle in paddles)
            {
                if (InvalidId(paddle.Id) || !ids.Add(paddle.Id) || paddle.MassG <= 0)
                    return null;
                copy.Add(paddle);
            }
            return copy;
        }

        private static List<Case> CopyCases(IReadOnlyList<Case> cases)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Case>(cases.Count);
            foreach (var item in cases)
            {
                if (InvalidId(item.Id) || !ids.Add(item.Id) || item.LimitG <= 0)
                    return null;
                copy.Add(item);
            }
            return copy;
        }

        private static bool InvalidId(string id) =>
            string.IsNullOrWhiteSpace(id) || id != id.Trim();
    }
}
