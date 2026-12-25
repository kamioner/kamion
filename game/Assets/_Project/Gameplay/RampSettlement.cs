using System;
using Game.Vehicle.Runtime;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>One instance per accepted delivery. Invoke on explicit confirmation on the main thread.</summary>
    public sealed class RampSettlement
    {
        public readonly struct Receipt
        {
            public DeliveryReceipt Entry { get; }
            public Guid DeliveryId => Entry.DeliveryId;
            public string ClientId { get; }
            public double SimulationSeconds { get; }

            internal Receipt(DeliveryReceipt entry, string client, double seconds)
            {
                Entry = entry;
                ClientId = client;
                SimulationSeconds = seconds;
            }
        }

        readonly DeliveryLedger ledger;
        readonly NavStreamFollower navigation;
        readonly VehicleBody truck;
        readonly TrailerPickup pickup;
        readonly ManifestLoad manifest;
        readonly DeliveryFlow flow;
        readonly string dockId, clientId;
        readonly decimal paymentPln;
        public Receipt? PaidReceipt { get; private set; }

        public RampSettlement(DeliveryLedger ledger, NavStreamFollower navigation, VehicleBody truck,
            string dockId, string clientId, decimal paymentPln)
        {
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.navigation = navigation;
            this.truck = truck;
            pickup = navigation.GetComponent<TrailerPickup>();
            manifest = navigation.GetComponent<ManifestLoad>();
            flow = navigation.Offers?.Active ?? throw new InvalidOperationException("No active delivery.");
            if (string.IsNullOrWhiteSpace(dockId)) throw new ArgumentException(nameof(dockId));
            if (string.IsNullOrWhiteSpace(clientId)) throw new ArgumentException(nameof(clientId));
            if (paymentPln < 0) throw new ArgumentOutOfRangeException(nameof(paymentPln));
            this.dockId = dockId;
            this.clientId = clientId;
            this.paymentPln = paymentPln;
        }

        // WORKING_VALUE: same residual motion limits as ManifestLoad.Parked (m/s, rad/s).
        static bool Still(Rigidbody body) =>
            body.linearVelocity.sqrMagnitude <= 0.01f * 0.01f &&
            body.angularVelocity.sqrMagnitude <= 0.01f * 0.01f;

        public UnloadGate.Result Evaluate(string observedDock, DockEnvelope.Footprint dock,
            DockEnvelope.Footprint trailer, double tolerance)
        {
            var attached = truck.Trailer;
            return UnloadGate.Evaluate(observedDock == dockId, DockEnvelope.Fits(dock, trailer, tolerance),
                attached != null && Still(truck.Body) && Still(attached.Body), truck.Input.ParkingBrake);
        }

        public bool CanConfirm(string observedDock, DockEnvelope.Footprint dock,
            DockEnvelope.Footprint trailer, double tolerance)
        {
            var offers = navigation.Offers;
            var attached = truck.Trailer;
            return offers?.Active == flow && manifest != null && manifest.LoadedId == flow.DeliveryId &&
                pickup != null && pickup.Ready && attached != null && truck.Coupled &&
                truck.Combination.Trailer == attached.Model &&
                ((attached.Preset == CargoPreset.Cargo24t && offers.CargoPreset == nameof(CargoPreset.Cargo24t)) ||
                 (attached.Preset == CargoPreset.Gross40t && offers.CargoPreset == nameof(CargoPreset.Gross40t))) &&
                (flow.Current == DeliveryFlow.Stage.Driving || flow.Current == DeliveryFlow.Stage.AtDock) &&
                Evaluate(observedDock, dock, trailer, tolerance) == UnloadGate.Result.Ready &&
                offers.TrailerId == attached.GetEntityId().ToString();
        }

        // Supply fresh footprints in the same frame. A null result means the cargo was not released.
        public Receipt? Confirm(string observedDock, DockEnvelope.Footprint dock,
            DockEnvelope.Footprint trailer, double tolerance, double simulationSeconds,
            Action<Receipt> afterPayment = null)
        {
            var offers = navigation.Offers;
            var id = flow.DeliveryId;
            if (offers?.Active != flow || manifest == null || pickup == null || manifest.LoadedId != id || !(simulationSeconds >= 0) ||
                double.IsInfinity(simulationSeconds)) return null;

            pickup.Observe(offers);
            if (!CanConfirm(observedDock, dock, trailer, tolerance)) return null;

            if (flow.Current == DeliveryFlow.Stage.Driving)
                flow.TryApply(id, pickup.NextSequence(), DeliveryFlow.Event.DockReached);
            if (flow.Current != DeliveryFlow.Stage.AtDock) return null;

            if (!PaidReceipt.HasValue)
            {
                navigation.SaveAtDock();
                var result = ledger.ConfirmUnload(id, paymentPln, flow.BonusGrosz == 0);
                if (result == DeliveryLedger.Result.UnknownDelivery) return null;
                var entry = DeliveryReceipt.Find(ledger.Read(), id);
                if (entry.State != DeliveryReceipt.Status.Paid) return null;
                PaidReceipt = new Receipt(entry, clientId, simulationSeconds);
                navigation.PaymentRecorded();
                if (result == DeliveryLedger.Result.Paid) afterPayment?.Invoke(PaidReceipt.Value);
            }

            return FinishPaidUnload();
        }

        // Payment is final. Retry only the physical release, with the original manifest checks.
        internal Receipt? FinishPaidUnload()
        {
            if (!PaidReceipt.HasValue || navigation.Offers?.Active != flow) return null;
            var offers = navigation.Offers;
            var id = flow.DeliveryId;
            pickup.Observe(offers);
            // Detaching after payment resets the stage. Only the original manifest can finish.
            if (flow.Current == DeliveryFlow.Stage.Driving && pickup.Ready && manifest.Matches(offers, truck.Trailer))
                flow.TryApply(id, pickup.NextSequence(), DeliveryFlow.Event.DockReached);
            if (flow.Current != DeliveryFlow.Stage.AtDock || !manifest.TryUnload(id)) return null;
            flow.TryApply(id, pickup.NextSequence(), DeliveryFlow.Event.UnloadConfirmed);
            pickup.Observe(offers);
            // The board uses the current GPS trip to guard against a second acceptance.
            var nav = navigation.nav;
            if (flow.Current == DeliveryFlow.Stage.Unloaded && nav != null &&
                nav.Trip != null && nav.Trip.Strict && nav.Trip.Id == flow.DefinitionId)
                nav.EndTrip(false);
            return PaidReceipt;
        }
    }
}
