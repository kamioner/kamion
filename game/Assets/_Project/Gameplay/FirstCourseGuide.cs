using System;

namespace Game.Gameplay
{
    /// <summary>
    /// Leads a new player through the first paid delivery: one short hint at a time, shown when it is needed and gone once
    /// done. Pure logic (no Unity types), tested by tools/first-course-runner. <see cref="FirstCourseCoach"/> feeds it.
    /// </summary>
    public sealed class FirstCourseGuide
    {
        /// <summary>Stored as int; do not renumber.</summary>
        public enum Status { New = 0, InProgress = 1, Finished = 2, NotNeeded = 3 }

        public enum Step
        {
            None, Offer, Welcome, ReleaseBrake, SelectDrive, DriveOff, FollowGps, BrakeEarly, SwingWide,
            StopAtReverseStart, StopHere, SelectReverse, ReverseSlowly, ParkAtDock, ConfirmUnload, Payout
        }

        /// <summary>What the dock adapter is asking for now. Adjust = its own, more precise message stays.</summary>
        public enum Dock { None, Setup, BackUp, Adjust, Stop, Park, Ready }

        /// <summary>Hints already followed. They never come back. Stored; do not renumber.</summary>
        [Flags]
        public enum Learnt { None = 0, Release = 1, DriveOff = 2, Gps = 4, Brake = 8, Wide = 16,
            ReverseStart = 32, Reverse = 64, Backing = 128, DockStop = 256, Park = 512, Welcome = 1024, All = 2047 }

        public struct Observation
        {
            /// <summary>An accepted delivery that is neither paid nor abandoned.</summary>
            public bool Course;
            /// <summary>The delivery this session was driving has been paid.</summary>
            public bool Paid;
            /// <summary>The proposed course can be taken here (session started from the menu entry).</summary>
            public bool OfferHere;
            public bool ParkingBrake, Drive, Reverse;
            /// <summary>Signed, forward positive.</summary>
            public float SpeedKmh;
            public bool OnRoute, TurnAhead, VoiceBusy, RoadBusy, HintsHidden;
            public float GpsSpeedMs;
            /// <summary>The next manoeuvre needs a low speed / makes the trailer cut the corner.</summary>
            public bool SlowTurn, SharpTurn;
            public float TurnM;
            public Dock Dock;
            public DockTries Tries;
        }

        // All thresholds WORKING_VALUE until a new player has driven the course.
        public const float OfferSeconds = 20f, PayoutSeconds = 12f, WelcomeSeconds = 5f, BackingM = 8f;
        public const float GpsMetres = 150f, GpsSeconds = 6f;
        public const float FastKmh = 30f, SlowKmh = 25f, WideM = 200f, AtTurnM = 25f;
        const float MovingKmh = 5f, ComfortDecel = 1f, ReactionS = 3f, RollingKmh = 1f;

        public Status State { get; private set; }
        public Learnt Done { get; private set; }
        public Step Current { get; private set; }
        /// <summary>Changes whenever something worth saving changed.</summary>
        public int Version { get; private set; }

        float m_OfferS, m_PayoutS, m_GpsM, m_GpsS, m_WelcomeS, m_LastTurnM = float.PositiveInfinity;
        bool m_BrakeShown, m_WideShown;

        public FirstCourseGuide(Status state = Status.New, Learnt done = Learnt.None)
        {
            State = state;
            Done = done & Learnt.All;
        }

        /// <summary>Still something to teach (menu entry, observation of the drive).</summary>
        public bool Pending => State == Status.New || State == Status.InProgress;

        // The dock owns its own line. On the road, finish the voice announcement and
        // keep the final approach to a turn clear (WORKING_VALUE: at least 50 m or 5 s).
        public static Step VisibleStep(Step step, bool atDock, bool speaking, bool turnAhead, float metres, float speedMs)
        {
            if (atDock) return step;
            if (speaking) return Step.None;
            bool driving = step == Step.FollowGps || step == Step.BrakeEarly || step == Step.SwingWide;
            return driving && turnAhead && metres <= Math.Max(50f, speedMs * 5f) ? Step.None : step;
        }

        /// <summary>A save that already has deliveries but no guide progress belongs to an experienced player.</summary>
        public void SkipIfExperienced(int deliveries, bool firstCourseRequested = false)
        {
            // Restart clears the guide file, but the ledger still contains abandoned attempts.
            if (firstCourseRequested) return;
            if (State == Status.New && Done == Learnt.None && deliveries > 0) Set(Status.NotNeeded);
        }

        public static float BrakeDistanceM(float speedKmh)
        {
            float v = Math.Max(0f, speedKmh) / 3.6f;
            return v * ReactionS + v * v / (2f * ComfortDecel);
        }

