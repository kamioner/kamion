using System;


namespace Game.Gameplay
{
    /// <summary>One map selection per offer scan. Called synchronously on the Unity main thread.</summary>
    public sealed class OfferAcceptance
    {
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

        public void Begin(string trailerId) => pendingTrailerId = trailerId;
        public void Cancel() => pendingTrailerId = null;

        public bool TryConfirm(string definitionId, string trailerId, string cargoPreset)
        {
            if (string.IsNullOrWhiteSpace(pendingTrailerId) || pendingTrailerId != trailerId ||
                string.IsNullOrWhiteSpace(definitionId) || string.IsNullOrWhiteSpace(cargoPreset) ||
                (Active != null && Active.Current != DeliveryFlow.Stage.Unloaded))
                return false;

            // Keep the attempt available if the profile is temporarily locked.
            Guid id = ledger.Accept(definitionId, openingBalance);
            Cancel();
            Active = new DeliveryFlow(id, definitionId);
            TrailerId = trailerId;
            CargoPreset = cargoPreset;
            return true;
        }
    }
}
