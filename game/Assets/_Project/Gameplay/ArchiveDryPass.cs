using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveDryPass
    {
        public readonly struct Trip
        {
            public readonly string Id;
            public readonly long LoadedMinutes, ReturnMinutes;

            public Trip(string id, long loadedMinutes, long returnMinutes)
            {
                Id = id;
                LoadedMinutes = loadedMinutes;
                ReturnMinutes = returnMinutes;
            }
        }

        public readonly struct Window
        {
            public readonly string Id;
            public readonly long From, Until;

            public Window(string id, long from, long until)
            {
                Id = id;
                From = from;
                Until = until;
            }
        }

        public sealed class Schedule
        {
            public IReadOnlyList<(string TripId, long Start)> Starts { get; }
            public string FirstImpossibleId { get; }

            internal Schedule(List<(string, long)> starts, string firstImpossibleId)
            {
                Starts = starts.AsReadOnly();
                FirstImpossibleId = firstImpossibleId;
            }
        }

        // Continuous simulation minute numbers, including across midnight.
        // Null plan means CargoFit blocked the operation. Invalid manifests throw
        // ArgumentException; unrepresentable times throw OverflowException.
        public static (CargoFit.Verdict Status, Schedule Plan) PlanTrips(
            CargoFit.Feature? declared, long ready, IReadOnlyList<Trip> trips,
            IReadOnlyList<Window> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (ready < 0) throw new ArgumentOutOfRangeException(nameof(ready));
            if (trips == null) throw new ArgumentNullException(nameof(trips));
            if (windows == null) throw new ArgumentNullException(nameof(windows));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var trip in trips)
            {
                if (!ValidId(trip.Id) || !ids.Add(trip.Id) ||
                    trip.LoadedMinutes <= 0 || trip.ReturnMinutes < 0)
                    throw new ArgumentException("Invalid or duplicate trip.", nameof(trips));
            }

            ids.Clear();
            var dry = new List<Window>(windows);
            foreach (var window in dry)
            {
                if (!ValidId(window.Id) || !ids.Add(window.Id) ||
                    window.From < 0 || window.Until <= window.From)
                    throw new ArgumentException("Invalid or duplicate window.", nameof(windows));
            }
            dry.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            // Merge touching or overlapping intervals in the private copy.
            int count = 0;
            for (int i = 0; i < dry.Count; i++)
            {
                var window = dry[i];
                if (count == 0 || dry[count - 1].Until < window.From)
                    dry[count++] = window;
                else
                {
                    var previous = dry[count - 1];
                    dry[count - 1] = new Window(previous.Id, previous.From,
                        Math.Max(previous.Until, window.Until));
                }
            }

            var starts = new List<(string, long)>();
            int index = 0;
            for (int i = 0; i < trips.Count; i++)
            {
                var trip = trips[i];
                // Later trips cannot use a window skipped by this one.
                while (index < count)
                {
                    ready = Math.Max(ready, dry[index].From);
                    if (trip.LoadedMinutes <= dry[index].Until - ready) break;
                    index++;
                }
                if (index == count) return (fit.Status, new Schedule(starts, trip.Id));

                starts.Add((trip.Id, ready));
                if (i + 1 < trips.Count)
                    ready = checked(ready + trip.LoadedMinutes + trip.ReturnMinutes);
            }
            return (fit.Status, new Schedule(starts, null));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
