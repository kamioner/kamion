using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyRefusal
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Reconciled }

        public sealed class Balance
        {
            public string Id { get; }
            public int Accepted { get; private set; }
            public int Returned { get; private set; }
            public int Undecided { get; private set; }
            public IReadOnlyDictionary<string, int> ReturnsByReason => returns;

            private readonly Dictionary<string, int> returns =
                new Dictionary<string, int>(StringComparer.Ordinal);

            internal Balance(string id, int delivered)
            {
                Id = id;
                Undecided = delivered;
            }

            internal bool Apply(int accepted, int rejected, string reason)
            {
                // Check against the remaining quantity before adding, even at int.MaxValue.
                if (accepted < 0 || accepted > Undecided ||
                    rejected < 0 || rejected > Undecided - accepted ||
                    (rejected > 0) != !string.IsNullOrWhiteSpace(reason))
                    return false;

                Accepted += accepted;
                Undecided -= accepted + rejected;
                if (rejected > 0)
                {
                    Returned += rejected;
                    returns.TryGetValue(reason, out int previous);
                    returns[reason] = previous + rejected;
                }
                return true;
            }
        }

        // Decisions are increments. An omitted line remains entirely undecided.
        public static (Outcome Status, IReadOnlyList<Balance> Lines) Reconcile(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int Delivered)> delivery,
            IReadOnlyList<(string Id, int Accepted, int Rejected, string Reason)> decisions)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible,
                    Array.Empty<Balance>());

            var invalid = (Outcome.InvalidInput, Array.Empty<Balance>());
            if (delivery == null || delivery.Count == 0 || decisions == null)
                return invalid;

            var lines = new SortedDictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var item in delivery)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Delivered <= 0 || lines.ContainsKey(item.Id))
                    return invalid;
                lines.Add(item.Id, new Balance(item.Id, item.Delivered));
            }

            foreach (var decision in decisions)
            {
                if (decision.Id == null || !lines.TryGetValue(decision.Id, out var line) ||
                    !line.Apply(decision.Accepted, decision.Rejected, decision.Reason))
                    return invalid;
            }

            return (Outcome.Reconciled, new List<Balance>(lines.Values));
        }
    }
}
