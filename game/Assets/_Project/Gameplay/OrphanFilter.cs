using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Rebuild for each report or skin, passing the outgoing list as previous.</summary>
    public sealed class OrphanFilter
    {
        readonly PaidClients report;
        public string ProfileId { get; }
        // Null means all orphans. An empty result never changes the selection.
        public string DefinitionId { get; private set; }
        public IReadOnlyList<DeliveryLedger.Delivery> Rows { get; private set; }

        public OrphanFilter(string profileId, PaidClients report, OrphanFilter previous = null)
        {
            if (string.IsNullOrWhiteSpace(profileId))
                throw new ArgumentException("Missing profile ID.", nameof(profileId));

            ProfileId = profileId;
            this.report = report ?? throw new ArgumentNullException(nameof(report));
            if (previous?.DefinitionId != null &&
                string.Equals(previous.ProfileId, profileId, StringComparison.Ordinal))
                Select(previous.DefinitionId);
            else
                Clear();
        }

        public void Select(string definitionId)
        {
            if (string.IsNullOrWhiteSpace(definitionId))
                throw new ArgumentException("Missing delivery definition.", nameof(definitionId));

            Rows = report.OrphansForDefinition(definitionId);
            DefinitionId = definitionId;
        }

        public void Clear()
        {
            Rows = report.Orphans;
            DefinitionId = null;
        }
    }
}
