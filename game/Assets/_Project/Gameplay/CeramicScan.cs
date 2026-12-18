using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicScan
    {
        public readonly struct Carton
        {
            public readonly string Code;
            public readonly string StopId;

            public Carton(string code, string stopId)
            {
                Code = code;
                StopId = stopId;
            }
        }

        public enum Outcome { Skipped, InvalidData, NoCartonsForStop, Compared }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<string> Issued { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Unknown { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Repeated { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<string> issued = null, List<string> foreign = null,
                List<string> unknown = null, List<string> missing = null,
                List<string> repeated = null)
            {
                Fit = fit;
                Status = status;
                Issued = Freeze(issued);
                Foreign = Freeze(foreign);
                Unknown = Freeze(unknown);
                Missing = Freeze(missing);
                Repeated = Freeze(repeated);
            }

            static IReadOnlyList<string> Freeze(List<string> codes)
            {
                if (codes == null) return Array.Empty<string>();
                return codes.AsReadOnly();
            }
        }

        // Array order is scan order. Only the first occurrence can issue a carton.
        public static Result Compare(CargoFit.Feature? declared, string stopId,
            Carton[] manifest, string[] scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            if (string.IsNullOrWhiteSpace(stopId) || manifest == null || scans == null)
                return new Result(fit, Outcome.InvalidData);

            var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
            var expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (var carton in manifest)
            {
                if (string.IsNullOrWhiteSpace(carton.Code) ||
                    string.IsNullOrWhiteSpace(carton.StopId) ||
                    !destinations.TryAdd(carton.Code, carton.StopId))
                    return new Result(fit, Outcome.InvalidData);

                if (carton.StopId == stopId) expected.Add(carton.Code);
            }

            var issued = new List<string>();
            var foreign = new List<string>();
            var unknown = new List<string>();
            var repeated = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string code in scans)
            {
                if (string.IsNullOrWhiteSpace(code))
                    return new Result(fit, Outcome.InvalidData);

                if (!seen.Add(code)) repeated.Add(code);
                else if (!destinations.TryGetValue(code, out string destination)) unknown.Add(code);
                else if (destination != stopId) foreign.Add(code);
                else
                {
                    expected.Remove(code);
                    issued.Add(code);
                }
            }

            var missing = new List<string>(expected);
            missing.Sort(StringComparer.Ordinal);
            var status = issued.Count == 0 && missing.Count == 0
                ? Outcome.NoCartonsForStop : Outcome.Compared;
            return new Result(fit, status, issued, foreign, unknown, missing, repeated);
        }
    }
}
