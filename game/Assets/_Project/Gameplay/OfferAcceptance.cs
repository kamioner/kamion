using System;


namespace Game.Gameplay
{
    /// <summary>One map selection per offer scan. Called synchronously on the Unity main thread.</summary>
    public sealed class OfferAcceptance
    {
        readonly CompanyProfile.Store store;
        CompanyProfile scanned;
        public CompanyProfile Profile { get; private set; }

        public OfferAcceptance(CompanyProfile.Store store, decimal openingBalance)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.openingBalance = openingBalance;
        }

        readonly DeliveryLedger ledger;
        readonly decimal openingBalance;
        string pendingTrailerId;

        public DeliveryFlow Active { get; private set; }
        public string TrailerId { get; private set; }
        public string CargoPreset { get; private set; }

        public OfferAcceptance(DeliveryLedger ledger, decimal openingBalance)
        {
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.openingBalance = openingBalance;
        }

        public void Begin(string trailerId)
        {
            scanned = store?.Active;
            pendingTrailerId = trailerId;
        }
        // Trailer entity IDs only live for one session. The adapter verifies both
        // vehicle assets before binding the current physical instance.
        internal void Restore(DeliveryFlow flow, string trailerId, string preset)
        {
            Cancel();
            Profile = store?.Active;
            Active = flow;
            bool done = flow.Current == DeliveryFlow.Stage.Unloaded || flow.Current == DeliveryFlow.Stage.Abandoned;
            TrailerId = done ? null : trailerId;
            CargoPreset = done ? null : preset;
        }

        public void Cancel() => pendingTrailerId = null;

        public bool TryConfirm(string definitionId, string trailerId, string cargoPreset,
            Func<string, string> memoryRoute = null)
        {
            if (string.IsNullOrWhiteSpace(pendingTrailerId) || pendingTrailerId != trailerId ||
                string.IsNullOrWhiteSpace(definitionId) || string.IsNullOrWhiteSpace(cargoPreset) ||
                (Active != null && Active.Current != DeliveryFlow.Stage.Unloaded && Active.Current != DeliveryFlow.Stage.Abandoned))
                return false;

            // Keep the attempt available if the profile is temporarily locked.
            Guid id;
            if (store == null) id = ledger.Accept(definitionId, openingBalance, memoryRoute);
            else
            {
                if (!store.TryDispatch(scanned, definitionId, openingBalance, out id, memoryRoute)) return false;
                Profile = scanned;
            }
            Cancel();
            Active = new DeliveryFlow(id, definitionId, memoryRoute == null ? null : DeliveryLedger.MemoryBonusGrosz);
            TrailerId = trailerId;
            CargoPreset = cargoPreset;
            return true;
        }

        public void MarkAbandoned()
        {
            Cancel();
            TrailerId = null;
            CargoPreset = null;
        }
    }
}
