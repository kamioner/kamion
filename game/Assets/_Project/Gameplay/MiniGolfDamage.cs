using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfDamage
    {
        public readonly struct Defect
        {
            public readonly string Id;
            public readonly string Type;

            public Defect(string id, string type) => (Id, Type) = (id, type);
        }

        public sealed class Protocol
        {
            public string PanelId { get; }
            public IReadOnlyList<Defect> Defects { get; }

            public Protocol(string panelId, IReadOnlyList<Defect> defects)
            {
                PanelId = panelId;
                Defects = defects;
            }
        }

        public readonly struct Rate
        {
            public readonly string Type;
            public readonly long Grosze;

            public Rate(string type, long grosze) => (Type, Grosze) = (type, grosze);
        }

        public enum Status { Priced, InvalidData, MissingProtocol, MissingRate }

        public sealed class Assessment
        {
            public Status State { get; }
            public long? ChargeGrosze { get; }
            public IReadOnlyList<string> NewIds { get; }

            internal Assessment(Status state, long? charge = null, List<string> ids = null)
            {
                State = state;
                ChargeGrosze = charge;
                NewIds = ids == null ? Array.Empty<string>() : ids.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Assessment Result) Evaluate(
            CargoFit.Feature? declared, Protocol issued, Protocol returned,
            IReadOnlyList<Rate> rates, long limitGrosze)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);
            if (issued == null || returned == null)
                return (verdict, new Assessment(Status.MissingProtocol));

            if (rates == null || limitGrosze < 0 || !ValidId(issued.PanelId) ||
                issued.PanelId != returned.PanelId ||
                !TryIndex(issued.Defects, out var before) ||
                !TryIndex(returned.Defects, out var after))
                return (verdict, new Assessment(Status.InvalidData));

            var prices = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var rate in rates)
            {
                if (!ValidId(rate.Type) || rate.Grosze < 0 || !prices.TryAdd(rate.Type, rate.Grosze))
                    return (verdict, new Assessment(Status.InvalidData));
            }

            var ids = new List<string>();
            foreach (var id in after.Keys)
                if (!before.ContainsKey(id))
                    ids.Add(id);
            ids.Sort(StringComparer.Ordinal);

            long charge = 0;
            foreach (var id in ids)
            {
                // Check every rate even after reaching the cap. Bound each addition before summing.
                if (!prices.TryGetValue(after[id], out long price))
                    return (verdict, new Assessment(Status.MissingRate));
                charge += Math.Min(price, limitGrosze - charge);
            }
            return (verdict, new Assessment(Status.Priced, charge, ids));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static bool TryIndex(IReadOnlyList<Defect> defects, out Dictionary<string, string> index)
        {
            index = new Dictionary<string, string>(StringComparer.Ordinal);
            if (defects == null)
                return false;
            foreach (var defect in defects)
                if (!ValidId(defect.Id) || !ValidId(defect.Type) || !index.TryAdd(defect.Id, defect.Type))
                    return false;
            return true;
        }
    }
}
