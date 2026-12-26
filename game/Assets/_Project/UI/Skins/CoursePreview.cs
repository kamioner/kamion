using System;
using System.Globalization;

namespace Game.UI.Skins
{
    /// <summary>Resources/Nav/course_previews.json, written by tools/nav-runner (CoursePreviewTests) with the GPS planner.</summary>
    [Serializable]
    public sealed class CoursePreviewData
    {
        public const string Schema = "truck-sim-pl/course-previews/1";
        public string schema = Schema;
        public CoursePreview[] previews = Array.Empty<CoursePreview>();

        public CoursePreview Find(string id)
        {
            foreach (var preview in previews ?? Array.Empty<CoursePreview>())
                if (preview != null && preview.id == id) return preview;
            return null;
        }
    }

    /// <summary>The whole planned route of one job: length, time and the line for the map (EPSG:2180, metres).</summary>
    [Serializable]
    public sealed class CoursePreview
    {
        [Serializable]
        public sealed class Line { public int[] xy = Array.Empty<int>(); }

        public string id;
        public string features;
        public string CardRoad => string.IsNullOrEmpty(features) ? Text : Text + "\n" + features;
        public int lengthM, seconds;
        public int[] route = Array.Empty<int>();
        /// <summary>Main roads around the route, only as a background.</summary>
        public Line[] roads = Array.Empty<Line>();

        // WORKING_VALUE: allow three minutes in the yard. DW678 at 1x took 33 min
        // from the depot (589 s GPS), 15 min 12 s from the takeover (352 s GPS).
        // Keep the previous estimate on routes without a measured run.
        const double YardSeconds = 180;
        static double LoadedTimeFactor(string id) => id switch
        {
            "etap2-powrot" or "etap2-powrot-staly" => 3.0,
            "przejmij-zestaw" => 2.1,
            _ => 1.5
        };

        // The card, the map and both clocks estimate completion including the manoeuvre.
        // Once the yard takes over from navigation, spend the allowance only once.
        public static int MinutesLeft(string cargoId, double gpsSeconds, double yardSeconds = 0)
        {
            double seconds = Math.Max(0, gpsSeconds) * LoadedTimeFactor(cargoId) + Math.Max(0, YardSeconds - yardSeconds);
            return (int)Math.Ceiling(seconds / 60);
        }
        public string Text
        {
            get
            {
                string distance = (lengthM / 1000.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " km";
                if (seconds <= 0) return distance;
                int minutes = MinutesLeft(id, seconds);
                return distance + ", ok. " + minutes + " min";
            }
        }

        /// <summary>Uniform scale and offset which fit the whole route in a width x height box with a margin; y grows down.</summary>
        public (float scale, float dx, float dy) Fit(float width, float height, float margin)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            for (int i = 0; i + 1 < route.Length; i += 2)
            {
                minX = Math.Min(minX, route[i]); maxX = Math.Max(maxX, route[i]);
                minY = Math.Min(minY, route[i + 1]); maxY = Math.Max(maxY, route[i + 1]);
            }
            if (minX > maxX || width <= 2 * margin || height <= 2 * margin) return (0f, 0f, 0f);
            double scale = Math.Min((width - 2 * margin) / Math.Max(1.0, maxX - minX), (height - 2 * margin) / Math.Max(1.0, maxY - minY));
            return ((float)scale, (float)(width / 2 - scale * (minX + (double)maxX) / 2), (float)(height / 2 + scale * (minY + (double)maxY) / 2));
        }
    }
}
