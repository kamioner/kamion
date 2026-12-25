using System;
using System.IO;
using Game.Core;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using UnityEngine;
using Gate = Game.Core.SaveVersionGate.Result;

namespace Game.Gameplay
{
    internal sealed class DeliveryResumeAdapter
    {
        readonly CompanyProfile.Store companies;
        readonly CompanyProfile profile;
        readonly VehicleBody truck;
        DeliveryRecovery.Binding terms;
        DeliveryFlow.Stage savedStage;
        string savedRegion;
        float nextSave;
        public decimal? AgreedPln => terms?.grosz / 100m;
        public OfferAcceptance Offers { get; }

        public DeliveryResumeAdapter(CompanyProfile.Store companies, VehicleBody truck)
        {
            this.companies = companies;
            profile = companies.ResolveForDispatch();
            this.truck = truck;
            Offers = new OfferAcceptance(companies, 0m); // WORKING_VALUE opening balance

        }

        public CompanyProfile Profile => profile;
        internal DeliveryRecovery.Binding Terms => terms;

        static DriveCheckpoint.Origin Origin(WorldStreamer ws) =>
            new DriveCheckpoint.Origin(ws.AnchorX, ws.AnchorY, ws.AnchorZ);

        public bool Read(out DriveCheckpoint point, out DeliveryFlow flow, out DeliveryRecovery.Binding binding)
        {
            return ReadCore(out point, out flow, out binding, null);
        }

        bool ReadCore(out DriveCheckpoint point, out DeliveryFlow flow, out DeliveryRecovery.Binding binding,
            FileStream dispatchLock)
        {
            var result = profile.Recovery.Inspect(profile.Id, out point, out flow, out binding, dispatchLock);
            if (result == Gate.Missing) return false;
            if (result != Gate.Allowed) throw new InvalidDataException("Stan kursu: " + result);
            return true;
        }

        public void Restore(WorldStreamer ws, DriveCheckpoint point, DeliveryFlow flow, DeliveryRecovery.Binding binding)
        {
            var trailer = truck.Trailer;
            if (!truck.Coupled || trailer == null || truck.Data?.name != binding.tractor ||
                trailer.Data?.name != binding.trailer || !point.TryRestore(Origin(ws), out var a, out var b))
                throw new InvalidDataException("Niezgodny zestaw lub pozycja.");
            if (flow.Current == DeliveryFlow.Stage.Unloaded || flow.Current == DeliveryFlow.Stage.Abandoned)
            {
                if (trailer.Preset != CargoPreset.Empty)
                    trailer.SetCargo(CargoPreset.Empty, truck.Model.MassProps.Mass, truck.Combination);
            }
            else
            {
                var aq = Quaternion.Euler(0, (float)point.tractor.yawDegrees, 0);
                var bq = Quaternion.Euler(0, (float)point.trailer.yawDegrees, 0);
                // P1-3a: if the player saved after uncoupling and driving away, release the jaw before
                // restoring separate tractor and trailer poses (WORKING_VALUE: 0.5 m kingpin gap).
                if (flow.Current == DeliveryFlow.Stage.AwaitingCoupling)
                {
                    Vector3 jaw = a + aq * truck.Model.Def.fifthWheel.position.ToUnity();
                    Vector3 pin = b + bq * trailer.Model.KingpinLocal.ToUnity();
                    Vector3 delta = jaw - pin;
                    delta.y = 0f;
                    if (delta.sqrMagnitude > 0.5f * 0.5f)
                        truck.ConnectTrailer(trailer, false);
                }
                truck.SetPose(a, aq);
                trailer.SetPose(b, bq);
                Physics.SyncTransforms();
            }
            Offers.Restore(flow, trailer.GetEntityId().ToString(), binding.preset);
            terms = binding;
            savedRegion = point.regionId;
            savedStage = flow.Current;
        }

        // Physics can cross a seam before the next GPS update. Keep the last consistent
        // checkpoint until the region and the tractor agree, including on menu exit.
        bool InRegion(WorldStreamer ws, string region)
        {
            int tile = ws.Graph.IndexOf(region);
            var position = truck.transform.position;
            return tile >= 0 && ws.Graph.Contains(tile, ws.AnchorX + position.x, ws.AnchorY + position.z);
        }

