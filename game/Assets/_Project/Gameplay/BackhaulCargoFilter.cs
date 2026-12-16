using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BackhaulCargoFilter
    {
        /// <summary>Groups distinct return IDs in Find order. Missing requirements mean unknown cargo.</summary>
        public static (IReadOnlyList<string> Compatible, IReadOnlyList<string> Incompatible,
            IReadOnlyList<string> Unknown) Find(BackhaulIndex index, string deliveryCompanyId,
            string baseCompanyId, IReadOnlyDictionary<string, CargoFit.Feature?> requirements,
            CargoFit.Feature? declared)
        {
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (requirements == null) throw new ArgumentNullException(nameof(requirements));

            var ids = index.Find(deliveryCompanyId, baseCompanyId);
            // The caller's dictionary may use a case-insensitive comparer.
            var byId = new Dictionary<string, CargoFit.Feature?>(StringComparer.Ordinal);
            foreach (var id in ids) byId[id] = null;
            foreach (var pair in requirements)
                if (byId.ContainsKey(pair.Key)) byId[pair.Key] = pair.Value;

            var compatible = new List<string>();
            var incompatible = new List<string>();
            var unknown = new List<string>();
            foreach (var id in ids)
            {
                if (!byId.TryGetValue(id, out var required)) continue;
                byId.Remove(id);
                switch (CargoFit.Check(required, declared).Status)
                {
                    case CargoFit.Verdict.Compatible: compatible.Add(id); break;
                    case CargoFit.Verdict.Incompatible: incompatible.Add(id); break;
                    default: unknown.Add(id); break;
                }
            }
            return (compatible.AsReadOnly(), incompatible.AsReadOnly(), unknown.AsReadOnly());
        }
    }
}
