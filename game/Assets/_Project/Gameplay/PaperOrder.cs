using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaperOrder
    {
        public readonly struct Format
        {
            public readonly string Id;
            public readonly long Copies, SheetsPerCopy, ReserveSheets, AvailableSheets, SheetsPerReam;

            public Format(string id, long copies, long sheetsPerCopy, long reserveSheets,
                long availableSheets, long sheetsPerReam)
            {
                Id = id;
                Copies = copies;
                SheetsPerCopy = sheetsPerCopy;
                ReserveSheets = reserveSheets;
                AvailableSheets = availableSheets;
                SheetsPerReam = sheetsPerReam;
            }
        }

        public readonly struct Line
        {
            public readonly string Id;
            public readonly long Reams, SurplusSheets;

            internal Line(string id, long reams, long surplusSheets)
            {
                Id = id;
                Reams = reams;
                SurplusSheets = surplusSheets;
            }
        }

        // A blocked trip has no lines. Invalid definitions and arithmetic overflow throw.
        // Surplus includes unused stock after setting aside the requested reserve.
        public static (CargoFit.Verdict Status, IReadOnlyList<Line> Lines) Calculate(
            IReadOnlyList<Format> formats, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (formats == null) throw new ArgumentNullException(nameof(formats));
            if (formats.Count == 0) throw new ArgumentException("No formats.", nameof(formats));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var lines = new List<Line>(formats.Count);
            foreach (var f in formats)
            {
                if (string.IsNullOrWhiteSpace(f.Id) || f.Id != f.Id.Trim() || !ids.Add(f.Id))
                    throw new ArgumentException("Invalid or duplicate format ID.", nameof(formats));
                if (f.Copies <= 0 || f.SheetsPerCopy <= 0 || f.SheetsPerReam <= 0 ||
                    f.ReserveSheets < 0 || f.AvailableSheets < 0)
                    throw new ArgumentOutOfRangeException(nameof(formats), f.Id, "Invalid paper quantities.");

                long need = checked(f.Copies * f.SheetsPerCopy + f.ReserveSheets - f.AvailableSheets);
                if (need <= 0)
                {
                    lines.Add(new Line(f.Id, 0, -need));
                    continue;
                }

                // Avoid forming a rounded sheet total that could exceed Int64.
                long whole = need / f.SheetsPerReam;
                long remainder = need % f.SheetsPerReam;
                lines.Add(remainder == 0
                    ? new Line(f.Id, whole, 0)
                    : new Line(f.Id, checked(whole + 1), f.SheetsPerReam - remainder));
            }
            lines.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit.Status, lines.AsReadOnly());
        }
    }
}
