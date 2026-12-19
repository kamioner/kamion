using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9104 EventHireLabels — etykiety miejscowości (wynajem wyposażenia na
    // imprezy, fikcyjne zlecenia): porównanie manifestu palet z odczytami na
    // rampie. Wypisuje brakujące ID (w manifeście, bez skanu), obce ID (skany
    // spoza manifestu) oraz znane ID ze złą miejscowością. Powtórny identyczny
    // skan jest pomijany, sprzeczny (inne miejscowości dla tego samego ID)
    // zgłaszany jako błąd — brak spójnego rozwiązania. Jednostki: ID i
    // miejscowości to napisy; brak wielkości liczbowych.
    public static class EventHireLabels
    {
        // Paleta z manifestu: ID palety i miejscowość docelowa z etykiety.
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string Locality;

            public Pallet(string id, string locality)
            {
                Id = id;
                Locality = locality;
            }
        }

        // Odczyt na rampie (zdarzenie, kolejność listy to kolejność zdarzeń).
        public readonly struct Scan
        {
            public readonly string Id;
            public readonly string Locality;

            public Scan(string id, string locality)
            {
                Id = id;
                Locality = locality;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Complete }

        public enum ErrorReason
        {
            None,
            NullManifest,
            NullScans,
            NullPallet,
            NullScan,
            BlankId,
            BlankLocality,
            DuplicateManifestId,
            ConflictingScan
        }

        // Znane ID (w manifeście) zeskanowane ze złą miejscowością.
        public readonly struct Mismatch
        {
            public readonly string Id;
            public readonly string ManifestLocality;
            public readonly string ScannedLocality;

            internal Mismatch(string id, string manifestLocality, string scannedLocality)
            {
                Id = id;
                ManifestLocality = manifestLocality;
                ScannedLocality = scannedLocality;
            }
        }

        // Sprzeczne skany tego samego ID (różne miejscowości), w kolejności zdarzeń.
        public readonly struct Conflict
        {
            public readonly string Id;
            public readonly string FirstLocality;
            public readonly string ConflictingLocality;

            internal Conflict(string id, string firstLocality, string conflictingLocality)
            {
                Id = id;
                FirstLocality = firstLocality;
                ConflictingLocality = conflictingLocality;
            }
        }

        public sealed class Report
        {
            public Status State { get; }
            public ErrorReason Error { get; }
            // Brakujące ID: brak zdarzenia skanu, więc porządek ordinalny po ID.
            public IReadOnlyList<string> MissingIds { get; }
            // Obce ID i złe miejscowości: kolejność pierwszego odpowiedniego zdarzenia skanu.
            public IReadOnlyList<string> ForeignIds { get; }
            public IReadOnlyList<Mismatch> WrongLocality { get; }
            public IReadOnlyList<Conflict> Conflicts { get; }

            internal Report(Status state, ErrorReason error,
                IReadOnlyList<string> missingIds, IReadOnlyList<string> foreignIds,
                IReadOnlyList<Mismatch> wrongLocality, IReadOnlyList<Conflict> conflicts)
            {
                State = state;
                Error = error;
                MissingIds = missingIds;
                ForeignIds = foreignIds;
                WrongLocality = wrongLocality;
                Conflicts = conflicts;
            }
        }

        static readonly IReadOnlyList<string> EmptyStrings = Array.Empty<string>();
        static readonly IReadOnlyList<Mismatch> EmptyMismatches = Array.Empty<Mismatch>();
        static readonly IReadOnlyList<Conflict> EmptyConflicts = Array.Empty<Conflict>();

        // declared — zadeklarowane możliwości dostawy paletowej; tylko odczyt
        // przez CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy
        // Unknown i Incompatible zwracany jest sam werdykt bez wyniku
        // (Report == null), przed jakąkolwiek walidacją danych.
        // Wejście nie jest modyfikowane. Brak arytmetyki liczbowej, więc
        // przepełnienie niemożliwe; liczby wynikowe to wyłącznie rozmiary list.
        public static (CargoFit.Verdict Fit, Report Report) Compare(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> manifest,
            IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (manifest == null)
                return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.NullManifest));
            if (scans == null)
                return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.NullScans));

            // Manifest: definicje palet, unikalne ID (duplikat definicji = błąd).
            var manifestLocality = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pallet in manifest)
            {
                if (pallet.Id == null && pallet.Locality == null)
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.NullPallet));
                if (!IsValidId(pallet.Id))
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.BlankId));
                if (!IsValidId(pallet.Locality))
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.BlankLocality));
                if (manifestLocality.ContainsKey(pallet.Id))
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.DuplicateManifestId));
                manifestLocality.Add(pallet.Id, pallet.Locality);
            }

            var missing = new List<string>();       // ID z manifestu bez skanu
            var foreign = new List<string>();       // pierwsze wystąpienie, kolejność zdarzeń
            var wrong = new List<Mismatch>();       // pierwszy błędny skan, kolejność zdarzeń
            var conflicts = new List<Conflict>();   // kolejność zdarzeń
            var scanned = new Dictionary<string, string>(StringComparer.Ordinal); // ID -> pierwsza miejscowość
            var isForeign = new HashSet<string>(StringComparer.Ordinal);
            var isWrong = new HashSet<string>(StringComparer.Ordinal);
            var isConflict = new HashSet<string>(StringComparer.Ordinal);

            foreach (var scan in scans)
            {
                if (scan.Id == null && scan.Locality == null)
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.NullScan));
                if (!IsValidId(scan.Id))
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.BlankId));
                if (!IsValidId(scan.Locality))
                    return (CargoFit.Verdict.Compatible, Invalid(ErrorReason.BlankLocality));

                if (scanned.TryGetValue(scan.Id, out var firstLocality))
                {
                    if (string.Equals(firstLocality, scan.Locality, StringComparison.Ordinal))
                        continue; // powtórny identyczny skan — pomiń
                    if (isConflict.Add(scan.Id))
                        conflicts.Add(new Conflict(scan.Id, firstLocality, scan.Locality));
                    continue; // sprzeczny zgłoś jako błąd, nie mieszaj z WrongLocality
                }
                scanned.Add(scan.Id, scan.Locality);

                if (!manifestLocality.TryGetValue(scan.Id, out var expected))
                {
                    if (isForeign.Add(scan.Id)) foreign.Add(scan.Id);
                    continue;
                }
                if (!string.Equals(expected, scan.Locality, StringComparison.Ordinal) &&
                    isWrong.Add(scan.Id))
                    wrong.Add(new Mismatch(scan.Id, expected, scan.Locality));
            }

            foreach (var pallet in manifest)
                if (!scanned.ContainsKey(pallet.Id))
                    missing.Add(pallet.Id);
            // Brakujące ID nie mają zdarzenia — pozostałe remisy po ID ordinal.
            missing.Sort(StringComparer.Ordinal);

            if (conflicts.Count > 0)
                return (CargoFit.Verdict.Compatible, new Report(Status.NoSolution,
                    ErrorReason.ConflictingScan, missing.AsReadOnly(), foreign.AsReadOnly(),
                    wrong.AsReadOnly(), conflicts.AsReadOnly()));

            return (CargoFit.Verdict.Compatible, new Report(Status.Complete, ErrorReason.None,
                missing.AsReadOnly(), foreign.AsReadOnly(), wrong.AsReadOnly(), EmptyConflicts));
        }

        static Report Invalid(ErrorReason reason)
        {
            return new Report(Status.InvalidData, reason,
                EmptyStrings, EmptyStrings, EmptyMismatches, EmptyConflicts);
        }

        // Niepuste, przycięte (bez białych znaków na krańcach) — ordinal.
        static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }
    }
}
