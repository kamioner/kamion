using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferLane
    {
        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyList<string> Prefix { get; }
            public IReadOnlyList<string> SetAside { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Result(CargoFit.Verdict status, List<string> prefix,
                List<string> setAside, List<string> missing)
            {
                Status = status;
                Prefix = prefix.AsReadOnly();
                SetAside = setAside.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Exit first. Unit IDs are unique in the lane. Requests have set semantics.
        // Invalid compatible inputs throw ArgumentException. Missing IDs sort ordinally.
        public static Result Plan(IReadOnlyList<string> lane, IReadOnlyList<string> requested,
            CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var prefix = new List<string>();
            var setAside = new List<string>();
            var missing = new List<string>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, prefix, setAside, missing);

            if (lane == null) throw new ArgumentNullException(nameof(lane));
            if (requested == null) throw new ArgumentNullException(nameof(requested));

            var wanted = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < requested.Count; i++)
            {
                string id = requested[i];
                Validate(id, nameof(requested));
                wanted.Add(id);
            }

            var present = new HashSet<string>(StringComparer.Ordinal);
            int length = 0;
            for (int i = 0; i < lane.Count; i++)
            {
                string id = lane[i];
                Validate(id, nameof(lane));
                if (!present.Add(id))
                    throw new ArgumentException("Duplicate unit ID.", nameof(lane));
                // i < Count, so the exclusive end fits even for Count == int.MaxValue.
                if (wanted.Contains(id)) length = i + 1;
            }

            for (int i = 0; i < length; i++)
            {
                string id = lane[i];
                prefix.Add(id);
                if (!wanted.Remove(id)) setAside.Add(id);
            }
            missing.AddRange(wanted);
            missing.Sort(StringComparer.Ordinal);
            return new Result(status, prefix, setAside, missing);
        }

        static void Validate(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Expected a nonblank unit ID.", parameter);
        }
    }
}
