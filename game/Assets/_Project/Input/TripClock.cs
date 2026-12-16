using System;
using UnityEngine;

namespace Game.Controls
{
    [Serializable]
    public sealed class TripClock
    {
        const int SecondsPerDay = 24 * 60 * 60;
        [SerializeField] int startMinute;
        [SerializeField] double elapsedSeconds;
        [NonSerialized] GameClock face;

        public TripClock(int startMinute)
        {
            if (startMinute < 0 || startMinute >= SecondsPerDay / 60)
                throw new ArgumentOutOfRangeException(nameof(startMinute));
            this.startMinute = startMinute;
        }

        public int StartMinute => startMinute;
        public double ElapsedSeconds => elapsedSeconds;
        public int Day => DayAt(elapsedSeconds);

        // Receipts use elapsed simulation seconds from the same origin as the clock.
        public int DayAt(double seconds, int reportHour = 0)
        {
            if (!(seconds >= 0) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (reportHour < 0 || reportHour >= 24)
                throw new ArgumentOutOfRangeException(nameof(reportHour));
            return checked(1 + (int)Math.Floor((seconds + startMinute * 60 - reportHour * 3600) / SecondsPerDay));
        }

        public double Minutes
        {
            get
            {
                if (face == null)
                {
                    face = new GameClock();
                    face.Advance(0, startMinute);
                    face.Advance(elapsedSeconds % SecondsPerDay, startMinute);
                }
                return face.Minutes;
            }
        }

        public void Advance(double simulationSeconds, bool paused = false)
        {
            if (paused) return;
            if (!(simulationSeconds >= 0)) throw new ArgumentOutOfRangeException(nameof(simulationSeconds));
            DayAt(elapsedSeconds + simulationSeconds);
            elapsedSeconds += simulationSeconds;
            face = null;
        }
    }
}