        /// <summary>One frame of simulated time. No allocation.</summary>
        public Step Tick(in Observation o, float dt)
        {
            var candidate = Next(o, dt);
            Current = o.HintsHidden ? Step.None : VisibleStep(candidate, o.Dock != Dock.None, o.VoiceBusy || o.RoadBusy,
                o.OnRoute && (o.TurnAhead || o.SlowTurn || o.SharpTurn), o.TurnM, o.GpsSpeedMs);
            // A suppressed instruction cannot count as a lesson on passing the turn.
            if (Current == Step.SwingWide) m_WideShown = true;
            if (Current == Step.BrakeEarly) m_BrakeShown = true;
            return Current;
        }

        Step Next(in Observation o, float dt)
        {
            if (State == Status.Finished)
            {
                if (o.Course) m_PayoutS = 0f;
                if (m_PayoutS <= 0f) return Step.None;
                m_PayoutS -= dt;
                return Step.Payout;
            }
            if (State == Status.NotNeeded) return Step.None;
            if (State == Status.New)
            {
                if (!o.Course)
                {
                    if (!o.OfferHere || m_OfferS >= OfferSeconds) return Step.None;
                    m_OfferS += dt;
                    return Step.Offer;
                }
                Set(Status.InProgress);
            }
            else if (!o.Course)
            {
                if (o.Paid)
                {
                    Set(Status.Finished);
                    m_PayoutS = PayoutSeconds;
                    return Step.Payout;
                }
                // Given up. The menu offers it again, this session stays quiet.
                m_OfferS = OfferSeconds;
                Set(Status.New);
                return Step.None;
            }

            if (!o.ParkingBrake) Learn(Learnt.Release);
            if (o.SpeedKmh > MovingKmh) Learn(Learnt.DriveOff | Learnt.Welcome);
            return o.Dock != Dock.None ? AtDock(o) : OnRoad(o, dt);
        }

        // Learnt steps return None, so the usual dock line of the game takes over.
        Step AtDock(in Observation o)
        {
            if (o.Dock == Dock.Setup) return Has(Learnt.ReverseStart) ? Step.None : Step.StopAtReverseStart;
            if (o.Dock != Dock.Adjust) Learn(Learnt.ReverseStart);
            if (o.Reverse) Learn(Learnt.Reverse);
            if (o.Dock == Dock.Stop || o.Dock == Dock.Park || o.Dock == Dock.Ready) Learn(Learnt.Reverse | Learnt.Backing);
            if (o.Dock == Dock.Park || o.Dock == Dock.Ready) Learn(Learnt.DockStop);
            switch (o.Dock)
            {
                case Dock.BackUp:
                    // Recovery parks the rig in drive, even if the player already learnt both controls.
                    if (o.Tries?.HandedOver == true) return Step.None;
                    bool retry = o.Tries?.Failed > 0 && !o.Tries.Trying;
                    if (o.ParkingBrake) return Step.ReleaseBrake;
                    if (!Has(Learnt.Reverse) || (retry && !o.Reverse))
                        return o.SpeedKmh > RollingKmh ? Step.StopHere : Step.SelectReverse;
                    if (Has(Learnt.Backing) || !o.Reverse) return Step.None;
                    if ((o.Tries?.BackedM ?? 0) < BackingM) return Step.ReverseSlowly;
                    Learn(Learnt.Backing);
                    return Step.None;
                case Dock.Stop: return Has(Learnt.DockStop) ? Step.None : Step.StopHere;
                case Dock.Park: return Has(Learnt.Park) ? Step.None : Step.ParkAtDock;
                case Dock.Ready:
                    Learn(Learnt.Park);
                    return Step.ConfirmUnload;
                default: return Step.None;
            }
        }

        Step OnRoad(in Observation o, float dt)
        {
            if (!Has(Learnt.Release))
            {
                if (Has(Learnt.Welcome)) return Step.ReleaseBrake;
                m_WelcomeS += dt;
                if (m_WelcomeS < WelcomeSeconds) return Step.Welcome;
                Learn(Learnt.Welcome);
                return Step.ReleaseBrake;
            }
            if (o.ParkingBrake) return Step.None;
            if (!Has(Learnt.DriveOff)) return o.Drive ? Step.DriveOff : Step.SelectDrive;

            var turn = Turn(o);
            if (turn != Step.None) return turn;

            if (Has(Learnt.Gps) || !o.OnRoute) return Step.None;
            if (o.SpeedKmh > MovingKmh)
            {
                m_GpsM += o.SpeedKmh / 3.6f * dt;
                m_GpsS += dt;
            }
            if (m_GpsM < GpsMetres || m_GpsS < GpsSeconds) return Step.FollowGps;
            Learn(Learnt.Gps);
            return Step.None;
        }

