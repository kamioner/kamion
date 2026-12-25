using System;

namespace Game.Gameplay
{
    /// <summary>
    /// Leads a new player through the first paid delivery: one short hint at a time, shown when it is needed and gone once
    /// done. Pure logic (no Unity types), tested by tools/first-course-runner. <see cref="FirstCourseCoach"/> feeds it.
    /// </summary>
    public sealed class FirstCourseGuide
    {
        /// <summary>The course proposed to a new player and the region whose start stands at its pickup.</summary>
        public const string CourseId = "etap2-powrot", CourseRegion = "dw678-06";

        /// <summary>Stored as int; do not renumber.</summary>
        public enum Status { New = 0, InProgress = 1, Finished = 2, NotNeeded = 3 }

        public enum Step
        {
            None, Offer, ReleaseBrake, SelectDrive, DriveOff, FollowGps, BrakeEarly, SwingWide,
            StopAtReverseStart, StopHere, SelectReverse, ReverseSlowly, ParkAtDock, ConfirmUnload, Payout
        }

        /// <summary>What the dock adapter is asking for now. Adjust = its own, more precise message stays.</summary>
        public enum Dock { None, Setup, BackUp, Adjust, Stop, Park, Ready }

        /// <summary>Hints of the road part that are already learnt. Stored; do not renumber.</summary>
        [Flags]
        public enum Learnt { None = 0, Release = 1, DriveOff = 2, Gps = 4, Brake = 8, Wide = 16, All = 31 }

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
            public float Throttle;
            public bool OnRoute;
            /// <summary>The next manoeuvre needs a low speed / makes the trailer cut the corner.</summary>
            public bool SlowTurn, SharpTurn;
            public float TurnM;
            public Dock Dock;
        }

        // All thresholds WORKING_VALUE until a new player has driven the course.
        public const float OfferSeconds = 20f, PayoutSeconds = 12f;
        public const float GpsMetres = 150f, GpsSeconds = 6f;
        public const float FastKmh = 30f, SlowKmh = 25f, WideM = 70f, AtTurnM = 25f;
        const float MovingKmh = 5f, ComfortDecel = 1f, ReactionS = 3f, RollingKmh = 1f;

        public Status State { get; private set; }
        public Learnt Done { get; private set; }
        public Step Current { get; private set; }
        /// <summary>Changes whenever something worth saving changed.</summary>
        public int Version { get; private set; }

        float m_OfferS, m_PayoutS, m_GpsM, m_GpsS, m_LastTurnM = float.PositiveInfinity;
        bool m_BrakeShown, m_WideShown;

        public FirstCourseGuide(Status state = Status.New, Learnt done = Learnt.None)
        {
            State = state;
            Done = done & Learnt.All;
        }

        /// <summary>Still something to teach (menu entry, observation of the drive).</summary>
        public bool Pending => State == Status.New || State == Status.InProgress;

        /// <summary>A save that already has deliveries but no guide progress belongs to an experienced player.</summary>
        public void SkipIfExperienced(int deliveries)
        {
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
            Current = Next(o, dt);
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
            if (o.SpeedKmh > MovingKmh) Learn(Learnt.DriveOff);
            return o.Dock != Dock.None ? AtDock(o) : OnRoad(o, dt);
        }

        static Step AtDock(in Observation o)
        {
            switch (o.Dock)
            {
                case Dock.Setup:
                    return o.ParkingBrake ? Step.ReleaseBrake : Step.StopAtReverseStart;
                case Dock.BackUp:
                    if (!o.Reverse) return o.SpeedKmh > RollingKmh ? Step.StopHere : Step.SelectReverse;
                    return o.ParkingBrake ? Step.ReleaseBrake : Step.ReverseSlowly;
                case Dock.Stop: return Step.StopHere;
                case Dock.Park: return Step.ParkAtDock;
                case Dock.Ready: return Step.ConfirmUnload;
                default: return Step.None;
            }
        }

        Step OnRoad(in Observation o, float dt)
        {
            if (o.ParkingBrake)
                return !Has(Learnt.Release) || o.Throttle > 0.2f ? Step.ReleaseBrake : Step.None;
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
                    m_BrakeShown = true;
                    return Step.BrakeEarly;
                }
                // Already slow at the turn: nothing to teach.
                else if (metres <= AtTurnM && o.SpeedKmh > MovingKmh) Learn(Learnt.Brake);
            }
            if (Has(Learnt.Wide) || !o.SharpTurn || (!m_WideShown && metres > WideM)) return Step.None;
            m_WideShown = true;
            return Step.SwingWide;
        }

        bool Has(Learnt what) => (Done & what) != 0;

        void Learn(Learnt what)
        {
            if (Has(what)) return;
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

        public const string MenuNew = "Pierwszy kurs", MenuResume = "Kontynuuj pierwszy kurs";

        public static string Text(Step step, in Controls c)
        {
            switch (step)
            {
                case Step.Offer: return "Czeka na Ciebie pierwsze zlecenie. Kliknij małą mapę, potem „Baza” i „Giełda zleceń”.";
                case Step.ReleaseBrake: return "Zwolnij hamulec postojowy: " + Name(c.Parking);
                case Step.SelectDrive: return "Włącz bieg do jazdy: " + Name(c.Drive);
                case Step.DriveOff: return "Ruszaj powoli. Gaz: " + Name(c.Throttle);
                case Step.FollowGps: return "Jedź żółtą trasą na małej mapie. Strzałka nad nią pokazuje następny skręt.";
                case Step.BrakeEarly: return "Zbliża się skręt. Z ładunkiem hamujesz dłużej, zwolnij już teraz: " + Name(c.Brake);
                case Step.SwingWide: return "Naczepa ścina zakręt. Wjedź szerzej i skręć później.";
                case Step.StopAtReverseStart: return "Podjedź do flagi na małej mapie i zatrzymaj się";
                case Step.StopHere: return "Zatrzymaj się: " + Name(c.Brake);
                case Step.SelectReverse: return "Włącz wsteczny: " + Name(c.Reverse);
                case Step.ReverseSlowly: return "Cofaj powoli: " + Name(c.Throttle) + ". Kierownica w lewo, naczepa idzie w prawo";
                case Step.ParkAtDock: return "Zaciągnij hamulec postojowy: " + Name(c.Parking);
                case Step.ConfirmUnload: return "Stoisz dobrze. Kliknij „Potwierdź rozładunek”.";
                case Step.Payout: return "Pierwszy kurs wykonany. Zapłata jest na koncie firmy.";
                default: return null;
            }
        }

        static string Name(string control) =>
            string.IsNullOrWhiteSpace(control) ? "brak przypisania, ustaw w sterowaniu" : control;

        /// <summary>Steps written into the live dock line ("Rampa · godz. 6 · 20 m · …") instead of a separate hint.</summary>
        public static bool InDockLine(Step step, Dock dock) =>
            step != Step.None && dock != Dock.None && dock != Dock.Ready;
    }
}
