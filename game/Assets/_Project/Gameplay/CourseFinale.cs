using System;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using Game.UI.Skins;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// The end of a course: measures the drive, books the fuel, shows the payout screen and leads to the next pickup.
    /// DeliveryDockAdapter calls <see cref="Show"/> after a payment and once after loading a finished course.
    /// </summary>
    public sealed class CourseFinale : MonoBehaviour
    {
        // WORKING_VALUE: how often the screen looks for a nearby pickup until it finds one.
        const float SearchSeconds = 0.5f;
        const float DriveOffMs = 1f; // WORKING_VALUE

        NavStreamFollower navigation;
        VehicleBody truck;
        CabScreens cab;
        PayoutView view;
        DockReplay replay;
        public bool PlayingReplay => replay != null;
        int cardFrame = -1;
        PayoutCard card;
        NavTripData done, next;
        float searchIn;
        string refusal;
        readonly CourseMeter meter = new CourseMeter();
        readonly NextCourse course = new NextCourse();

        public void Initialize(NavStreamFollower follower, VehicleBody vehicle)
        {
            navigation = follower;
            truck = vehicle;
            if (follower && follower.nav) follower.nav.GuideToPickup = GuideOnly;
        }

        CabDisplaySource Cab()
        {
            if (cab == null && truck != null) cab = truck.GetComponent<CabScreens>();
            return cab != null ? cab.Source : null;
        }

        static bool IsOpen(DeliveryFlow flow) => flow != null &&
            flow.Current != DeliveryFlow.Stage.Unloaded && flow.Current != DeliveryFlow.Stage.Abandoned;

        void Update()
        {
            if (Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            if (navigation == null) return;
            var flow = navigation.Offers?.Active;
            if (IsOpen(flow))
            {
                var source = Cab();
                double km = source?.TripKm ?? 0, litres = source?.TripFuelLitres ?? 0;
                var nav = navigation.nav;
                if (meter.DeliveryId != flow.DeliveryId)
                {
                    meter.Begin(flow.DeliveryId, navigation.AcceptedId == flow.DeliveryId, km, litres);
                    if (nav) nav.YardSeconds = 0;
                }
                meter.Tick(Time.deltaTime, km, litres);
                if (nav)
                {
                    nav.CourseSeconds = meter.Seconds;
                    nav.CourseFromStart = meter.FromStart;
                    if (nav.DeliveryDock.HasValue) nav.YardSeconds += Time.deltaTime;
                }
                if (course.Current != NextCourse.Step.None) navigation.nav.StopTripChoiceRefresh?.Invoke();
                Close();
                return;
            }
            if (PlayingReplay) return;
            // Driving off is an answer too: the screen must not cover the road.
            if (card != null && truck != null && truck.Body.linearVelocity.sqrMagnitude > DriveOffMs * DriveOffMs) Close();
            if (card != null && next == null)
            {
                searchIn -= Time.unscaledDeltaTime;
                if (searchIn <= 0 && Search()) view.ShowCard(card);
            }
            Lead();
        }

        void OnDisable() => Close();
        void OnDestroy()
        {
            if (navigation && navigation.nav) navigation.nav.GuideToPickup = null;
            view?.Dispose();
        }

        bool guideOnly;

        void GuideOnly(NavTripData job)
        {
            if (job == null || IsOpen(navigation.Offers?.Active)) return;
            Close();
            EnsureView();
            guideOnly = true;
            next = job;
            course.Offer(job.id);
            Take();
        }

        Game.Controls.DriverInputMixer payoutInput;

        void ReleasePad()
        {
            if (payoutInput == null) return;
            payoutInput.NavigationButtons = null;
            payoutInput = null;
        }

        void Close()
        {
            ReleasePad();
            StopReplay();
            if (navigation && navigation.nav) navigation.nav.ShowingFinale = false;
            card = null;
            next = null;
            guideOnly = false;
            course.Reset();
            view?.Hide();
        }

        void StopReplay()
        {
            replay?.Dispose();
            replay = null;
        }

        void LateUpdate()
        {
            if (!PlayingReplay) return;
            try
            {
                if (replay.Continue()) return;
            }
            catch (Exception ex) { Debug.LogException(ex); }
            StopReplay();
            ShowPayout();
        }

        void ShowPayout()
        {
            // A late Submit from unloading or skipping must not also answer the new card.
            cardFrame = Time.frameCount;
            Search();
            if (TryGetComponent(out PcInputBridge input) && input.Bootstrap)
            {
                payoutInput = input.Bootstrap.Mixer;
                payoutInput.NavigationButtons = input.Pad;
            }
            view.ShowCard(card);
        }

        public void Show(CompanyProfile profile, DeliveryReceipt receipt, NavTripData trip, string label,
            DockTrail trail = null, DockEnvelope.Footprint dock = default)
        {
            Close();
            done = trip;
            bool justPaid = meter.DeliveryId == receipt.DeliveryId;
            var paid = new PayoutCard
            {
                JustPaid = justPaid, Payment = receipt.Payment.Value, MemoryBonus = receipt.MemoryBonus, Company = profile.DisplayName,
                Course = label, Whole = !justPaid || meter.FromStart
            };
            if (trip != null && Enum.TryParse<CargoPreset>(trip.cargoPreset, out var preset))
                paid.Freight = CargoPresets.DisplayNamePl(preset);
            if (justPaid)
            {
                if (TryGetComponent(out DockManoeuvre manoeuvre))
                    paid.DockResult = manoeuvre.ResultFor(receipt.DeliveryId);
                paid.Seconds = meter.Seconds;
                if (Cab() != null) paid.Km = meter.Km;
                try { Refill(profile); }
                catch (Exception ex)
                {
                    navigation.SaveError("Wypłata zapisana. Nie rozliczono paliwa.", ex,
                        () => Show(profile, receipt, trip, label, trail, dock));
                    return;
                }
            }
            try { Book(paid, profile, receipt); }
            catch (Exception ex)
            {
                if (!paid.Saved)
                {
                    navigation.SaveError("Nie odczytano rozliczenia", ex, () => Show(profile, receipt, trip, label, trail, dock));
                    return;
                }
                Debug.LogWarning("[CAREER] payout: " + ex.Message);
            }
            card = paid;
            if (navigation && navigation.nav) navigation.nav.ShowingFinale = true;
            EnsureView();
            // Only a live unload supplies the trail. On recovery the money is already in the ledger.
            if (trail != null && isActiveAndEnabled && truck && truck.Trailer && WorldStreamer.Active &&
                TryGetComponent(out DrivingLabBootstrap lab) && lab.mainCamera && lab.mainCamera.isActiveAndEnabled)
            {
                try
                {
                    replay = new DockReplay(this, lab.mainCamera, truck, trail, dock, WorldStreamer.Active);
                    replay.Start(view.Root);
                    return;
                }
                catch (Exception ex)
                {
                    StopReplay();
                    Debug.LogException(ex);
                }
            }
            ShowPayout();
        }

        // The payment is already final. A fuel problem must never hide it.
        void Refill(CompanyProfile profile)
        {
            var source = Cab();
            if (source == null) return;
            CourseFuel.Refill(profile.Fuel, meter, CabDisplaySource.FuelTankLitres, ref source.FuelLitres);
        }

        // Everything about money comes from the files, read back after the writes.
        void Book(PayoutCard paid, CompanyProfile profile, DeliveryReceipt receipt)
        {
            var ledger = profile.Ledger.Read();
            var saved = DeliveryReceipt.Find(ledger, receipt.DeliveryId);
            if (saved.State != DeliveryReceipt.Status.Paid || saved.Payment != paid.Payment)
                throw new System.IO.InvalidDataException("Brak zgodnej wypłaty w księdze.");
            var fuel = profile.Fuel.Read();
            foreach (var bought in fuel.Costs)
                if (bought.DeliveryId == receipt.DeliveryId)
                {
                    paid.FuelCost = (paid.FuelCost ?? 0) + bought.Cost;
                    paid.FuelLitres = (paid.FuelLitres ?? 0) + bought.Litres;
                }
            paid.Balance = fuel.NetBalance(ledger);
            paid.Saved = true;
            var progress = navigation.Progress(ledger);
            if (progress == null || done == null) return;
            var better = progress.RegularOffer(done.companyId);
            paid.Client = CareerCatalog.LoadDefault().Find(done.companyId)?.name;
            paid.ClientPaid = progress.Paid(done.companyId);
            paid.ClientNeeded = progress.Threshold;
            paid.ClientOffer = PayoutCard.Title(better?.label);
            paid.ClientOfferPay = better?.AgreedPln;
        }

        // The position is not known in the first frames after loading.
        bool Search()
        {
            searchIn = SearchSeconds;
            next = navigation.FindNextCourse(out double metres);
            if (next == null) return false;
            var client = CareerCatalog.LoadDefault().Find(next.companyId);
            card.NextTitle = PayoutCard.Title(next.label);
            card.NextPay = next.AgreedPln;
            card.NextClient = client?.name;
            card.NextAbout = client?.about;
            var history = navigation.nav.OfferHistory?.Invoke(next.id) ?? default;
            card.NextLastPayment = history.lastPayment;
            card.NextBonus = history.bonus;
            card.NextRegular = next.regular;
            card.NextMetres = metres - next.pickupRadiusM;
            card.WayBack = NextCourse.IsWayBack(done, next);
            course.Offer(next.id);
            return true;
        }

        /// <summary>The payout screen waits for an answer.</summary>
        internal bool ShowingCard => card != null && !PlayingReplay;
        public bool Waiting => ShowingCard && Time.frameCount != cardFrame;

        /// <summary>The main button of the payout screen, for a driving key or a pad button.</summary>
        public void Confirm()
        {
            if (!Waiting) return;
            view.ConfirmFocused();
        }

        void EnsureView() => view ??= new PayoutView(() => { if (Time.frameCount != cardFrame) Take(); },
            () => { if (Waiting) Close(); }, Cancel, () => { if (Waiting) TakeFromMemory(); });

        void Take() => Take(false);
        void TakeFromMemory() => Take(true);

        void Take(bool fromMemory)
        {
            if (!course.Take(fromMemory)) return;
            ReleasePad();
            card = null;
            navigation.GuideToPickup(next);
            Lead();
        }

        void Cancel()
        {
            navigation.nav.StopTripChoiceRefresh?.Invoke();
            Close();
        }

        void Lead()
        {
            if (next == null || course.Current == NextCourse.Step.None || course.Current == NextCourse.Step.Offered) return;
            // The open map pauses the game and runs its own offer scan.
            if (Time.timeScale == 0)
            {
                course.Interrupt();
                return;
            }
            var nav = navigation.nav;
            if (!navigation.ToPickup(next, out double metres, out double bearing) || metres > NextCourse.NearbyM * 1.5)
            {
                Cancel();
                return;
            }
            double edge = metres - next.pickupRadiusM;
            if (guideOnly)
            {
                view.ShowHint(edge <= 0 ? "Jesteś na miejscu. Otwórz zlecenia." : PayoutCard.PickupHint(edge, bearing), false);
                return;
            }
            switch (course.Tick(edge, truck.Body.linearVelocity.magnitude, Time.deltaTime, nav.TripChoicesPlanning,
                Array.IndexOf(nav.TripIds, next.id) >= 0, nav.ActiveCargoId))
            {
                case NextCourse.Command.Scan: nav.RefreshTripChoices?.Invoke(); break;
                case NextCourse.Command.Request:
                    (course.FromMemory ? nav.RequestMemoryTrip : nav.RequestTrip)?.Invoke(next.id);
                    break;
                case NextCourse.Command.CancelScan:
                    refusal = nav.CargoOfferStatus;
                    if (string.IsNullOrEmpty(refusal) || refusal == NavText.CargoReady) refusal = "Przestaw zestaw o kilka metrów.";
                    refusal = "Nie przyjęto kursu. " + refusal;
                    nav.StopTripChoiceRefresh?.Invoke();
                    break;
            }
            // An accepted course closes this line in the next Update.
            if (course.Current == NextCourse.Step.Accepted) return;
            bool refused = course.Current == NextCourse.Step.Refused;
            string text = refused ? refusal
                : course.Current == NextCourse.Step.Checking ? "Odbieram zlecenie…"
                : PayoutCard.PickupHint(edge, bearing);
            view.ShowHint(text, refused);
        }
    }
}
