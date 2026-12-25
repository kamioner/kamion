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
        public int lengthM, seconds;
        public int[] route = Array.Empty<int>();
        /// <summary>Main roads around the route, only as a background.</summary>
        public Line[] roads = Array.Empty<Line>();

        /// <summary>"10,1 km, ok. 12 min"</summary>
        public string Text => (lengthM / 1000.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') +
            " km, ok. " + Math.Max(1, (int)Math.Round(seconds / 60.0)) + " min";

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

    /// <summary>Resources/Nav/first_course.authored.json: which job the "Pierwszy kurs" button starts.</summary>
    [Serializable]
    public sealed class FirstCourseData
    {
        public string tripId = "";
        /// <summary>Optional sentence on the card, "" = none.</summary>
        public string intro = "";
    }
}
