using System;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>One pump in world space. Pass the filler position, not the truck pivot.</summary>
    public sealed class FuelStation
    {
        readonly Vector3 nozzle;
        readonly float reach;
        readonly FuelLedger fuel;
        readonly DeliveryLedger deliveries;

        public FuelStation(Vector3 nozzle, float reachMetres, FuelLedger fuel, DeliveryLedger deliveries)
        {
            if (!(reachMetres > 0 && reachMetres < float.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(reachMetres));
            this.nozzle = nozzle;
            reach = reachMetres;
            this.fuel = fuel ?? throw new ArgumentNullException(nameof(fuel));
            this.deliveries = deliveries ?? throw new ArgumentNullException(nameof(deliveries));
        }

        // FuelLedger returns the original receipt on retry. Serialize the check and
        // purchase across pumps in this game process so only the first call fills.
        static readonly object PurchaseGate = new object();

        public FuelLedger.Receipt TryRefuel(DeliveryFlow course, Guid receiptId, long simulationSeconds,
            Vector3 filler, bool engineRunning, double capacityLitres, ref double tankLitres, double requestedLitres)
        {
            if (engineRunning || !(Vector3.Distance(nozzle, filler) <= reach)
                || course == null || course.Current != DeliveryFlow.Stage.Driving
                || receiptId == Guid.Empty || simulationSeconds < 0)
                return null;

            lock (PurchaseGate)
            {
                var fill = RefuelVolume.Calculate(capacityLitres, tankLitres, requestedLitres);
                if (!(fill.FinalLitres > tankLitres)) return null;

                var delivery = DeliveryReceipt.Find(deliveries.Read(), course.DeliveryId);
                if (delivery.State != DeliveryReceipt.Status.Pending) return null;
                foreach (var previous in fuel.Read().Costs)
                    if (previous.ReceiptId == receiptId) return null;

                var receipt = fuel.Purchase(receiptId, course.DeliveryId, simulationSeconds,
                    capacityLitres, tankLitres, requestedLitres);
                if (receipt != null) tankLitres = fill.FinalLitres;
                return receipt;
            }
        }
    }
}
