using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayDryTransfer
    {
        // Absolute simulation minutes, [From, To), without a midnight reset.
        public readonly struct Window
        {
            public readonly long From, To;

            public Window(long from, long to)
            {
                From = from;
                To = to;
            }

            internal bool Valid => From >= 0 && To > From;
        }

        public readonly struct Carton
        {
            public readonly string Id;
            public readonly Window Transfer;
            public readonly long LimitMinutes;

            public Carton(string id, Window transfer, long limitMinutes)
            {
                Id = id;
                Transfer = transfer;
                LimitMinutes = limitMinutes;
            }
        }

        public readonly struct Exposure
        {
            public readonly string Id;
            public readonly long WetMinutes;
            public readonly bool Exceeded;

            internal Exposure(Carton carton, long wetMinutes)
            {
                Id = carton.Id;
                WetMinutes = wetMinutes;
                Exceeded = wetMinutes > carton.LimitMinutes;
            }
        }

        // A blocked course has no exposures. Invalid operation data throws ArgumentException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Exposure> Exposures) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Carton> cartons, IReadOnlyList<Window> rain)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (cartons == null) throw new ArgumentNullException(nameof(cartons));
            if (rain == null) throw new ArgumentNullException(nameof(rain));
            if (cartons.Count == 0) throw new ArgumentException("No cartons.", nameof(cartons));

            var union = MergeRain(rain);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Exposure>(cartons.Count);
            foreach (var carton in cartons)
            {
                if (string.IsNullOrWhiteSpace(carton.Id) || carton.Id != carton.Id.Trim() ||
                    !ids.Add(carton.Id))
                    throw new ArgumentException("Invalid or duplicate carton ID.", nameof(cartons));
                if (!carton.Transfer.Valid || carton.LimitMinutes < 0)
                    throw new ArgumentException("Invalid transfer or limit.", nameof(cartons));

                long wet = 0;
                foreach (var period in union)
                {
                    if (period.From >= carton.Transfer.To) break;
                    if (period.To <= carton.Transfer.From) continue;
                    // Disjoint intersections together cannot exceed the transfer duration.
                    long start = Math.Max(period.From, carton.Transfer.From);
                    long end = Math.Min(period.To, carton.Transfer.To);
                    wet = checked(wet + (end - start));
                }
                results.Add(new Exposure(carton, wet));
            }
            return (status, results.AsReadOnly());
        }

        private static List<Window> MergeRain(IReadOnlyList<Window> rain)
        {
            var sorted = new List<Window>(rain);
            foreach (var period in sorted)
                if (!period.Valid) throw new ArgumentException("Invalid rain window.", nameof(rain));

            sorted.Sort((a, b) => a.From.CompareTo(b.From));
            var union = new List<Window>();
            foreach (var period in sorted)
            {
                int last = union.Count - 1;
                if (last < 0 || period.From > union[last].To)
                    union.Add(period);
                else if (period.To > union[last].To)
                    union[last] = new Window(union[last].From, period.To);
            }
            return union;
        }
    }
}
