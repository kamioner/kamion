using System;
using System.Text;
using Game.Core;

namespace Game.UI.Skins.M14
{
    // One immutable offer or recovery snapshot. Host commands report success
    // only after committing and must recheck the active profile and permissions.
    public sealed class M14Model
    {
        public readonly string Page, First, Second;
        internal readonly Func<bool> Accept, Keep;
        public bool Completed { get; private set; }
        public string Message { get; private set; }

        M14Model(string page, string first, string second, Func<bool> accept, Func<bool> keep = null)
        {
            Page = page;
            First = first;
            Second = second;
            Accept = accept;
            Keep = keep;
            Message = accept == null && keep == null ? "Brak dostępnej operacji." : "";
        }

        // Pass only previously published headers, never the interrupted generation.
        public static M14Model FromHeaders(string reason, int? version, Func<bool> retry,
            string profile, System.Collections.Generic.IEnumerable<SaveCohort.Header> published,
            Func<SaveCohort, bool> keep)
        {
            Func<bool> previous = null;
            if (keep != null && SaveCohort.TrySelect(profile, published, out var cohort, out _))
                previous = () => keep(cohort);
            return SaveError(reason, version, retry, previous);
        }

        public static M14Model SaveError(string reason, int? version, Func<bool> retry, Func<bool> keepPrevious)
        {
            bool pending = !string.IsNullOrWhiteSpace(reason);
            return new M14Model("blad-zapisu", pending ? reason : "Brak wstrzymanego zapisu",
                version?.ToString() ?? "Nieznana",
                pending && version == DriveCheckpoint.CurrentVersion ? retry : null,
                pending ? keepPrevious : null);
        }

        public static M14Model Recover(string profileDirectory, Func<RouteBookmark, bool> restore,
            Func<string, string> stopName = null)
        {
            if (!RouteBookmark.TryLoad(profileDirectory, out var saved))
                return new M14Model("odzyskanie-planu", "Brak kompletnego planu", null, null);
            var lines = new StringBuilder();
            for (int i = 0; i < saved.StopIds.Count; i++)
            {
                if (i > 0) lines.AppendLine();
                string id = saved.StopIds[i];
                lines.Append(i + 1).Append(". ").Append(stopName?.Invoke(id) ?? id);
                if (i == saved.VisitIndex) lines.Append("  •  bieżący postój");
            }
            return new M14Model("odzyskanie-planu", lines.ToString(), null,
                restore == null ? null : () => restore(saved));
        }

        public static M14Model Staff(string candidate, string rateWithUnit, Func<bool> hire,
            decimal? balancePln = null, decimal? dueOnHirePln = null)
        {
            bool present = !string.IsNullOrWhiteSpace(candidate);
            // DeliveryLedger.Read().Balance comes through the gameplay host.
            // Compare only the amount due at signing, never the periodic rate.
            bool covered = !dueOnHirePln.HasValue || (dueOnHirePln >= 0 && balancePln >= dueOnHirePln);
            if (present && !covered)
                return new M14Model("kadra", candidate, rateWithUnit, null)
                {
                    Message = balancePln < dueOnHirePln ? "Brak środków na zatrudnienie." : "Nie potwierdzono kosztu zatrudnienia."
                };
            return new M14Model("kadra", present ? candidate : "Brak kandydatów",
                present ? rateWithUnit : null, present && !string.IsNullOrWhiteSpace(rateWithUnit) ? hire : null);
        }

        public static M14Model Garage(BootRegionChoice region, int spaces, Func<bool> buy)
        {
            bool present = !string.IsNullOrWhiteSpace(region.Id);
            return new M14Model("garaze", present ? region.Label : "Brak ofert",
                present && spaces > 0 ? spaces.ToString() : null,
                present && region.Available && spaces > 0 ? buy : null);
        }

        internal void Execute(Func<bool> command)
        {
            if (Completed || command == null) return;
            Completed = command();
            Message = Completed ? "" : "Nie udało się wykonać operacji. Spróbuj ponownie.";
        }
    }
}
