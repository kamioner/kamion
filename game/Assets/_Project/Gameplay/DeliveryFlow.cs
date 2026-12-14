using System;

namespace Game.Gameplay
{
    /// <summary>One instance per acceptance. Use the GUID returned by DeliveryLedger.Accept.</summary>
    public sealed class DeliveryFlow
    {
        public enum Stage { AwaitingCoupling, Driving, AtDock, Unloaded }
        public enum Event { Coupled, Detached, DockReached, UnloadConfirmed }

        public Guid DeliveryId { get; }
        public string DefinitionId { get; }
        public Stage Current { get; private set; } = Stage.AwaitingCoupling;
        long lastSequence = -1;

        public DeliveryFlow(Guid deliveryId, string definitionId)
        {
            if (deliveryId == Guid.Empty) throw new ArgumentException("Missing delivery ID.", nameof(deliveryId));
            if (string.IsNullOrWhiteSpace(definitionId))
                throw new ArgumentException("Missing definition ID.", nameof(definitionId));

            DeliveryId = deliveryId;
            DefinitionId = definitionId;
        }

        /// <summary>
        /// Supply events in increasing sequence order starting at zero or higher.
        /// Retries keep their original sequence. Returns true only for a stage change.
        /// </summary>
        public bool TryApply(Guid deliveryId, long sequence, Event action)
        {
            return TryObserve(deliveryId, sequence) && Advance(action);
        }

        bool TryObserve(Guid deliveryId, long sequence)
        {
            if (deliveryId != DeliveryId || sequence <= lastSequence || Current == Stage.Unloaded)
                return false;

            // Consume even premature observations so replay cannot unlock a later stage.
            lastSequence = sequence;
            return true;
        }

        bool Advance(Event action)
        {
            switch (action)
            {
                case Event.Coupled when Current == Stage.AwaitingCoupling:
                    Current = Stage.Driving;
                    return true;
                case Event.Detached when Current == Stage.Driving || Current == Stage.AtDock:
                    Current = Stage.AwaitingCoupling;
                    return true;
                case Event.DockReached when Current == Stage.Driving:
                    Current = Stage.AtDock;
                    return true;
                case Event.UnloadConfirmed when Current == Stage.AtDock:
                    Current = Stage.Unloaded;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>One accepted pallet shipment. Bind confirmUnload to the profile's DeliveryLedger.</summary>
        public sealed class ColdChain
        {
            readonly DeliveryFlow flow;
            readonly CompanyDirectory directory;
            readonly CompanyDirectory.Gate sender, warehouse;
            readonly string refrigeratedTrailerId;
            readonly decimal paymentPln;
            readonly Func<Guid, decimal, DeliveryLedger.Result> confirmUnload;

            public Stage Current => flow.Current;

            public ColdChain(Guid deliveryId, string definitionId, CompanyDirectory directory,
                CompanyDirectory.Gate sender, CompanyDirectory.Gate warehouse, string refrigeratedTrailerId,
                decimal paymentPln, Func<Guid, decimal, DeliveryLedger.Result> confirmUnload)
            {
                flow = new DeliveryFlow(deliveryId, definitionId);
                this.directory = directory ?? throw new ArgumentNullException(nameof(directory));
                this.sender = Resolve(sender);
                this.warehouse = Resolve(warehouse);
                if (this.sender == this.warehouse || string.IsNullOrWhiteSpace(refrigeratedTrailerId))
                    throw new ArgumentException("Distinct docks and a refrigerated trailer are required.");
                this.refrigeratedTrailerId = refrigeratedTrailerId;
                this.paymentPln = paymentPln;
                this.confirmUnload = confirmUnload ?? throw new ArgumentNullException(nameof(confirmUnload));
            }

            CompanyDirectory.Gate Resolve(CompanyDirectory.Gate gate)
            {
                if (gate == null || !directory.TryGetGate(gate.RegionId, gate.CompanyId, gate.GateId, out var entry))
                    throw new ArgumentException("Unknown contract dock.", nameof(gate));
                return entry;
            }

            public bool TryTransfer(Guid deliveryId, long sequence, string regionId, string companyId,
                string gateId, string trailerId, bool coupled, DockModes.Operation operation,
                DockModes.Cargo cargo, DockModes.Dock dock)
            {
                if (!flow.TryObserve(deliveryId, sequence) ||
                    !TrailerMatch.IsReady(refrigeratedTrailerId, trailerId, coupled) ||
                    !directory.TryGetGate(regionId, companyId, gateId, out var place) ||
                    cargo != DockModes.Cargo.ChilledPallets || dock != DockModes.Dock.Ramp)
                    return false;

                // Reuse the dispatch mode only. Its place ID belongs to the Zambrow sample.
                if (Current == Stage.AwaitingCoupling)
                    return place == sender && operation == DockModes.Operation.Dispatch &&
                        DockModes.TryResolve(operation, cargo, dock, out _, out var direction) &&
                        direction == DockModes.Flow.Outbound && flow.Advance(Event.Coupled);

                if (place != warehouse || operation != DockModes.Operation.Receive)
                    return false;

                if (Current == Stage.Driving) flow.Advance(Event.DockReached);
                var result = confirmUnload(deliveryId, paymentPln);
                return (result == DeliveryLedger.Result.Paid || result == DeliveryLedger.Result.AlreadyPaid)
                    && flow.Advance(Event.UnloadConfirmed);
            }
        }
    }
}
