using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelReturnSwap
    {
        public enum Kind { Full, Empty }
        public enum Outcome { Skipped, InvalidData, NoSolution, Success }
        public enum Reason { None, InvalidLimit, InvalidList, InvalidId, DuplicateId,
            InvalidKind, InitialOverload, Missing, NotFull, NotEmpty, AlreadyLoaded, NoSpace }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly Kind Type;
            public Pallet(string id, Kind type) => (Id, Type) = (id, type);
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Deliver;
            public readonly IReadOnlyList<Pallet> Returns;

            public Stop(string id, IReadOnlyList<string> deliver, IReadOnlyList<Pallet> returns)
                => (Id, Deliver, Returns) = (id, deliver, returns);
        }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly Reason Failure;
            public readonly string StopId;
            public readonly string PalletId;
            public readonly IReadOnlyList<Pallet> Load;

            internal Result(CargoFit.Verdict fit, Outcome status, Reason failure = Reason.None,
                string stopId = null, string palletId = null, IEnumerable<Pallet> load = null)
            {
                Fit = fit;
                Status = status;
                Failure = failure;
                StopId = stopId;
                PalletId = palletId;
                Load = load == null ? Array.Empty<Pallet>() : new List<Pallet>(load).AsReadOnly();
            }
        }

        // Stops and events follow input order. The returned manifest is sorted by ordinal ID.
        public static Result Simulate(CargoFit.Feature? declared, int capacity,
            IReadOnlyList<Pallet> initial, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            Result Invalid(Reason reason, string stop = null, string id = null)
                => new Result(fit, Outcome.InvalidData, reason, stop, id);

            if (capacity < 0) return Invalid(Reason.InvalidLimit);
            if (initial == null || stops == null) return Invalid(Reason.InvalidList);
            if (initial.Count > capacity) return Invalid(Reason.InitialOverload);

            var load = new SortedDictionary<string, Pallet>(StringComparer.Ordinal);
            foreach (var pallet in initial)
            {
                var error = Validate(pallet);
                if (error != Reason.None) return Invalid(error, null, pallet.Id);
                if (load.ContainsKey(pallet.Id)) return Invalid(Reason.DuplicateId, null, pallet.Id);
                load.Add(pallet.Id, pallet);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id)) return Invalid(Reason.InvalidId, stop.Id);
                if (!seen.Add(stop.Id)) return Invalid(Reason.DuplicateId, stop.Id);
                if (stop.Deliver == null || stop.Returns == null) return Invalid(Reason.InvalidList, stop.Id);

                Result Blocked(Reason reason, string id)
                    => new Result(fit, Outcome.NoSolution, reason, stop.Id, id, load.Values);

                // Stage only changes. A delivered ID may come back empty at this same stop.
                var outgoing = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in stop.Deliver)
                {
                    if (string.IsNullOrWhiteSpace(id)) return Invalid(Reason.InvalidId, stop.Id, id);
                    if (!load.TryGetValue(id, out var pallet) || !outgoing.Add(id))
                        return Blocked(Reason.Missing, id);
                    if (pallet.Type != Kind.Full) return Blocked(Reason.NotFull, id);
                }

                int free = capacity - (load.Count - outgoing.Count);
                var incoming = new HashSet<string>(StringComparer.Ordinal);
                foreach (var pallet in stop.Returns)
                {
                    var error = Validate(pallet);
                    if (error != Reason.None) return Invalid(error, stop.Id, pallet.Id);
                    if (pallet.Type != Kind.Empty) return Blocked(Reason.NotEmpty, pallet.Id);
                    if ((load.ContainsKey(pallet.Id) && !outgoing.Contains(pallet.Id)) ||
                        !incoming.Add(pallet.Id)) return Blocked(Reason.AlreadyLoaded, pallet.Id);
                    if (incoming.Count > free) return Blocked(Reason.NoSpace, pallet.Id);
                }

                foreach (var id in outgoing) load.Remove(id);
                foreach (var pallet in stop.Returns) load.Add(pallet.Id, pallet);
            }
            return new Result(fit, Outcome.Success, load: load.Values);
        }

        static Reason Validate(Pallet pallet)
        {
            if (string.IsNullOrWhiteSpace(pallet.Id)) return Reason.InvalidId;
            return pallet.Type == Kind.Full || pallet.Type == Kind.Empty ? Reason.None : Reason.InvalidKind;
        }
    }
}
