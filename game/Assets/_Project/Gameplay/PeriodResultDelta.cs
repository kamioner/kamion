using System;

namespace Game.Gameplay
{
    public static class PeriodResultDelta
    {
        /// <summary>
        /// Returns current minus previous in PLN. Supply the original profile and
        /// inclusive simulation days for each result. Gaps between periods are allowed.
        /// </summary>
        public static bool TryCalculate(
            (Guid ProfileId, int FirstDay, int LastDay, CompanyPeriodResult Result) previous,
            (Guid ProfileId, int FirstDay, int LastDay, CompanyPeriodResult Result) current,
            out decimal deltaPln)
        {
            deltaPln = 0m;
            if (previous.Result == null || current.Result == null ||
                previous.ProfileId == Guid.Empty || previous.ProfileId != current.ProfileId)
                return false;

            if (previous.FirstDay < 0 || previous.FirstDay > previous.LastDay ||
                previous.LastDay >= current.FirstDay || current.FirstDay > current.LastDay ||
                previous.LastDay - previous.FirstDay != current.LastDay - current.FirstDay)
                return false;

            try
            {
                deltaPln = current.Result.CalculatedResultPln - previous.Result.CalculatedResultPln;
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }
    }
}
