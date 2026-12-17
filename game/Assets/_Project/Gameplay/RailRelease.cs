using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailRelease
    {
        public enum Outcome
        {
            MissingData, InvalidInput, Incompatible, NoAuthorization,
            WrongCompany, WrongTrailer, WrongTerminal, AlreadyUsed, TooEarly, Expired, Released
        }

        public sealed class Authorization
        {
            public readonly string Id, CompanyId, TrailerId, TerminalId;
            public readonly long FromMinute, UntilMinute;
            public bool Used { get; private set; }

            public Authorization(string id, string companyId, string trailerId, string terminalId,
                long fromMinute, long untilMinute, bool used)
            {
                Id = id;
                CompanyId = companyId;
                TrailerId = trailerId;
                TerminalId = terminalId;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Used = used;
            }

            internal void Consume() => Used = true;

            internal Outcome Check(string company, string trailer, string terminal, long minute)
            {
                if (CompanyId != company) return Outcome.WrongCompany;
                if (TrailerId != trailer) return Outcome.WrongTrailer;
                if (TerminalId != terminal) return Outcome.WrongTerminal;
                if (Used) return Outcome.AlreadyUsed;
                if (minute < FromMinute) return Outcome.TooEarly;
                if (minute >= UntilMinute) return Outcome.Expired;
                return Outcome.Released;
            }
        }

        // Simulation thread. Keep the same authorizations between attempts.
        // Lowest ordinal ID wins among eligible permits, or determines the refusal if none qualify.
        public static (CargoFit.Verdict Fit, Outcome Status, string AuthorizationId) TryRelease(
            string company, string trailer, string terminal, long minute,
            CargoFit.Feature? declared, IReadOnlyList<Authorization> authorizations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return (fit, Outcome.MissingData, null);
            if (fit == CargoFit.Verdict.Incompatible) return (fit, Outcome.Incompatible, null);
            if (company == null || trailer == null || terminal == null || authorizations == null)
                return (fit, Outcome.MissingData, null);
            if (minute < 0 || string.IsNullOrWhiteSpace(company) ||
                string.IsNullOrWhiteSpace(trailer) || string.IsNullOrWhiteSpace(terminal))
                return (fit, Outcome.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Authorization chosen = null;
            var status = Outcome.NoAuthorization;
            foreach (var permit in authorizations)
            {
                if (permit == null || permit.Id == null || permit.CompanyId == null ||
                    permit.TrailerId == null || permit.TerminalId == null)
                    return (fit, Outcome.MissingData, null);
                if (string.IsNullOrWhiteSpace(permit.Id) || !ids.Add(permit.Id) ||
                    string.IsNullOrWhiteSpace(permit.CompanyId) ||
                    string.IsNullOrWhiteSpace(permit.TrailerId) ||
                    string.IsNullOrWhiteSpace(permit.TerminalId) ||
                    permit.FromMinute < 0 || permit.UntilMinute <= permit.FromMinute)
                    return (fit, Outcome.InvalidInput, null);

                var result = permit.Check(company, trailer, terminal, minute);
                bool eligible = result == Outcome.Released;
                bool selectedEligible = status == Outcome.Released;
                if (chosen == null || (eligible != selectedEligible
                    ? eligible : string.CompareOrdinal(permit.Id, chosen.Id) < 0))
                {
                    chosen = permit;
                    status = result;
                }
            }

            // Only consume after validating the entire batch.
            if (status == Outcome.Released) chosen.Consume();
            return (fit, status, chosen?.Id);
        }
    }
}
