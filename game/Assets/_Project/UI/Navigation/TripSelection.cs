using System;

namespace Game.UI.Navigation
{
    /// <summary>Ordinary trips cycle immediately. An active cargo trip requires an explicit replacement.</summary>
    public sealed class TripSelection
    {
        NavTrip m_Cargo;
        string m_Proposal;

        public void Reset()
        {
            m_Cargo = null;
            m_Proposal = null;
        }

        public int ProposalIndex(NavTrip active, string[] ids)
        {
            if (m_Proposal == null) return -1;
            int index = active == m_Cargo && ids != null ? Array.IndexOf(ids, m_Proposal) : -1;
            if (index < 0) Reset();
            return index;
        }

        public bool CanCycle(NavTrip active, string[] ids) =>
            ids != null && (active?.Strict == true ? NextReplacement(active, ids, 0) >= 0 : ids.Length > 0);

        public void Cycle(NavTrip active, string[] ids, Action<string> request)
        {
            if (ids == null || ids.Length == 0 || request == null) return;
            if (active?.Strict == true)
            {
                int next = NextReplacement(active, ids, ProposalIndex(active, ids) + 1);
                if (next < 0) Reset();
                else
                {
                    m_Cargo = active;
                    m_Proposal = ids[next];
                }
                return;
            }

            int current = active == null ? ids.Length : Array.IndexOf(ids, active.Id);
            int nextOrdinary = (current + 1) % (ids.Length + 1);
            request(nextOrdinary < ids.Length ? ids[nextOrdinary] : null);
        }

        public void Confirm(NavTrip active, string[] ids, Action<string> request)
        {
            int index = ProposalIndex(active, ids);
            if (index >= 0) request?.Invoke(ids[index]);
        }

        public void Clear(Action clearRoute)
        {
            Reset();
            clearRoute();
        }

        static int NextReplacement(NavTrip active, string[] ids, int start)
        {
            for (int i = start; i < ids.Length; i++)
                if (!string.IsNullOrEmpty(ids[i]) && ids[i] != active.Id) return i;
            return -1;
        }
    }
}
