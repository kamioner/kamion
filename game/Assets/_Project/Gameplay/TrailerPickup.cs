using System;
using Game.Vehicle.Runtime;
using UnityEngine;

namespace Game.Gameplay
{
    // Sample after the tractor has advanced the fifth wheel.
    [DefaultExecutionOrder(100)]
    public sealed class TrailerPickup : MonoBehaviour
    {
        VehicleBody tractor;
        NavStreamFollower navigation;
        DeliveryFlow flow;
        ManifestLoad manifest;
        internal void Bind(ManifestLoad load) => manifest = load;
        internal bool ReadyFor(DeliveryFlow active) => Ready && flow == active &&
            (flow.Current == DeliveryFlow.Stage.Driving || flow.Current == DeliveryFlow.Stage.AtDock);
        // Observe refreshes the ID on each trailer change. Never format it for every frame at the ramp.
        internal bool IsObserved(TrailerBody trailer, string requiredId) =>
            ReferenceEquals(observed, trailer) && observedId != null && observedId == requiredId;
        TrailerBody observed;
        string observedId;
        long sequence;

        public bool Ready { get; private set; }
        public event Action<Guid, bool> ReadinessChanged;

        public void Initialize(VehicleBody vehicle, NavStreamFollower follower)
        {
            tractor = vehicle;
            navigation = follower;
        }

        void FixedUpdate() => Observe(navigation != null ? navigation.Offers : null);

        // Other stage events on this flow must use the same increasing sequence.
        public long NextSequence() => ++sequence;

        public void Observe(OfferAcceptance offers)
        {
            if (flow != offers?.Active)
            {
                SetReady(false);
                flow = offers?.Active;
                sequence = 0;
            }
            if (flow == null) return;

            var trailer = tractor != null ? tractor.Trailer : null;
            if (!ReferenceEquals(observed, trailer))
            {
                observed = trailer;
                observedId = trailer != null ? trailer.GetEntityId().ToString() : null;
            }

            bool match = TrailerMatch.IsReady(offers.TrailerId, observedId,
                trailer != null && tractor.Coupled && tractor.Combination.Trailer == trailer.Model);
            if (match && manifest != null && manifest.LoadedId != Guid.Empty)
                match = manifest.Matches(offers, trailer);
            if (match && flow.Current == DeliveryFlow.Stage.AwaitingCoupling)
                flow.TryApply(flow.DeliveryId, NextSequence(), DeliveryFlow.Event.Coupled);
            else if (!match && (flow.Current == DeliveryFlow.Stage.Driving || flow.Current == DeliveryFlow.Stage.AtDock))
                flow.TryApply(flow.DeliveryId, NextSequence(), DeliveryFlow.Event.Detached);

            SetReady(match && (flow.Current == DeliveryFlow.Stage.Driving || flow.Current == DeliveryFlow.Stage.AtDock));
        }

        void SetReady(bool value)
        {
            if (Ready == value) return;
            Ready = value;
            ReadinessChanged?.Invoke(flow.DeliveryId, value);
        }
    }
}
