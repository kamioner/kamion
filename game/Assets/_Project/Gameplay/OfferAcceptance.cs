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
        public void Cancel() => pendingTrailerId = null;

        public bool TryConfirm(string definitionId, string trailerId, string cargoPreset)
        {
            if (string.IsNullOrWhiteSpace(pendingTrailerId) || pendingTrailerId != trailerId ||
                string.IsNullOrWhiteSpace(definitionId) || string.IsNullOrWhiteSpace(cargoPreset) ||
                (Active != null && Active.Current != DeliveryFlow.Stage.Unloaded))
                return false;

            // Keep the attempt available if the profile is temporarily locked.
            Guid id;
            if (store == null) id = ledger.Accept(definitionId, openingBalance);
            else
            {
                if (!store.TryDispatch(scanned, definitionId, openingBalance, out id)) return false;
                Profile = scanned;
            }
            Cancel();
            Active = new DeliveryFlow(id, definitionId);
            TrailerId = trailerId;
            CargoPreset = cargoPreset;
            return true;
        }
    }
}
