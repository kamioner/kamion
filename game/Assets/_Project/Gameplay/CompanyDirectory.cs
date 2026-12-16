using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Build once before trip selection. IDs are exact, case-sensitive catalog keys.</summary>
    public sealed class CompanyDirectory
    {
        public const string Schema = "truck-sim-pl/company-directory/1";

        public sealed class Gate
        {
            public readonly string RegionId;
            public readonly string CompanyId;
            public readonly string GateId;
            public readonly string CompanyName;
            // WorldRegionRoot.ToUnity order: EPSG:2180 east, north and EVRF2007 height in metres.
            public readonly (double East, double North, double Height) GlobalPosition;

            public Gate(string regionId, string companyId, string gateId, string companyName,
                double east, double north, double height)
            {
                RegionId = RequireId(regionId, nameof(regionId));
                CompanyId = RequireId(companyId, nameof(companyId));
                GateId = RequireId(gateId, nameof(gateId));
                CompanyName = string.IsNullOrWhiteSpace(companyName) ? CompanyId : companyName;
                if (!Finite(east) || !Finite(north) || !Finite(height))
                    throw new FormatException($"Invalid global position for {regionId}/{companyId}/{gateId}");
                GlobalPosition = (east, north, height);
            }

            static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

            static string RequireId(string value, string field)
            {
                if (string.IsNullOrWhiteSpace(value) || value != value.Trim())
                    throw new FormatException($"Invalid gate field: {field}");
                return value;
            }
        }

        readonly Dictionary<(string Region, string Company, string Gate), Gate> gates = new();

        public int Count => gates.Count;

        // Archived visits remain searchable even when their region packs are gone.
        public static bool MatchesRoute(DeliveryReceipt receipt, Guid profileId, IReadOnlyList<string> regionIds)
        {
            if (regionIds == null) throw new ArgumentNullException(nameof(regionIds));
            var visits = receipt.Visits;
            if (receipt.ProfileId != profileId || visits.Count == 0 || visits.Count != regionIds.Count)
                return false;
            for (int i = 0; i < visits.Count; i++)
                if (visits[i].RegionId != regionIds[i]) return false;
            return true;
        }

        public CompanyDirectory(string schema, IEnumerable<Gate> entries)
        {
            if (schema != Schema) throw new FormatException($"Unsupported company directory schema: {schema}");
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            foreach (var gate in entries)
            {
                if (gate == null) throw new FormatException("Missing company gate");
                if (!gates.TryAdd((gate.RegionId, gate.CompanyId, gate.GateId), gate))
                    throw new FormatException($"Duplicate gate: {gate.RegionId}/{gate.CompanyId}/{gate.GateId}");
            }
            if (Count == 0) throw new FormatException("Empty company directory");
        }

        public bool TryGetGate(string regionId, string companyId, string gateId, out Gate gate) =>
            gates.TryGetValue((regionId, companyId, gateId), out gate);

        // WORKING_VALUE: fictional entrances for isolated trips, not surveyed locations.
        public static CompanyDirectory CreateBialystokSample() => new CompanyDirectory(Schema, new[]
        {
            new Gate("bialystok-industrial-c", "sklad-leszczyny", "1", "Skład Leszczyny",
                773120.125, 619410.375, 141.25),
            new Gate("bialystok-industrial-c", "chlodnia-olszynki", "1", "Chłodnia Olszynki",
                773362.625, 619216.875, 142.5)
        });
    }
}
