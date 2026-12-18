using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LanePairDrive
    {
        public enum Side { Left = 1, Right = 2 }

        [Flags]
        public enum Block
        {
            None = 0, MissingLeft = 1, MissingRight = 2, DuplicateLeft = 4,
            DuplicateRight = 8, WrongRevision = 16, WrongCode = 32, SharedDrive = 64
        }

        public readonly struct Drive
        {
            public readonly string Id, Code, Revision;
            public readonly Side Position;

            public Drive(string id, string code, string revision, Side position)
            {
                Id = id;
                Code = code;
                Revision = revision;
                Position = position;
            }
        }

        // Slots are unordered. Null means no drive assigned to that slot.
        public readonly struct Pair
        {
            public readonly string Id, Code, Revision, First, Second;

            public Pair(string id, string code, string revision, string first, string second)
            {
                Id = id;
                Code = code;
                Revision = revision;
                First = first;
                Second = second;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> Ready { get; }
            public IReadOnlyList<(string PairId, Block Reasons)> Blocked { get; }

            internal Result(List<string> ready, List<(string, Block)> blocked)
            {
                Ready = ready.AsReadOnly();
                Blocked = blocked.AsReadOnly();
            }
        }

        // Invalid definitions throw ArgumentException. A valid but incomplete delivery
        // returns a report. Shared drives block every claimant, independent of order.
        public static (CargoFit.Verdict Status, Result Report) Check(
            CargoFit.Feature? declared, IReadOnlyList<Pair> pairs, IReadOnlyList<Drive> drives)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));
            if (drives == null) throw new ArgumentNullException(nameof(drives));

            var inventory = new Dictionary<string, Drive>(StringComparer.Ordinal);
            foreach (var drive in drives)
            {
                Validate(drive.Id, drive.Code, drive.Revision);
                if (drive.Position != Side.Left && drive.Position != Side.Right)
                    throw new ArgumentOutOfRangeException(nameof(drives));
                inventory.Add(drive.Id, drive);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var assigned = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pair in pairs)
            {
                Validate(pair.Id, pair.Code, pair.Revision);
                if (!ids.Add(pair.Id)) throw new ArgumentException("Duplicate pair ID.", nameof(pairs));
                if (pair.First != null && pair.First == pair.Second)
                    throw new ArgumentException("Repeated drive in one pair.", nameof(pairs));
                Register(pair.First);
                Register(pair.Second);
            }

            void Register(string id)
            {
                if (id == null) return;
                if (!inventory.ContainsKey(id))
                    throw new ArgumentException("Undefined drive ID.", nameof(pairs));
                if (!assigned.Add(id)) shared.Add(id);
            }

            var ready = new List<string>();
            var blocked = new List<(string, Block)>();
            foreach (var pair in pairs)
            {
                var reasons = Block.MissingLeft | Block.MissingRight;
                Inspect(pair.First);
                Inspect(pair.Second);
                if (reasons == Block.None) ready.Add(pair.Id);
                else blocked.Add((pair.Id, reasons));

                void Inspect(string id)
                {
                    if (id == null) return;
                    var drive = inventory[id];
                    if (shared.Contains(id)) reasons |= Block.SharedDrive;
                    if (drive.Code != pair.Code) reasons |= Block.WrongCode;
                    if (drive.Revision != pair.Revision) reasons |= Block.WrongRevision;
                    bool left = drive.Position == Side.Left;
                    var missing = left ? Block.MissingLeft : Block.MissingRight;
                    if ((reasons & missing) == 0)
                        reasons |= left ? Block.DuplicateLeft : Block.DuplicateRight;
                    reasons &= ~missing;
                }
            }
            return (fit.Status, new Result(ready, blocked));
        }

        static void Validate(string id, string code, string revision)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(code) ||
                string.IsNullOrWhiteSpace(revision))
                throw new ArgumentException("ID, pair code and revision are required.");
        }
    }
}
