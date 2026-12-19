using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Computes gross weight per rack, total vehicle load, and signed payload reserve (in grams)
    /// for a palletized pottery kiln run. Empty racks and empty trays still load the vehicle.
    /// Zero reserve means the load fits the vehicle payload limit.
    /// </summary>
    public static class PotteryRunWeight
    {
        public readonly struct Rack
        {
            public readonly string Id;
            public readonly long TareGrams;

            public Rack(string id, long tareGrams)
            {
                Id = id;
                TareGrams = tareGrams;
            }
        }

        public readonly struct Tray
        {
            public readonly string Id;
            public readonly string RackId;
            public readonly long TareGrams;

            public Tray(string id, string rackId, long tareGrams)
            {
                Id = id;
                RackId = rackId;
                TareGrams = tareGrams;
            }
        }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string TrayId;
            public readonly long PieceCount;
            public readonly long PieceWeightGrams;

            public Batch(string id, string trayId, long pieceCount, long pieceWeightGrams)
            {
                Id = id;
                TrayId = trayId;
                PieceCount = pieceCount;
                PieceWeightGrams = pieceWeightGrams;
            }
        }

        public readonly struct RackWeight
        {
            public readonly string RackId;
            public readonly long RackTareGrams;
            public readonly long TraysTareGrams;
            public readonly long PiecesMassGrams;
            public readonly long GrossGrams;
            public readonly int TrayCount;
            public readonly int BatchCount;

            internal RackWeight(
                string rackId,
                long rackTareGrams,
                long traysTareGrams,
                long piecesMassGrams,
                long grossGrams,
                int trayCount,
                int batchCount)
            {
                RackId = rackId;
                RackTareGrams = rackTareGrams;
                TraysTareGrams = traysTareGrams;
                PiecesMassGrams = piecesMassGrams;
                GrossGrams = grossGrams;
                TrayCount = trayCount;
                BatchCount = batchCount;
            }
        }

        public sealed class Result
        {
            public readonly long TotalRackTareGrams;
            public readonly long TotalTrayTareGrams;
            public readonly long TotalPiecesMassGrams;
            public readonly long TotalGrossGrams;
            public readonly long VehiclePayloadGrams;
            public readonly long ReserveGrams;
            public readonly bool FitsVehicle;
            public readonly IReadOnlyList<RackWeight> Racks;

            internal Result(
                long totalRackTareGrams,
                long totalTrayTareGrams,
                long totalPiecesMassGrams,
                long totalGrossGrams,
                long vehiclePayloadGrams,
                long reserveGrams,
                bool fitsVehicle,
                List<RackWeight> racks)
            {
                TotalRackTareGrams = totalRackTareGrams;
                TotalTrayTareGrams = totalTrayTareGrams;
                TotalPiecesMassGrams = totalPiecesMassGrams;
                TotalGrossGrams = totalGrossGrams;
                VehiclePayloadGrams = vehiclePayloadGrams;
                ReserveGrams = reserveGrams;
                FitsVehicle = fitsVehicle;
                Racks = racks.AsReadOnly();
            }
        }

        public readonly struct Evaluation
        {
            public readonly CargoFit.Verdict Status;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Result Output;

            internal Evaluation(
                CargoFit.Verdict status,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Result output)
            {
                Status = status;
                MissingFeatures = missingFeatures;
                Output = output;
            }
        }

        private sealed class RackAccumulator
        {
            public readonly string RackId;
            public readonly long RackTareGrams;
            public long TraysTareGrams;
            public long PiecesMassGrams;
            public int TrayCount;
            public int BatchCount;

            public RackAccumulator(string rackId, long rackTareGrams)
            {
                RackId = rackId;
                RackTareGrams = rackTareGrams;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        /// <summary>
        /// Sums rack tares, tray tares, and pottery piece masses from assigned batches.
        /// Calls <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/> before validation;
        /// returns the verdict without a result when status is Unknown or Incompatible.
        /// Negative <see cref="Result.ReserveGrams"/> denotes an overloaded (infeasible) run,
        /// distinct from invalid input exceptions. Does not mutate input collections.
        /// </summary>
        public static Evaluation Evaluate(
            CargoFit.Feature? declared,
            long vehiclePayloadGrams,
            IReadOnlyList<Rack> racks,
            IReadOnlyList<Tray> trays,
            IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Evaluation(fit.Status, fit.Missing, null);

            if (racks == null) throw new ArgumentNullException(nameof(racks));
            if (trays == null) throw new ArgumentNullException(nameof(trays));
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (vehiclePayloadGrams < 0)
                throw new ArgumentOutOfRangeException(nameof(vehiclePayloadGrams), "Vehicle payload must be non-negative.");

            var rackMap = new Dictionary<string, RackAccumulator>(racks.Count, StringComparer.Ordinal);
            var orderedRackIds = new List<string>(racks.Count);
            for (int i = 0; i < racks.Count; i++)
            {
                Rack rack = racks[i];
                if (!IsValidId(rack.Id))
                    throw new ArgumentException("Rack ID must be non-blank and trimmed.", nameof(racks));
                if (rack.TareGrams < 0)
                    throw new ArgumentException("Rack tare weight must be non-negative.", nameof(racks));
                if (rackMap.ContainsKey(rack.Id))
                    throw new ArgumentException("Duplicate rack ID: " + rack.Id, nameof(racks));

                rackMap.Add(rack.Id, new RackAccumulator(rack.Id, rack.TareGrams));
                orderedRackIds.Add(rack.Id);
            }

            var trayToRack = new Dictionary<string, RackAccumulator>(trays.Count, StringComparer.Ordinal);
            checked
            {
                for (int i = 0; i < trays.Count; i++)
                {
                    Tray tray = trays[i];
                    if (!IsValidId(tray.Id))
                        throw new ArgumentException("Tray ID must be non-blank and trimmed.", nameof(trays));
                    if (!IsValidId(tray.RackId))
                        throw new ArgumentException("Tray rack ID must be non-blank and trimmed.", nameof(trays));
                    if (tray.TareGrams < 0)
                        throw new ArgumentException("Tray tare weight must be non-negative.", nameof(trays));
                    if (trayToRack.ContainsKey(tray.Id))
                        throw new ArgumentException("Duplicate tray ID: " + tray.Id, nameof(trays));
                    if (!rackMap.TryGetValue(tray.RackId, out RackAccumulator rackAcc))
                        throw new ArgumentException("Tray references unknown rack ID: " + tray.RackId, nameof(trays));

                    rackAcc.TraysTareGrams += tray.TareGrams;
                    rackAcc.TrayCount += 1;
                    trayToRack.Add(tray.Id, rackAcc);
                }

                var batchIds = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < batches.Count; i++)
                {
                    Batch batch = batches[i];
                    if (!IsValidId(batch.Id))
                        throw new ArgumentException("Batch ID must be non-blank and trimmed.", nameof(batches));
                    if (!IsValidId(batch.TrayId))
                        throw new ArgumentException("Batch tray ID must be non-blank and trimmed.", nameof(batches));
                    if (batch.PieceCount <= 0)
                        throw new ArgumentException("Batch piece count must be positive.", nameof(batches));
                    if (batch.PieceWeightGrams <= 0)
                        throw new ArgumentException("Batch piece weight must be positive.", nameof(batches));
                    if (!batchIds.Add(batch.Id))
                        throw new ArgumentException("Duplicate batch ID: " + batch.Id, nameof(batches));
                    if (!trayToRack.TryGetValue(batch.TrayId, out RackAccumulator rackAcc))
                        throw new ArgumentException("Batch references unknown tray ID: " + batch.TrayId, nameof(batches));

                    long batchMass = batch.PieceCount * batch.PieceWeightGrams;
                    rackAcc.PiecesMassGrams += batchMass;
                    rackAcc.BatchCount += 1;
                }

                orderedRackIds.Sort(StringComparer.Ordinal);

                var rackWeights = new List<RackWeight>(orderedRackIds.Count);
                long totalRackTare = 0;
                long totalTrayTare = 0;
                long totalPiecesMass = 0;
                long totalGross = 0;

                for (int i = 0; i < orderedRackIds.Count; i++)
                {
                    RackAccumulator acc = rackMap[orderedRackIds[i]];
                    long gross = acc.RackTareGrams + acc.TraysTareGrams + acc.PiecesMassGrams;
                    totalRackTare += acc.RackTareGrams;
                    totalTrayTare += acc.TraysTareGrams;
                    totalPiecesMass += acc.PiecesMassGrams;
                    totalGross += gross;

                    rackWeights.Add(new RackWeight(
                        acc.RackId,
                        acc.RackTareGrams,
                        acc.TraysTareGrams,
                        acc.PiecesMassGrams,
                        gross,
                        acc.TrayCount,
                        acc.BatchCount));
                }

                long reserveGrams = vehiclePayloadGrams - totalGross;
                bool fitsVehicle = reserveGrams >= 0;

                return new Evaluation(
                    fit.Status,
                    fit.Missing,
                    new Result(
                        totalRackTare,
                        totalTrayTare,
                        totalPiecesMass,
                        totalGross,
                        vehiclePayloadGrams,
                        reserveGrams,
                        fitsVehicle,
                        rackWeights));
            }
        }
    }
}
