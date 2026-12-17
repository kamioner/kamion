using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferGate
    {
        public enum Operation { Load = 1, Undo }
        public enum Status { Unknown, Incompatible, InvalidInput, Blocked, Ready }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly Operation Action;

            public Scan(string id, Operation action)
            {
                Id = id;
                Action = action;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public bool CanClose => State == Status.Ready;
            public IReadOnlyList<string> OnBoard { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> DuplicateLoads { get; }
            public IReadOnlyList<string> InvalidUndos { get; }

            internal Result(Status state, List<string> onBoard = null, List<string> missing = null,
                List<string> foreign = null, List<string> duplicates = null, List<string> invalidUndos = null)
            {
                State = state;
                OnBoard = Freeze(onBoard);
                Missing = Freeze(missing);
                Foreign = Freeze(foreign);
                DuplicateLoads = Freeze(duplicates);
                InvalidUndos = Freeze(invalidUndos);
            }

            static IReadOnlyList<string> Freeze(List<string> ids)
            {
                if (ids == null) return Array.Empty<string>();
                return ids.AsReadOnly();
            }
        }

        // Scans are in journal order. Errors retain every occurrence, even after correction.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<string> manifest,
            IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown);
            if (manifest == null || scans == null || manifest.Count < 0 || scans.Count < 0)
                return new Result(Status.InvalidInput);

            var expected = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in manifest)
                if (string.IsNullOrWhiteSpace(id) || !expected.Add(id))
                    return new Result(Status.InvalidInput);

            var loaded = new SortedSet<string>(StringComparer.Ordinal);
            var duplicates = new List<string>();
            var invalidUndos = new List<string>();
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.Id)) return new Result(Status.InvalidInput);
                switch (scan.Action)
                {
                    case Operation.Load:
                        if (!loaded.Add(scan.Id)) duplicates.Add(scan.Id);
                        break;
                    case Operation.Undo:
                        if (!loaded.Remove(scan.Id)) invalidUndos.Add(scan.Id);
                        break;
                    default:
                        return new Result(Status.InvalidInput);
                }
            }

            var foreign = new List<string>();
            foreach (string id in loaded)
                if (!expected.Contains(id)) foreign.Add(id);
            expected.ExceptWith(loaded);
            bool ready = expected.Count == 0 && foreign.Count == 0 &&
                duplicates.Count == 0 && invalidUndos.Count == 0;
            return new Result(ready ? Status.Ready : Status.Blocked, new List<string>(loaded),
                new List<string>(expected), foreign, duplicates, invalidUndos);
        }
    }
}
