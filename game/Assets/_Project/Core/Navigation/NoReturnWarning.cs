namespace Game.Core.Navigation
{
    /// <summary>B-104: one warning per visit to the ADR 0168 no-return zone.</summary>
    public struct NoReturnWarning
    {
        const float DisplaySeconds = 5f; // WORKING_VALUE: check readability in the cab.
        bool m_Inside;
        float m_HideAt;

        public bool Visible(float now) => now < m_HideAt;

        /// <summary>Returns true on a free-driving entry. An unmatched sample keeps the last known zone
        /// membership so temporary loss of road matching does not repeat the warning.</summary>
        public bool Sample(RouteGraph graph, int edge, bool hasDestination, float now)
        {
            if (hasDestination) m_HideAt = 0f;
            if (edge < 0) return false;

            bool inside = graph.EdgeNoReturn(edge);
            bool entered = inside && !m_Inside;
            m_Inside = inside;
            if (!inside) m_HideAt = 0f;
            if (!entered || hasDestination) return false;

            m_HideAt = now + DisplaySeconds;
            return true;
        }
    }
}
