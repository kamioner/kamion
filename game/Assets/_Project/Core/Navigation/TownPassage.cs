using System.Collections.Generic;

namespace Game.Core.Navigation
{
    public static class TownPassage
    {
        /// <summary>
        /// Yields one stable ID per visit in travel order. A null or empty segment ID
        /// ends the current visit. Resolve display names only after grouping.
        /// </summary>
        public static IEnumerable<string> Visits(IEnumerable<string> segmentIds)
        {
            string previous = null;
            foreach (string id in segmentIds)
            {
                if (!string.IsNullOrEmpty(id) && id != previous)
                    yield return id;

                previous = id;
            }
        }
    }
}