        public bool Confirm(WorldStreamer ws, string definition, string preset, int grosz, string region,
            Func<string, string> memoryRoute)
        {
            if (!InRegion(ws, region)) return false;
            // Serialize read + Accept + first save across sessions of this company.
            using var guard = new FileStream(Path.Combine(profile.DirectoryPath, "dispatch.lock"),
                FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            if (ReadCore(out _, out var existing, out _, guard) &&
                existing.Current != DeliveryFlow.Stage.Unloaded && existing.Current != DeliveryFlow.Stage.Abandoned)
                throw new InvalidDataException("Firma ma otwarty kurs.");
            var binding = new DeliveryRecovery.Binding
            {
                profile = profile.Id.ToString("N"), tractor = truck.Data?.name, trailer = truck.Trailer.Data?.name,
                definition = definition, preset = preset, grosz = grosz
            };
            if (!binding.Valid) throw new InvalidDataException("Brak danych zestawu lub stawki.");
            if (!Offers.TryConfirm(definition, truck.Trailer.GetEntityId().ToString(), preset, memoryRoute)) return false;
            terms = binding;
            if (!Save(ws, region, 0, true)) throw new InvalidDataException("Brak punktu startu.");
            return true;
        }

        public bool Abandon(out Guid abandonedId)
        {
            abandonedId = Guid.Empty;
            var flow = Offers.Active;
            if (flow == null || flow.Current == DeliveryFlow.Stage.Unloaded || flow.Current == DeliveryFlow.Stage.Abandoned)
                return false;
            using var guard = new FileStream(Path.Combine(profile.DirectoryPath, "dispatch.lock"),
                FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            if (!companies.TryAbandon(profile, flow.DeliveryId, out _)) return false;
            abandonedId = flow.DeliveryId;
            // The ledger is authoritative. Inspect promotes the last valid checkpoint even after a crash.
            // A second write here could fail after commit and prevent UI and manifest cleanup.
            flow.TryApply(abandonedId, long.MaxValue, DeliveryFlow.Event.Abandoned);
            Offers.MarkAbandoned();
            savedStage = flow.Current;
            return true;
        }

        // Only on opening the pause menu. A previous job's file (or a damaged one)
        // must never be reported as a save of the current delivery.
        public DateTime? LastCheckpoint()
        {
            if (terms == null || profile.Recovery.Restore(out _, out var saved) != Gate.Allowed ||
                saved.DeliveryId != Offers.Active?.DeliveryId) return null;
            var file = new FileInfo(Path.Combine(profile.DirectoryPath, DeliveryRecovery.FileName));
            return file.Exists ? file.LastWriteTime : (DateTime?)null;
        }

        public bool Save(WorldStreamer ws, string region, int leg, bool force)
        {
            var flow = Offers.Active;
            if (flow == null) return false;
            if (force) flow.FlushGps(profile.Ledger);
            if (!InRegion(ws, region))
            {
                var pos = truck.transform.position;
                int tile = ws.Graph.TileAt(ws.AnchorX + pos.x, ws.AnchorY + pos.z);
                if (tile < 0 || ws.Policy.IsUnavailable(tile)) return false;
                region = ws.Graph.Tiles[tile].id;
                leg = -1; // GPS has not switched yet.
            }
            if (!force && savedStage == flow.Current && savedRegion == region &&
                terms.offRoute == (leg < 0) && (leg < 0 || terms.leg == leg) && Time.unscaledTime < nextSave) return false;
            if (!force) flow.FlushGps(profile.Ledger);
            if (truck.Trailer == null || truck.Data?.name != terms.tractor ||
                truck.Trailer.Data?.name != terms.trailer || truck.Trailer.GetEntityId().ToString() != Offers.TrailerId)
                throw new InvalidDataException("Nie można zapisać zestawu.");
            var origin = Origin(ws);
            var trailer = truck.Trailer.transform;
            var point = new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, tripId = flow.DeliveryId.ToString("N"),
                regionId = region, roadId = flow.DefinitionId, nextRegionId = "",
                tractor = origin.Capture(truck.transform.position, truck.transform.eulerAngles.y),
                trailer = origin.Capture(trailer.position, trailer.eulerAngles.y)
            };
            terms.offRoute = leg < 0;
            if (leg >= 0) terms.leg = leg;
            if (profile.Recovery.AutoSave(point, flow, terms) != Gate.Allowed)
                throw new InvalidDataException("Odmowa nadpisania zapisu.");
            savedStage = flow.Current;
            savedRegion = region;
            nextSave = Time.unscaledTime + 30f; // WORKING_VALUE periodic checkpoint on the same tile.
            return true;
        }
    }
}
