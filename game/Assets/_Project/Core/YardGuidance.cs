namespace Game.Core
{
    public enum YardCue
    {
        RoadGoal,
        FindBay,
        StopAtBay
    }

    /// <summary>Wskazówka dla aktywnego kursu. Nie potwierdza wykonania dostawy.</summary>
    public readonly struct YardGuidance
    {
        public readonly YardCue Code;
        public readonly string BayId;

        private YardGuidance(YardCue code, string bayId)
        {
            Code = code;
            BayId = bayId;
        }

        /// <summary>
        /// Odległości od granic placu i przypisanego stanowiska w metrach, dodatnie wewnątrz.
        /// Na linii bramy nadal obowiązuje cel drogowy (BayId == null).
        /// Krawędź stanowiska należy do strefy postoju.
        /// </summary>
        public static YardGuidance Evaluate(double yardDepthM, double bayDepthM, string bayId)
        {
            if (!double.IsFinite(yardDepthM) || yardDepthM <= 0 || string.IsNullOrWhiteSpace(bayId))
                return new YardGuidance(YardCue.RoadGoal, null);

            var code = double.IsFinite(bayDepthM) && bayDepthM >= 0
                ? YardCue.StopAtBay
                : YardCue.FindBay;
            return new YardGuidance(code, bayId);
        }
    }
}
