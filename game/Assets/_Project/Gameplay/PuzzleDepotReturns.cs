using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotReturns
    {
        // One delivery line per globally numbered box. Price is frozen at delivery.
        public readonly struct Line
        {
            public readonly string BoxId, StoreId;
            public readonly long HistoricalGrosze;
            public readonly bool Paid, PreviouslyCredited;

            public Line(string boxId, string storeId, long historicalGrosze, bool paid,
                bool previouslyCredited = false)
            {
                BoxId = boxId;
                StoreId = storeId;
                HistoricalGrosze = historicalGrosze;
                Paid = paid;
                PreviouslyCredited = previouslyCredited;
            }
        }

        public readonly struct Scan
        {
            public readonly string BoxId, StoreId;

            public Scan(string boxId, string storeId)
            {
                BoxId = boxId;
                StoreId = storeId;
            }
        }

        public enum Outcome { Credited, UnknownBox, WrongStore, Unpaid, AlreadyCredited }

        public sealed class Settlement
        {
            public long TotalGrosze { get; }
            public IReadOnlyList<(Scan Scan, Outcome Outcome, long Grosze)> Decisions { get; }

            internal Settlement(long total, List<(Scan, Outcome, long)> decisions)
            {
                TotalGrosze = total;
                Decisions = decisions.AsReadOnly();
            }
        }

        static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonempty ID without outer whitespace.");
        }

        // Invalid definitions/events throw. Business refusals occupy their scan's slot.
        public static (CargoFit.Verdict Status, Settlement Result) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Line> lines, IReadOnlyList<Scan> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lines == null) throw new ArgumentNullException(nameof(lines));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var byBox = new Dictionary<string, Line>(StringComparer.Ordinal);
            var credited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                ValidateId(line.BoxId);
                ValidateId(line.StoreId);
                if (line.HistoricalGrosze <= 0)
                    throw new ArgumentOutOfRangeException(nameof(lines), "Expected a positive price.");
                if (line.PreviouslyCredited && !line.Paid)
                    throw new ArgumentException("An unpaid box cannot have prior credit.", nameof(lines));
                byBox.Add(line.BoxId, line);
                if (line.PreviouslyCredited) credited.Add(line.BoxId);
            }

            long total = 0;
            var decisions = new List<(Scan, Outcome, long)>(scans.Count);
            foreach (var scan in scans)
            {
                ValidateId(scan.BoxId);
                ValidateId(scan.StoreId);
                Outcome outcome;
                long amount = 0;
                if (!byBox.TryGetValue(scan.BoxId, out var line)) outcome = Outcome.UnknownBox;
                else if (line.StoreId != scan.StoreId) outcome = Outcome.WrongStore;
                else if (!line.Paid) outcome = Outcome.Unpaid;
                else if (!credited.Add(scan.BoxId)) outcome = Outcome.AlreadyCredited;
                else
                {
                    outcome = Outcome.Credited;
                    amount = line.HistoricalGrosze;
                    total = checked(total + amount);
                }
                decisions.Add((scan, outcome, amount));
            }
            return (status, new Settlement(total, decisions));
        }
    }
}
