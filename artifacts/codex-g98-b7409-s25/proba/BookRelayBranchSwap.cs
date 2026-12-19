using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayBranchSwap
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly long Slots;

            public Crate(string id, string branchId, long slots)
            {
                Id = id;
                BranchId = branchId;
                Slots = slots;
            }
        }

        // Full crates are defined at departure. Returns enter the manifest only once.
        public readonly struct Stop
        {
            public readonly string BranchId;
            public readonly IReadOnlyList<string> IssueIds;
            public readonly IReadOnlyList<Crate> Returns;

            public Stop(string branchId, IReadOnlyList<string> issueIds, IReadOnlyList<Crate> returns)
            {
                BranchId = branchId;
                IssueIds = issueIds;
                Returns = returns;
            }
        }

        public enum Failure { None, Capacity, AlreadyIssued }

        public readonly struct Result
        {
            public readonly long PeakSlots;
            public readonly long FinalSlots;
            // -1 denotes departure, null means the plan never exceeds capacity.
            public readonly int? FirstOverflowStop;
            public readonly int? FirstRepeatStop;
            public readonly Failure FirstFailure;
            public bool Feasible => FirstFailure == Failure.None;

            internal Result(long peak, long final, int? overflow, int? repeat, Failure failure)
            {
                PeakSlots = peak;
                FinalSlots = final;
                FirstOverflowStop = overflow;
                FirstRepeatStop = repeat;
                FirstFailure = failure;
            }
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.");
        }

        private static void Register(Crate crate, HashSet<string> ids)
        {
            ValidateId(crate.Id);
            ValidateId(crate.BranchId);
            if (crate.Slots <= 0) throw new ArgumentOutOfRangeException(nameof(crate.Slots));
            if (!ids.Add(crate.Id)) throw new ArgumentException("Duplicate crate definition.");
        }

        // Stops are zero-based. Simulate the full plan, ignoring impossible repeat
        // issues so they cannot free slots twice. Invalid inputs throw before returning.
        public static (CargoFit.Verdict Status, Result? Operation) Evaluate(
            CargoFit.Feature? declared, long capacity, IReadOnlyList<Crate> full, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (full == null) throw new ArgumentNullException(nameof(full));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var manifest = new Dictionary<string, Crate>(StringComparer.Ordinal);
            var issued = new HashSet<string>(StringComparer.Ordinal);
            long used = 0;
            foreach (var crate in full)
            {
                Register(crate, ids);
                manifest.Add(crate.Id, crate);
                used = checked(used + crate.Slots);
            }

            long peak = used;
            int? overflow = used > capacity ? -1 : (int?)null;
            int? repeat = null;
            var failure = overflow.HasValue ? Failure.Capacity : Failure.None;
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                ValidateId(stop.BranchId);
                if (stop.IssueIds == null || stop.Returns == null)
                    throw new ArgumentException("Missing stop lists.", nameof(stops));

                foreach (var id in stop.IssueIds)
                {
                    ValidateId(id);
                    if (!manifest.TryGetValue(id, out var crate) || crate.BranchId != stop.BranchId)
                        throw new ArgumentException("Unknown full crate or wrong branch.", nameof(stops));
                    if (issued.Add(id)) used -= crate.Slots;
                    else
                    {
                        repeat ??= i;
                        if (failure == Failure.None) failure = Failure.AlreadyIssued;
                    }
                }

                foreach (var crate in stop.Returns)
                {
                    Register(crate, ids);
                    if (crate.BranchId != stop.BranchId)
                        throw new ArgumentException("Wrong return branch.", nameof(stops));
                    used = checked(used + crate.Slots);
                }
                peak = Math.Max(peak, used);
                if (used > capacity)
                {
                    overflow ??= i;
                    if (failure == Failure.None) failure = Failure.Capacity;
                }
            }
            return (fit.Status, new Result(peak, used, overflow, repeat, failure));
        }
    }
}
