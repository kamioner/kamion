using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryAxleStops
    {
        public enum Action { Load, Unload }
        public enum Outcome { Valid, InvalidData, AlreadyLoaded, NotLoaded, Overloaded }

        public readonly struct Axle
        {
            public readonly string Id;
            public readonly long BaseG, LimitG;

            public Axle(string id, long baseG, long limitG)
            {
                Id = id;
                BaseG = baseG;
                LimitG = limitG;
            }

            internal bool Valid => ValidId(Id) && BaseG >= 0 && LimitG > 0;
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly int FromFrontMm;

            public Pallet(string id, long massG, int fromFrontMm)
            {
                Id = id;
                MassG = massG;
                FromFrontMm = fromFrontMm;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id, PalletId;
            public readonly Action Operation;

            public Stop(string id, Action operation, string palletId)
            {
                Id = id;
                Operation = operation;
                PalletId = palletId;
            }
        }

        // Exact loads in grams are the respective moments divided by SpanMm.
        // A null StopId on overload identifies the initial, empty vehicle.
        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string StopId;
            public readonly Axle? Exceeded;
            public readonly decimal FrontGmm, RearGmm;
            public readonly int SpanMm;

            internal Result(Outcome status, string stopId, Axle? exceeded,
                decimal frontGmm, decimal rearGmm, int spanMm)
            {
                Status = status;
                StopId = stopId;
                Exceeded = exceeded;
                FrontGmm = frontGmm;
                RearGmm = rearGmm;
                SpanMm = spanMm;
            }
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Fit, Result? Plan) Check(CargoFit.Feature? declared,
            Axle front, Axle rear, int spanMm, IReadOnlyList<Pallet> pallets, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            var invalid = new Result(Outcome.InvalidData, null, null, 0, 0, 0);
            if (!front.Valid || !rear.Valid || front.Id == rear.Id || spanMm <= 0 ||
                pallets == null || stops == null) return (fit.Status, invalid);

            var definitions = new Dictionary<string, Pallet>(StringComparer.Ordinal);
            foreach (var p in pallets)
            {
                if (!ValidId(p.Id) || p.MassG <= 0 || p.FromFrontMm < 0 || p.FromFrontMm > spanMm ||
                    !definitions.TryAdd(p.Id, p)) return (fit.Status, invalid);
            }

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in stops)
            {
                if (!ValidId(s.Id) || !stopIds.Add(s.Id) || !ValidId(s.PalletId) ||
                    !definitions.ContainsKey(s.PalletId) ||
                    (s.Operation != Action.Load && s.Operation != Action.Unload))
                    return (fit.Status, invalid);
            }

            decimal f = (decimal)front.BaseG * spanMm;
            decimal r = (decimal)rear.BaseG * spanMm;
            decimal frontLimit = (decimal)front.LimitG * spanMm;
            decimal rearLimit = (decimal)rear.LimitG * spanMm;

            Axle? FirstExceeded()
            {
                if (f > frontLimit && (r <= rearLimit || string.CompareOrdinal(front.Id, rear.Id) < 0))
                    return front;
                if (r > rearLimit) return rear;
                return null;
            }

            var exceeded = FirstExceeded();
            if (exceeded.HasValue)
                return (fit.Status, new Result(Outcome.Overloaded, null, exceeded, f, r, spanMm));

            var aboard = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in stops)
            {
                var p = definitions[s.PalletId];
                bool load = s.Operation == Action.Load;
                if (!(load ? aboard.Add(p.Id) : aboard.Remove(p.Id)))
                    return (fit.Status, new Result(load ? Outcome.AlreadyLoaded : Outcome.NotLoaded,
                        s.Id, null, f, r, spanMm));

                // Before each stop loads are within limits. Even after one addition,
                // 2 * long.MaxValue * int.MaxValue fits exactly in decimal.
                decimal delta = load ? p.MassG : -p.MassG;
                f += delta * (spanMm - p.FromFrontMm);
                r += delta * p.FromFrontMm;
                exceeded = FirstExceeded();
                if (exceeded.HasValue)
                    return (fit.Status, new Result(Outcome.Overloaded, s.Id, exceeded, f, r, spanMm));
            }
            return (fit.Status, new Result(Outcome.Valid, null, null, f, r, spanMm));
        }
    }
}
