using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardBallTray
    {
        public readonly struct Slot
        {
            public readonly string Id;
            public readonly string BallId;

            // Only scans may use null for an empty slot.
            public Slot(string id, string ballId)
            {
                Id = id;
                BallId = ballId;
            }
        }

        public enum Issue { Empty, Foreign, Misplaced }

        public readonly struct Finding
        {
            public readonly Issue Kind;
            public readonly Slot Expected;
            public readonly string ActualBallId;

            internal Finding(Issue kind, Slot expected, string actualBallId)
            {
                Kind = kind;
                Expected = expected;
                ActualBallId = actualBallId;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<Finding> Findings;

            internal Result(CargoFit.Verdict verdict, List<Finding> findings)
            {
                Verdict = verdict;
                Findings = findings.AsReadOnly();
            }
        }

        // One tray per call. Physical ball IDs are unique. Report in map order.
        // Missing scan rows count as empty. Invalid input throws only after cargo approval.
        public static Result Inspect(CargoFit.Feature? declared, IReadOnlyList<Slot> map,
            IReadOnlyList<Slot> scans)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var findings = new List<Finding>();
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, findings);

            if (map == null) throw new ArgumentNullException(nameof(map));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (map.Count <= 0) throw new ArgumentException("Expected a tray layout.", nameof(map));
            if (scans.Count < 0 || scans.Count > map.Count)
                throw new ArgumentOutOfRangeException(nameof(scans));

            var slots = new HashSet<string>(StringComparer.Ordinal);
            var expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in map)
            {
                if (!ValidId(slot.Id) || !ValidId(slot.BallId) ||
                    !slots.Add(slot.Id) || !expected.Add(slot.BallId))
                    throw new ArgumentException("Invalid or duplicate slot or ball ID.", nameof(map));
            }

            var actual = new Dictionary<string, string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scan in scans)
            {
                if (!slots.Contains(scan.Id) || actual.ContainsKey(scan.Id))
                    throw new ArgumentException("Unknown or repeated slot.", nameof(scans));
                if (scan.BallId != null && (!ValidId(scan.BallId) || !seen.Add(scan.BallId)))
                    throw new ArgumentException("Invalid or repeated physical ball ID.", nameof(scans));
                actual.Add(scan.Id, scan.BallId);
            }

            foreach (var slot in map)
            {
                actual.TryGetValue(slot.Id, out var ball);
                if (ball == slot.BallId) continue;
                var kind = ball == null ? Issue.Empty :
                    expected.Contains(ball) ? Issue.Misplaced : Issue.Foreign;
                findings.Add(new Finding(kind, slot, ball));
            }
            return new Result(verdict, findings);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
