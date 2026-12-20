using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10308 · Partie palet do windy (jarmark bożonarodzeniowy na Podlasiu).
    // Dzieli kolejkę palet ze złożonymi stoiskami na maksymalne kolejne partie
    // do windy według masy (g) i liczby miejsc (dodatnie liczby całkowite).
    // Wskazuje pierwszą paletę niemożliwą (sama przekracza limit pustej windy).
    // Zachowuje kolejność kolejki, nie modyfikuje wejścia. Limity są domknięte
    // (wartość równa limitowi mieści się w windzie).
    // Czysty C#, bez zależności poza biblioteką standardową i CargoFit.
    public static class MarketLiftBatches
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Planned
        }

        public enum ImpossibleReason
        {
            None,
            MassExceedsLiftCapacity,
            PlacesExceedLiftCapacity,
            MassAndPlacesExceedLiftCapacity
        }

        public readonly struct Pallet : IEquatable<Pallet>
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly int Places;

            public Pallet(string id, long massG, int places)
            {
                Id = id;
                MassG = massG;
                Places = places;
            }

            public bool Equals(Pallet other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                MassG == other.MassG &&
                Places == other.Places;

            public override bool Equals(object obj) => obj is Pallet other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h1 = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    int h2 = MassG.GetHashCode();
                    int h3 = Places;
                    return (((h1 * 397) ^ h2) * 397) ^ h3;
                }
            }

            public override string ToString() => $"{Id} ({MassG} g, {Places} pl)";
        }

        public sealed class Batch
        {
            public readonly int Index;
            public readonly IReadOnlyList<string> PalletIds;
            public readonly long TotalMassG;
            public readonly int TotalPlaces;
            public readonly long RemainingMassG;
            public readonly int RemainingPlaces;

            internal Batch(
                int index,
                List<string> palletIds,
                long totalMassG,
                int totalPlaces,
                long remainingMassG,
                int remainingPlaces)
            {
                Index = index;
                PalletIds = palletIds.AsReadOnly();
                TotalMassG = totalMassG;
                TotalPlaces = totalPlaces;
                RemainingMassG = remainingMassG;
                RemainingPlaces = remainingPlaces;
            }
        }

        public sealed class Report
        {
            public readonly long LiftCapacityG;
            public readonly int LiftMaxPlaces;
            public readonly int QueueCount;
            public readonly IReadOnlyList<Batch> Batches;
            public readonly int BatchCount;
            public readonly string FirstImpossiblePalletId;
            public readonly int FirstImpossibleIndex;
            public readonly ImpossibleReason FirstImpossibleReason;
            public readonly bool IsFeasible;

            internal Report(
                long liftCapacityG,
                int liftMaxPlaces,
                int queueCount,
                IReadOnlyList<Batch> batches,
                string firstImpossiblePalletId,
                int firstImpossibleIndex,
                ImpossibleReason firstImpossibleReason)
            {
                LiftCapacityG = liftCapacityG;
                LiftMaxPlaces = liftMaxPlaces;
                QueueCount = queueCount;
                Batches = batches;
                BatchCount = batches.Count;
                FirstImpossiblePalletId = firstImpossiblePalletId;
                FirstImpossibleIndex = firstImpossibleIndex;
                FirstImpossibleReason = firstImpossibleReason;
                IsFeasible = firstImpossiblePalletId == null;
            }
        }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Outcome Status;
            public readonly string ErrorCode;
            public readonly Report Output;

            internal Result(
                CargoFit.Verdict fit,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string errorCode,
                Report output)
            {
                Fit = fit;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                ErrorCode = errorCode;
                Output = output;
            }

            public bool HasPlan => Status == Outcome.Planned;
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Feature.Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolejka, niedodatnie limity windy, puste/nieprzycięte/duplikatowe ID,
        // niedodatnia masa lub liczba miejsc) dają InvalidData bez wyniku i z ErrorCode.
        // Cała kolejka jest walidowana przed rozstrzygnięciem wykonalności.
        // Jeśli pojedyncza paleta przekracza limit pustej windy (masa i/lub miejsca),
        // zwraca Infeasible z pierwszą taką paletą w kolejności kolejki i pustą listą partii.
        // W przeciwnym razie zwraca Planned z maksymalnymi kolejnymi partiami zachowującymi kolejność.
        public static Result Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> queue,
            int maxPlaces,
            long capacityG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (queue == null)
                return Invalid(fit.Status, fit.Missing, "queue_null");
            if (maxPlaces <= 0)
                return Invalid(fit.Status, fit.Missing, "invalid_max_places");
            if (capacityG <= 0L)
                return Invalid(fit.Status, fit.Missing, "invalid_capacity_g");

            int queueCount = queue.Count;
            if (queueCount < 0)
                return Invalid(fit.Status, fit.Missing, "queue_count_negative");

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            string firstImpossibleId = null;
            int firstImpossibleIndex = -1;
            ImpossibleReason firstImpossibleReason = ImpossibleReason.None;

            for (int i = 0; i < queueCount; i++)
            {
                Pallet pallet = queue[i];
                if (!IsValidId(pallet.Id))
                    return Invalid(fit.Status, fit.Missing, "invalid_pallet_id");
                if (!seenIds.Add(pallet.Id))
                    return Invalid(fit.Status, fit.Missing, "duplicate_pallet_id");
                if (pallet.MassG <= 0L)
                    return Invalid(fit.Status, fit.Missing, "invalid_pallet_mass");
                if (pallet.Places <= 0)
                    return Invalid(fit.Status, fit.Missing, "invalid_pallet_places");

                if (firstImpossibleId == null)
                {
                    bool overMass = pallet.MassG > capacityG;
                    bool overPlaces = pallet.Places > maxPlaces;
                    if (overMass || overPlaces)
                    {
                        firstImpossibleId = pallet.Id;
                        firstImpossibleIndex = i;
                        firstImpossibleReason = overMass && overPlaces
                            ? ImpossibleReason.MassAndPlacesExceedLiftCapacity
                            : overMass
                                ? ImpossibleReason.MassExceedsLiftCapacity
                                : ImpossibleReason.PlacesExceedLiftCapacity;
                    }
                }
            }

            if (firstImpossibleId != null)
            {
                var infeasibleReport = new Report(
                    capacityG,
                    maxPlaces,
                    queueCount,
                    Array.Empty<Batch>(),
                    firstImpossibleId,
                    firstImpossibleIndex,
                    firstImpossibleReason);
                return new Result(fit.Status, fit.Missing, Outcome.Infeasible, null, infeasibleReport);
            }

            var batches = new List<Batch>();
            int next = 0;
            try
            {
                while (next < queueCount)
                {
                    var batchIds = new List<string>();
                    long usedMassG = 0L;
                    int usedPlaces = 0;

                    while (next < queueCount)
                    {
                        Pallet pallet = queue[next];
                        // Bezpieczne odejmowanie: usedMassG <= capacityG oraz usedPlaces <= maxPlaces.
                        long remainingMassG = capacityG - usedMassG;
                        int remainingPlaces = maxPlaces - usedPlaces;
                        if (pallet.MassG > remainingMassG || pallet.Places > remainingPlaces)
                            break;

                        batchIds.Add(pallet.Id);
                        usedMassG = checked(usedMassG + pallet.MassG);
                        usedPlaces = checked(usedPlaces + pallet.Places);
                        next++;
                    }

                    batches.Add(new Batch(
                        batches.Count,
                        batchIds,
                        usedMassG,
                        usedPlaces,
                        capacityG - usedMassG,
                        maxPlaces - usedPlaces));
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing, "overflow");
            }

            var report = new Report(
                capacityG,
                maxPlaces,
                queueCount,
                batches.AsReadOnly(),
                null,
                -1,
                ImpossibleReason.None);
            return new Result(fit.Status, fit.Missing, Outcome.Planned, null, report);
        }

        private static Result Invalid(
            CargoFit.Verdict fit,
            IReadOnlyList<CargoFit.Feature> missing,
            string errorCode) =>
            new Result(fit, missing, Outcome.InvalidData, errorCode, null);

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