        // The manoeuvre is passed when its distance jumps up right after it was close. A reroute far away is not a pass.
        Step Turn(in Observation o)
        {
            bool any = o.OnRoute && (o.SlowTurn || o.SharpTurn);
            float metres = any ? Math.Max(0f, o.TurnM) : float.PositiveInfinity;
            bool changed = metres > m_LastTurnM + AtTurnM;
            bool passed = changed && m_LastTurnM <= AtTurnM;
            m_LastTurnM = metres;
            if (changed)
            {
                if (passed && m_WideShown) Learn(Learnt.Wide);
                m_BrakeShown = m_WideShown = false;
            }
            if (!any) return Step.None;

            if (!Has(Learnt.Brake))
            {
                if (m_BrakeShown && o.SpeedKmh <= SlowKmh) Learn(Learnt.Brake);
                else if (m_BrakeShown || (o.SpeedKmh > FastKmh && metres <= BrakeDistanceM(o.SpeedKmh)))
                {
                    return Step.BrakeEarly;
                }
                // Already slow at the turn: nothing to teach.
                else if (metres <= AtTurnM && o.SpeedKmh > MovingKmh) Learn(Learnt.Brake);
            }
            // Too fast: the braking hint is about to come, two texts in a row would only flicker.
            if (!Has(Learnt.Brake) && !m_WideShown && o.SpeedKmh > FastKmh) return Step.None;
            if (Has(Learnt.Wide) || !o.SharpTurn || (!m_WideShown && metres > WideM)) return Step.None;
            return Step.SwingWide;
        }

        bool Has(Learnt what) => (Done & what) != 0;

        void Learn(Learnt what)
        {
            if ((Done & what) == what) return;
            Done |= what;
            Version++;
        }

        void Set(Status state)
        {
            if (State == state) return;
            State = state;
            Version++;
        }

        // ------------------------------------------------------------------ save

        const string Header = "kamion-first-course/1";

        public string Save() => Header + ";" + (int)State + ";" + (int)Done;

        /// <summary>Missing or damaged = start over (deliveries still decide). A newer format = stay quiet.</summary>
        public static FirstCourseGuide Load(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new FirstCourseGuide();
            var part = text.Trim().Split(';');
            if (part[0] != Header)
                return new FirstCourseGuide(part[0].StartsWith("kamion-first-course/", StringComparison.Ordinal)
                    ? Status.NotNeeded : Status.New);
            if (part.Length != 3 || !int.TryParse(part[1], out int state) || !int.TryParse(part[2], out int done) ||
                !Enum.IsDefined(typeof(Status), state) || done < 0) return new FirstCourseGuide();
            return new FirstCourseGuide((Status)state, (Learnt)done);
        }

        // ------------------------------------------------------------------ texts (PL)

        /// <summary>Control names as the player has them bound now.</summary>
        public struct Controls
        {
            public string Parking, Throttle, Brake, Drive, Reverse;
        }

        public static string Text(Step step, in Controls c)
        {
            switch (step)
            {
                case Step.Offer: return "Czeka na Ciebie pierwsze zlecenie. Enter otwiera listę zleceń.";
                case Step.ReleaseBrake: return "Trzymaj hamulec (" + Name(c.Brake) + ") i zwolnij postojowy: " + Name(c.Parking);
                case Step.Welcome: return "Dyspozytor: Zestaw jest Twój. Jedź spokojnie, nikt Cię nie goni.";
                case Step.SelectDrive: return "Włącz bieg do jazdy: " + Name(c.Drive);
                case Step.DriveOff: return "Ruszaj powoli. Gaz: " + Name(c.Throttle);
                case Step.FollowGps: return "Jedź trasą zaznaczoną na małej mapie.";
                case Step.BrakeEarly: return "Zbliża się skręt. Z ładunkiem hamujesz dłużej, zwolnij już teraz: " + Name(c.Brake);
                case Step.SwingWide: return "Wyjedź szeroko, naczepa zetnie zakręt.";
                case Step.StopAtReverseStart: return "Stań w żółtym polu przed Tobą";
                case Step.StopHere: return "Zatrzymaj się: " + Name(c.Brake);
                case Step.SelectReverse: return "Włącz wsteczny: " + Name(c.Reverse);
                case Step.ReverseSlowly: return "Cofaj powoli: " + Name(c.Throttle) + ". Kierownica w lewo, naczepa idzie w prawo";
                case Step.ParkAtDock: return "Zaciągnij hamulec postojowy: " + Name(c.Parking);
                case Step.ConfirmUnload: return "Stoisz dobrze. Potwierdź rozładunek.";
                case Step.Payout: return "Pierwszy kurs wykonany. Zapłata jest na koncie firmy.";
                default: return null;
            }
        }

        static string Name(string control) =>
            string.IsNullOrWhiteSpace(control) ? "brak przypisania, ustaw w sterowaniu" : control;

        /// <summary>Steps written into the live dock line ("Rampa · …") instead of a separate hint.</summary>
        public static bool InDockLine(Step step, Dock dock) =>
            step != Step.None && dock != Dock.None && dock != Dock.Ready;
    }
}
