using System;
using Game.Core;
using Game.Telemetry;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;

namespace Game.UI.Skins.M10
{
    // One instance per screen/offer. The host supplies Gameplay commands and
    // refreshes observations after physics, never setting the latch from UI.
    public sealed class M10Model
    {
        public readonly string Page;
        public string First { get; private set; }
        public string Second { get; private set; }
        public string Notice { get; private set; }
        public event Action Changed;
        Action primary, check;
        bool pending;
        TrailerBody trailer;

        public M10Model(string page) => Page = page;
        public bool Available => !string.IsNullOrWhiteSpace(First) && !string.IsNullOrWhiteSpace(Second);
        public bool CanRun => Available && primary != null && !pending;
        public bool CanCheck => Available && check != null;

        public void Update(string first, string second, Action run, Action inspect = null, string notice = null)
        {
            if (First == first && Second == second && primary == run && check == inspect && Notice == notice) return;
            First = first;
            Second = second;
            primary = run;
            check = inspect;
            Notice = notice;
            Changed?.Invoke();
        }

        public void Diagnostics(DiagnosticsSampler sampler, string scenario, DiagnosticsOverlay overlay)
        {
            Update(sampler ? $"{sampler.Snapshot.Frames.MeanFps:F1} kl./s" : null, scenario,
                overlay ? () => { overlay.SetVisible(!overlay.Visible); Diagnostics(sampler, scenario, overlay); } : null,
                notice: overlay && overlay.Visible ? "Nakładka włączona" : "Nakładka wyłączona");
        }

        public void Offer(NavigationService nav, string id, string place)
        {
            int i = nav && !string.IsNullOrWhiteSpace(id) ? Array.IndexOf(nav.TripIds, id) : -1;
            Update(i >= 0 && i < nav.TripLabels.Length ? nav.TripLabels[i] : null, place,
                nav && nav.RequestTrip != null && !nav.TripChoicesPlanning ? () =>
                {
                    if (nav && !nav.TripChoicesPlanning && Array.IndexOf(nav.TripIds, id) >= 0 && nav.RequestTrip != null)
                        nav.RequestTrip(id);
                    else ReservationRejected("Oferta niedostępna");
                } : null, notice: nav ? nav.CargoOfferStatus : null);
        }

        // RequestTrip returns void. Close on confirmation or explicitly unlock on rejection.
        public void ReservationRejected(string reason)
        {
            pending = false;
            Notice = reason;
            Changed?.Invoke();
        }

        public void Approach(string gate, YardGuidance cue, Action guide)
        {
            Update(gate, cue.Code == YardCue.RoadGoal ? "Za bramą" : cue.BayId,
                cue.Code == YardCue.StopAtBay ? null : guide,
                notice: cue.Code == YardCue.StopAtBay ? "Zatrzymaj zestaw" : null);
        }

        public void Observe(VehicleBody truck, Action connect, Action inspect)
        {
            var current = truck ? truck.Trailer : null;
            string id = !current ? null : current == trailer ? First : current.GetEntityId().ToString();
            trailer = current;
            bool coupled = truck && truck.Coupled;
            Update(id, coupled ? "Zamknięty" : "Otwarty", coupled ? null : connect, inspect);
        }

        public void Run()
        {
            if (!CanRun) return;
            var command = primary;
            if (Page == "przyjecie")
            {
                pending = true;
                Notice = "Oczekiwanie na potwierdzenie";
                Changed?.Invoke();
            }
            command();
        }

        public void Check() { if (CanCheck) check(); }
    }
}
