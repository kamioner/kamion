using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9913 · Gdzie zostały piloty tablic: odtwarza położenie każdego pilota
    // z manifestu początkowego i dziennika przekazań między autem, halami i bazą.
    // Zdarzenia idą w kolejności niemalejących minut; ta sama minuta zachowuje
    // kolejność wejścia. Przy niezgodnym nadawcy (niewykonalne przekazanie)
    // zwraca indeks pierwszego błędu i ostatni poprawny stan. Błędne dane
    // (ID, odwołania, zakresy, cofnięcie czasu) nie dają stanu. Wejście nie
    // jest modyfikowane. Czas w ciągłych minutach symulacji.
    public static class FloorballRemoteCustody
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Reconstructed
        }

        public readonly struct ManifestEntry
        {
            public readonly string RemoteId;
            public readonly string LocationId;

            public ManifestEntry(string remoteId, string locationId)
            {
                RemoteId = remoteId;
                LocationId = locationId;
            }
        }

        public readonly struct Transfer
        {
            public readonly long Minute;
            public readonly string RemoteId;
            public readonly string FromId;
            public readonly string ToId;

            public Transfer(long minute, string remoteId, string fromId, string toId)
            {
                Minute = minute;
                RemoteId = remoteId;
                FromId = fromId;
                ToId = toId;
            }
        }

        public readonly struct RemoteLocation
        {
            public readonly string RemoteId;
            public readonly string LocationId;

            internal RemoteLocation(string remoteId, string locationId)
            {
                RemoteId = remoteId;
                LocationId = locationId;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            // Indeks wejściowy od zera; null poza dziennikiem przekazań i przy sukcesie.
            public int? ErrorIndex { get; }
            // Stan po ostatnim poprawnym przekazaniu; ordinal po RemoteId.
            // Dostępny przy Reconstructed oraz Infeasible.
            public IReadOnlyList<RemoteLocation> Locations { get; }
            public long TransfersApplied { get; }

            internal Result(
                CargoFit.Verdict fitStatus,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string error,
                int? errorIndex,
                List<RemoteLocation> locations,
                long transfersApplied)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                ErrorIndex = errorIndex;
                Locations = locations == null ? null : locations.AsReadOnly();
                TransfersApplied = transfersApplied;
            }
        }

        // Przed odtworzeniem dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają FitBlocked z werdyktem i Locations = null.
        // InvalidData: kolekcja null, błędne lub zduplikowane ID, nieznane odwołanie,
        // ujemna minuta, cofnięcie czasu, przekazanie do tego samego miejsca.
        // Infeasible: nadawca nie jest bieżącym posiadaczem pilota — indeks i ostatni
        // poprawny stan, dalsze wpisy pominięte.
        public static Result Replay(
            CargoFit.Feature? declared,
            IReadOnlyList<string> locationIds,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<Transfer> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (locationIds == null)
                return Invalid("Location registry is null.");
            if (manifest == null)
                return Invalid("Manifest collection is null.");
            if (transfers == null)
                return Invalid("Transfer journal is null.");

            var known = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < locationIds.Count; i++)
            {
                string locationId = locationIds[i];
                if (!IsValidId(locationId))
                    return Invalid($"Location at index {i} has an invalid ID.");
                if (!known.Add(locationId))
                    return Invalid($"Duplicate location ID '{locationId}'.");
            }

            var holders = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < manifest.Count; i++)
            {
                var entry = manifest[i];
                if (!IsValidId(entry.RemoteId))
                    return Invalid($"Manifest entry at index {i} has an invalid remote ID.");
                if (!IsValidId(entry.LocationId))
                    return Invalid($"Manifest remote '{entry.RemoteId}' has an invalid location ID.");
                if (!known.Contains(entry.LocationId))
                    return Invalid($"Manifest remote '{entry.RemoteId}' references unknown location '{entry.LocationId}'.");
                if (holders.ContainsKey(entry.RemoteId))
                    return Invalid($"Duplicate manifest remote ID '{entry.RemoteId}'.");
                holders.Add(entry.RemoteId, entry.LocationId);
            }

            long previousMinute = 0L;
            long applied = 0L;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < 0L)
                    return Invalid($"Transfer at index {i} has negative minute {move.Minute}.", i);
                if (move.Minute < previousMinute)
                    return Invalid($"Transfer at index {i} moves time backwards from {previousMinute} to {move.Minute}.", i);
                if (!IsValidId(move.RemoteId))
                    return Invalid($"Transfer at index {i} has an invalid remote ID.", i);
                if (!IsValidId(move.FromId))
                    return Invalid($"Transfer at index {i} has an invalid sender ID.", i);
                if (!IsValidId(move.ToId))
                    return Invalid($"Transfer at index {i} has an invalid recipient ID.", i);
                if (!holders.TryGetValue(move.RemoteId, out string current))
                    return Invalid($"Transfer at index {i} references unknown remote '{move.RemoteId}'.", i);
                if (!known.Contains(move.FromId))
                    return Invalid($"Transfer at index {i} references unknown sender '{move.FromId}'.", i);
                if (!known.Contains(move.ToId))
                    return Invalid($"Transfer at index {i} references unknown recipient '{move.ToId}'.", i);
                if (string.Equals(move.FromId, move.ToId, StringComparison.Ordinal))
                    return Invalid($"Transfer at index {i} sends remote '{move.RemoteId}' to the same location.", i);

                if (!string.Equals(current, move.FromId, StringComparison.Ordinal))
                {
                    return new Result(
                        fit.Status,
                        Array.Empty<CargoFit.Feature>(),
                        Outcome.Infeasible,
                        $"Sender '{move.FromId}' does not hold remote '{move.RemoteId}' (held by '{current}').",
                        i,
                        Snapshot(holders),
                        applied);
                }

                holders[move.RemoteId] = move.ToId;
                previousMinute = move.Minute;
                if (!TryAdd(applied, 1L, out applied))
                    return Invalid("Applied transfer count overflowed long.", i);
            }

            return new Result(
                fit.Status,
                Array.Empty<CargoFit.Feature>(),
                Outcome.Reconstructed,
                null,
                null,
                Snapshot(holders),
                applied);
        }

        private static List<RemoteLocation> Snapshot(Dictionary<string, string> holders)
        {
            var rows = new List<RemoteLocation>(holders.Count);
            foreach (var pair in holders)
                rows.Add(new RemoteLocation(pair.Key, pair.Value));
            rows.Sort((a, b) => string.CompareOrdinal(a.RemoteId, b.RemoteId));
            return rows;
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Blocked(CargoFit.Verdict status, IReadOnlyList<CargoFit.Feature> missing)
        {
            return new Result(status, missing, Outcome.FitBlocked, null, null, null, 0L);
        }

        private static Result Invalid(string error, int? index = null)
        {
            return new Result(
                CargoFit.Verdict.Compatible,
                Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData,
                error,
                index,
                null,
                0L);
        }

        private static bool TryAdd(long current, long addend, out long result)
        {
            if (addend > 0L && current > long.MaxValue - addend)
            {
                result = 0L;
                return false;
            }

            result = current + addend;
            return true;
        }
    }
}
