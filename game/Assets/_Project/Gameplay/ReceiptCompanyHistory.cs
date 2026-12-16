using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Capture once when issuing a receipt, never when reopening it.
    /// A future save adapter can persist Export(profileId) alongside the ledger
    /// and Restore it on load. Use Empty for saves without this history.
    /// </summary>
    public sealed class ReceiptCompanyHistory
    {
        public readonly struct Entry
        {
            public Guid ProfileId { get; }
            public Guid DeliveryId { get; }
            public string CompanyName { get; }

            public Entry(Guid profileId, Guid deliveryId, string companyName)
            {
                if (profileId == Guid.Empty) throw new ArgumentException("Missing profile ID.", nameof(profileId));
                if (deliveryId == Guid.Empty) throw new ArgumentException("Missing delivery ID.", nameof(deliveryId));
                if (string.IsNullOrWhiteSpace(companyName))
                    throw new ArgumentException("Missing company name.", nameof(companyName));

                ProfileId = profileId;
                DeliveryId = deliveryId;
                CompanyName = companyName;
            }
        }

        public static ReceiptCompanyHistory Empty { get; } = new ReceiptCompanyHistory(new List<Entry>());

        readonly List<Entry> entries;

        ReceiptCompanyHistory(List<Entry> entries) => this.entries = entries;

        public ReceiptCompanyHistory Issue(Guid profileId, Guid deliveryId, string companyName)
        {
            var entry = new Entry(profileId, deliveryId, companyName);
            string existing = Find(profileId, deliveryId);
            if (existing == companyName) return this;
            if (existing != null) throw new InvalidOperationException("Conflicting company on receipt.");

            return new ReceiptCompanyHistory(new List<Entry>(entries) { entry });
        }

        public string Find(Guid profileId, Guid deliveryId)
        {
            foreach (var entry in entries)
                if (entry.ProfileId == profileId && entry.DeliveryId == deliveryId)
                    return entry.CompanyName;
            return null;
        }

        public string DisplayName(Guid profileId, Guid deliveryId) =>
            Find(profileId, deliveryId) ?? "brak danych";

        public Entry[] Export(Guid profileId) =>
            entries.FindAll(entry => entry.ProfileId == profileId).ToArray();

        public static ReceiptCompanyHistory Restore(Guid profileId, IEnumerable<Entry> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (profileId == Guid.Empty) throw new ArgumentException("Missing profile ID.", nameof(profileId));

            var restored = new List<Entry>();
            var names = new Dictionary<Guid, string>();
            foreach (var entry in source)
            {
                if (entry.ProfileId != profileId)
                    throw new ArgumentException("Receipt belongs to another profile.", nameof(source));
                if (names.TryGetValue(entry.DeliveryId, out string name))
                {
                    if (name != entry.CompanyName)
                        throw new InvalidOperationException("Conflicting company on receipt.");
                    continue;
                }
                names.Add(entry.DeliveryId, entry.CompanyName);
                restored.Add(entry);
            }
            return new ReceiptCompanyHistory(restored);
        }
    }
}
