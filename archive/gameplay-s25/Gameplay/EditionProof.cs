using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class EditionProof
    {
        public enum Disposition { Accepted, Foreign, Repeated }

        public readonly struct Scan
        {
            public readonly string PointId, TitleId, EditionId, CartonId;

            public Scan(string pointId, string titleId, string editionId, string cartonId)
            {
                PointId = pointId;
                TitleId = titleId;
                EditionId = editionId;
                CartonId = cartonId;
            }
        }

        public sealed class Receipt
        {
            public IReadOnlyList<(Scan Scan, Disposition Status)> Events { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Receipt(List<(Scan, Disposition)> events, List<string> missing)
            {
                Events = events.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // One manifest covers one destination and one edition of a title.
        public static (CargoFit.Verdict Status, Receipt Result) Check(
            CargoFit.Feature? declared, string pointId, string titleId, string editionId,
            IReadOnlyList<string> expectedCartons, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            ValidateId(pointId, nameof(pointId));
            ValidateId(titleId, nameof(titleId));
            ValidateId(editionId, nameof(editionId));
            if (expectedCartons == null) throw new ArgumentNullException(nameof(expectedCartons));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (expectedCartons.Count == 0)
                throw new ArgumentException("Empty manifest.", nameof(expectedCartons));

            var remaining = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in expectedCartons)
            {
                ValidateId(id, nameof(expectedCartons));
                if (!remaining.Add(id))
                    throw new ArgumentException("Duplicate carton ID.", nameof(expectedCartons));
            }

            // ValueTuple compares strings ordinally. A corrected label is a distinct scan.
            var seen = new HashSet<(string, string, string, string)>();
            var events = new List<(Scan, Disposition)>();
            foreach (var scan in scans)
            {
                ValidateId(scan.PointId, nameof(scans));
                ValidateId(scan.TitleId, nameof(scans));
                ValidateId(scan.EditionId, nameof(scans));
                ValidateId(scan.CartonId, nameof(scans));

                Disposition status;
                if (!seen.Add((scan.PointId, scan.TitleId, scan.EditionId, scan.CartonId)))
                    status = Disposition.Repeated;
                else if (scan.PointId == pointId && scan.TitleId == titleId &&
                         scan.EditionId == editionId && remaining.Remove(scan.CartonId))
                    status = Disposition.Accepted;
                else
                    status = Disposition.Foreign;
                events.Add((scan, status));
            }

            var missing = new List<string>(remaining);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Receipt(events, missing));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.", parameter);
        }
    }
}
