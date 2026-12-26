using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    /// <summary>
    /// Street traffic on straights without junctions (D103, docs/studio/swiat.md). Pure logic in absolute metres: no scene,
    /// no physics, so the same code runs in Unity and in tools/traffic-runner.
    /// Rules that hold by construction:
    /// - a car is created and removed only where the player cannot see it (<see cref="Hidden"/>);
    /// - a car in the player's direction is released only if it will be out of sight at the end of its section, also when
    ///   the truck speeds up meanwhile, and it never waits in front of the player;
    /// - every step a car can still stop behind whatever is ahead, also when that brakes at full force;
    /// - a car the player hits is handed over to physics (<see cref="Phase.Loose"/>) and cleared away later.
    /// <see cref="Step"/> allocates nothing.
    /// </summary>
    public sealed class RoadTrafficSim
    {
        public enum Phase : byte { Free, Driving, Loose }

        /// <summary>Oriented rectangle on the ground: centre, unit direction, half sizes and velocity [m, m/s].</summary>
        public struct Box
        {
            public double X, Y;
            public float Dx, Dy, HalfLength, HalfWidth, Vx, Vy;
        }

        public struct View
        {
            public Box Tractor, Trailer;
            public bool HasTrailer;
            /// <summary>Horizontal camera direction (any length; zero = unknown, then only distance hides a car).</summary>
            public float CameraDx, CameraDy;
        }

        /// <summary>Is the world loaded at this point? Checked before a car appears and while it drives.</summary>
        public interface IWorld { bool Ready(double x, double y); }

        public sealed class Car
        {
            public int Slot { get; internal set; }
            public Phase Phase { get; internal set; }
            /// <summary>Grows with every new car in this slot (choice of the model, stale references).</summary>
            public int Generation { get; internal set; }
            public int Section { get; internal set; }
            public float S { get; internal set; }
            public float Speed { get; internal set; }
            public float Lateral { get; internal set; }
            public float Acceleration { get; internal set; }
            public float Age { get; internal set; }
            /// <summary>Pose now and one step earlier (render interpolation).</summary>
            public Box Pose, Previous;
            internal float Factor, TargetLateral, StuckS, WorldCheckS, Next;
            internal int Hint;
            internal bool Met;
        }

        // Car size: generic C / D segment car (TrafficProfiles, ADR 0073). WORKING_VALUE like the rest of this block.
        public const float CarHalfLength = 2.35f, CarHalfWidth = 0.92f;
        const float Wheelbase = 2.7f;
        const float Accel = 1.8f, Comfort = 3f, Emergency = 7.5f;
        const float EarlyBraking = 2.2f, SafeBraking = 6f, LeaderBraking = 8f, ReactionS = 0.35f;
        const float StandGap = 4f, SideMargin = 0.45f, SideLookS = 1.2f;
        // How far the truck may get while a car drives away: it picks up slowly and gains at most this much speed.
        const float TruckLimiter = 25f, TruckSettled = 20f, TruckGain = 3f, TruckAccel = 0.35f;
        const float PassDecidedM = 80f, PassSlackM = 100f, LaneMoveMs = 0.9f, LaneReturnGapM = 30f;
        const float BlockingClearS = 40f, StuckClearS = 300f, LooseClearS = 20f, LooseForceS = 90f, TeleportM = 25f;
        const float NearLateralM = 45f, WrongSideM = 5.5f, NearEndM = 500f, SampleStepM = 1.5f;
        const int SamplesPerBox = 28;

        readonly RoadTrafficSection[] m_Sections;
        readonly RoadTrafficConfig m_Config;
        readonly IWorld m_World;
        readonly Car[] m_Cars;
        readonly Box[] m_Boxes;
        readonly bool[] m_Near;              // the player is at this section
        readonly float[] m_PlayerS, m_PlayerLateral;
        readonly bool[] m_Own;               // section runs in the player's direction
        // Outline samples of the obstacles in the frame of each near section.
        readonly float[][] m_SampleS, m_SampleLateral, m_SampleFuture;
        readonly int[] m_SampleCount;
        readonly float[][] m_SampleSpeed;
        int m_BoxCount;
        double m_LastX, m_LastY;
        bool m_HasLast;
        float m_Oncoming, m_Ahead, m_Overtake;
        uint m_Random;

        public IReadOnlyList<RoadTrafficSection> Sections => m_Sections;
        public int Capacity => m_Cars.Length;
        public Car this[int slot] => m_Cars[slot];
        public int ActiveCount { get; private set; }
        /// <summary>False stops new cars; those on the road drive on and leave normally.</summary>
        public bool Releasing { get; set; } = true;

        // Counters for tests and the [TRAFFIC] log line.
        public int Released { get; private set; }
        public int MetOncoming { get; private set; }
        public int MetSameWay { get; private set; }
        public int Contacts { get; private set; }
        public int Discarded { get; private set; }
        /// <summary>Cars removed while the player could see them. Must stay 0 in normal driving.</summary>
        public int VisibleRemovals { get; private set; }
        /// <summary>Where the last visible removal happened (diagnostics).</summary>
        public int LastRemovalSection { get; private set; }
        public float LastRemovalS { get; private set; }
        public float LastRemovalStuckS { get; private set; }

        public RoadTrafficSim(RoadTrafficSection[] sections, RoadTrafficConfig config, uint seed, IWorld world = null)
        {
            m_Sections = sections ?? throw new ArgumentNullException(nameof(sections));
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
            if (!config.Valid) throw new ArgumentException("road traffic config", nameof(config));
            m_World = world;
            m_Random = seed == 0 ? 0x9E3779B9u : seed;
            m_Cars = new Car[config.maxCars];
            for (int i = 0; i < m_Cars.Length; i++) m_Cars[i] = new Car { Slot = i };
            m_Boxes = new Box[2 + m_Cars.Length];
            int n = sections.Length, cap = m_Boxes.Length * SamplesPerBox;
            m_Near = new bool[n]; m_Own = new bool[n]; m_PlayerS = new float[n]; m_PlayerLateral = new float[n];
            m_SampleCount = new int[n];
            m_SampleS = new float[n][]; m_SampleLateral = new float[n][]; m_SampleFuture = new float[n][]; m_SampleSpeed = new float[n][];
            for (int i = 0; i < n; i++)
            { m_SampleS[i] = new float[cap]; m_SampleLateral[i] = new float[cap]; m_SampleFuture[i] = new float[cap]; m_SampleSpeed[i] = new float[cap]; }
            m_Oncoming = Range(0.5f, 3f);
            m_Ahead = Range(1f, 5f);
            m_Overtake = Range(4f, 10f);
        }

        /// <summary>Removes every car at once (teleport, traffic switched off).</summary>
        public void Clear()
        {
            for (int i = 0; i < m_Cars.Length; i++) m_Cars[i].Phase = Phase.Free;
            ActiveCount = 0;
        }

        /// <summary>The scene has no road under this new car: take it back and wait a moment before the next one.</summary>
        public void Discard(int slot)
        {
            if (m_Cars[slot].Phase == Phase.Free) return;
            m_Cars[slot].Phase = Phase.Free;
            ActiveCount--; Discarded++;
            m_Oncoming = Mathf.Max(m_Oncoming, 2f); m_Ahead = Mathf.Max(m_Ahead, 2f); m_Overtake = Mathf.Max(m_Overtake, 2f);
        }

        /// <summary>Station of the player on a section as seen in the last step; false = the player is elsewhere.</summary>
        public bool PlayerStation(int section, out float s) { s = m_PlayerS[section]; return m_Near[section]; }

        /// <summary>Physics owns a loose car; its pose comes back here so that the others stop behind it.</summary>
        public void SetLoosePose(int slot, in Box pose)
        {
            var car = m_Cars[slot];
            if (car.Phase != Phase.Loose) return;
            car.Previous = car.Pose; car.Pose = pose;
        }

        public void Step(float dt, in View view)
        {
            double jx = view.Tractor.X - m_LastX, jy = view.Tractor.Y - m_LastY;
            if (m_HasLast && jx * jx + jy * jy > TeleportM * TeleportM) Clear();   // recovery / new start: the road is empty again
            m_LastX = view.Tractor.X; m_LastY = view.Tractor.Y; m_HasLast = true;

            Observe(view);
            for (int i = 0; i < m_Cars.Length; i++)
                if (m_Cars[i].Phase == Phase.Driving) m_Cars[i].Next = Decide(m_Cars[i], dt, view);
            for (int i = 0; i < m_Cars.Length; i++) Advance(m_Cars[i], dt, view);
            Release(dt, view);
        }

        // ------------------------------------------------------------------ what is on the road

        void Observe(in View view)
        {
            m_BoxCount = 0;
            m_Boxes[m_BoxCount++] = view.Tractor;
            if (view.HasTrailer) m_Boxes[m_BoxCount++] = view.Trailer;
            for (int i = 0; i < m_Cars.Length; i++) if (m_Cars[i].Phase == Phase.Loose) m_Boxes[m_BoxCount++] = m_Cars[i].Pose;

            for (int k = 0; k < m_Sections.Length; k++)
            {
                var section = m_Sections[k];
                section.Project(view.Tractor.X, view.Tractor.Y, out float s, out float lateral, out int segment);
                m_PlayerS[k] = s; m_PlayerLateral[k] = lateral;
                bool wasNear = m_Near[k];
                m_Near[k] = Mathf.Abs(lateral) < NearLateralM && s > -NearEndM && s < section.Length + NearEndM;
                m_SampleCount[k] = 0;
                if (!m_Near[k]) continue;
                int hint = segment;
                section.Point(s, 0f, ref hint, out _, out _, out float dx, out float dy);
                // The truck turns by up to 90 degrees on a roundabout: only a clear direction changes the side.
                float same = dx * view.Tractor.Dx + dy * view.Tractor.Dy;
                if (!wasNear || same > 0.7f || same < -0.7f) m_Own[k] = same > 0f;
                for (int b = 0; b < m_BoxCount; b++) Sample(k, section, m_Boxes[b], segment, b >= 2 || b == 1 && !view.HasTrailer);
            }
        }

        void Sample(int k, RoadTrafficSection section, in Box box, int near, bool loose)
        {
            if (loose) section.Project(box.X, box.Y, out _, out _, out near);
            int steps = Mathf.Min(SamplesPerBox / 2 - 1, (int)Math.Ceiling(2f * box.HalfLength / SampleStepM));
            for (int i = 0; i <= steps; i++)
            {
                float along = box.HalfLength * (2f * i / steps - 1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = box.X + box.Dx * along + box.Dy * box.HalfWidth * side;
                    double y = box.Y + box.Dy * along - box.Dx * box.HalfWidth * side;
                    section.ProjectNear(x, y, near, out float s, out float lateral);
                    int hint = near;
                    section.Point(s, 0f, ref hint, out _, out _, out float dx, out float dy);
                    int n = m_SampleCount[k]++;
                    m_SampleS[k][n] = s;
                    m_SampleLateral[k][n] = lateral;
                    m_SampleFuture[k][n] = lateral + SideLookS * (box.Vx * dy - box.Vy * dx);
                    m_SampleSpeed[k][n] = box.Vx * dx + box.Vy * dy;
                }
            }
        }

        // ------------------------------------------------------------------ driving

        /// <summary>Speed after this step.</summary>
        float Decide(Car car, float dt, in View view)
        {
            var section = m_Sections[car.Section];
            float front = car.S + CarHalfLength;
            float target = car.Factor * section.SpeedAt(car.S, ref car.Hint);
            float left = Mathf.Min(car.Lateral, car.TargetLateral) - CarHalfWidth - SideMargin;
            float right = Mathf.Max(car.Lateral, car.TargetLateral) + CarHalfWidth + SideMargin;
            float safe = float.MaxValue, early = float.MaxValue;

            for (int i = 0; i < m_Cars.Length; i++)
            {
                var other = m_Cars[i];
                if (other == car || other.Phase != Phase.Driving || other.Section != car.Section || other.S <= car.S) continue;
                if (Mathf.Max(other.Lateral, other.TargetLateral) + CarHalfWidth < left ||
                    Mathf.Min(other.Lateral, other.TargetLateral) - CarHalfWidth > right) continue;
                Follow(other.S - CarHalfLength - front, other.Speed, dt, ref safe, ref early);
            }

            if (m_Near[car.Section])
            {
                int k = car.Section;
                bool behind = m_Own[k] && car.S < m_PlayerS[k];
                // Behind the truck in its direction: pass only when the way out of sight is long enough, else follow.
                bool wholeRoad = behind && !MayPass(car);
                for (int i = 0; i < m_SampleCount[k]; i++)
                {
                    float s = m_SampleS[k][i];
                    if (s <= car.S || s - front > 220f) continue;
                    float a = m_SampleLateral[k][i], b = m_SampleFuture[k][i];
                    bool inWay = Mathf.Max(a, b) > left && Mathf.Min(a, b) < right;
                    if (!inWay && !(wholeRoad && s > front && Mathf.Abs(a) < 7f)) continue;
                    Follow(s - front, m_SampleSpeed[k][i], dt, ref safe, ref early);
                }
            }

            // End of the section still in sight: wait there like at a give-way line (never in front of the player's truck).
            float rest = section.Length - front;
            if (rest < 160f && !AheadOfPlayer(car) && !HiddenAtEnd(section, view)) Follow(rest + StandGap - 1f, 0f, dt, ref safe, ref early);

            target = Mathf.Min(target, early);
            float wanted = Mathf.Min(car.Speed + Accel * dt, target);
            if (target < car.Speed) wanted = Mathf.Max(target, car.Speed - Comfort * dt);
            if (safe < wanted) wanted = Mathf.Max(safe, car.Speed - Emergency * dt);
            return wanted < 0.02f ? 0f : wanted;
        }

        /// <summary>
        /// Limits from one obstacle ahead: <paramref name="early"/> = braking gently from far away,
        /// <paramref name="safe"/> = the car still stops in time when the one ahead brakes at full force.
        /// </summary>
        static void Follow(float gap, float leader, float dt, ref float safe, ref float early)
        {
            float room = gap - StandGap + Mathf.Min(0f, leader) * 1.5f, l = Mathf.Max(0f, leader);
            if (room <= 0f) { safe = early = 0f; return; }
            early = Mathf.Min(early, Mathf.Sqrt(l * l + 2f * EarlyBraking * room));
            float bt = SafeBraking * (dt + ReactionS);
            safe = Mathf.Min(safe, Mathf.Max(0f, -bt + Mathf.Sqrt(bt * bt + 2f * SafeBraking * (room + l * l / (2f * LeaderBraking)))));
        }

        bool AheadOfPlayer(Car car) => m_Near[car.Section] && m_Own[car.Section] && car.S > m_PlayerS[car.Section];

        /// <summary>Distance the truck is expected to cover at most in t seconds.</summary>
        static float TruckReach(float speed, float t)
        {
            float v = Mathf.Clamp(speed, 0f, TruckLimiter), top = Mathf.Min(TruckLimiter, Mathf.Max(TruckSettled, v + TruckGain));
            float up = (top - v) / TruckAccel;
            return t <= up ? v * t + 0.5f * TruckAccel * t * t : v * up + 0.5f * TruckAccel * up * up + top * (t - up);
        }

        /// <summary>Will a car that starts at s now be out of the player's sight when it reaches the end of the section?</summary>
        bool LeavesUnseen(int k, float s, float factor, float slack = 0f, float lostS = 0f)
        {
            var section = m_Sections[k];
            int hint = 0;
            float t = (section.TimeAt(section.Length, ref hint) - section.TimeAt(s, ref hint)) / factor + lostS;
            float speed = Mathf.Sqrt(m_Boxes[0].Vx * m_Boxes[0].Vx + m_Boxes[0].Vy * m_Boxes[0].Vy);
            if (m_Own[k]) return section.Length - (m_PlayerS[k] + TruckReach(speed, t)) >= m_Config.hideM - slack;
            // Oncoming: the truck moves towards s = 0. It must be well past the end; a truck that stops is handled in Decide.
            return section.Length - (m_PlayerS[k] - speed * t) >= m_Config.hideBehindM;
        }

        // Close behind the truck the decision stands unless the way really became too short (no late hard braking).
        bool MayPass(Car car)
        {
            float s = Mathf.Max(0f, car.S), free = car.Factor * m_Sections[car.Section].SpeedAt(s, ref car.Hint);
            float slower = Mathf.Max(0f, free - car.Speed);      // time lost while it picks up speed again
            return LeavesUnseen(car.Section, s, car.Factor, m_PlayerS[car.Section] - car.S < PassDecidedM ? PassSlackM : 0f,
                slower * slower / (2f * Accel * free));
        }

        void Advance(Car car, float dt, in View view)
        {
            if (car.Phase == Phase.Free) return;
            car.Age += dt;
            bool hidden = Hidden(car.Pose.X, car.Pose.Y, view);
            if (car.Phase == Phase.Loose)
            {
                if (car.Age > LooseClearS && hidden) Remove(car, view);
                else if (car.Age > LooseForceS) Remove(car, view);
                return;
            }

            var section = m_Sections[car.Section];
            car.Acceleration = (car.Next - car.Speed) / dt;
            car.S += 0.5f * (car.Speed + car.Next) * dt;
            car.Speed = car.Next;
            ReturnToRightLane(car, section, dt);
            car.Previous = car.Pose;
            SetPose(car, section);

            CountMeeting(car);
            car.StuckS = car.Speed < 0.3f ? car.StuckS + dt : 0f;
            if (Touches(car, view, dt))
            {
                Contacts++;
                car.Phase = Phase.Loose; car.Age = 0f;
                return;
            }
            car.WorldCheckS -= dt;
            if (car.WorldCheckS <= 0f)
            {
                car.WorldCheckS = 0.5f;
                if (m_World != null && !m_World.Ready(car.Pose.X, car.Pose.Y)) { Remove(car, view); return; }
            }
            // Retire a passing car once it is out of sight. A late look back must not demand
            // an emergency stop just a few metres before the end of the carriageway.
            if (car.Met && !m_Own[car.Section] && Hidden(car.Pose.X, car.Pose.Y, view)) Remove(car, view);
            else if (car.S + CarHalfLength >= section.Length - 1.5f && (hidden || AheadOfPlayer(car))) Remove(car, view);
            // Out of sight now but not at the end of the section any more: leave while nobody looks.
            else if (hidden && AheadOfPlayer(car) && !LeavesUnseen(car.Section, car.S, car.Factor)) Remove(car, view);
            // Nothing may stay for good: least of all something standing in front of the player.
            else if (car.StuckS > 5f && hidden || car.StuckS > StuckClearS || car.StuckS > BlockingClearS && BlocksPlayer(car)) Remove(car, view);
        }

        /// <summary>Stands ahead of the truck in its direction, or faces a truck that drives against the traffic.</summary>
        bool BlocksPlayer(Car car)
        {
            int k = car.Section;
            if (!m_Near[k]) return false;
            return m_Own[k] ? car.S > m_PlayerS[k]
                            : car.S < m_PlayerS[k] && m_PlayerS[k] < m_Sections[k].Length && Mathf.Abs(m_PlayerLateral[k]) < WrongSideM;
        }

        void ReturnToRightLane(Car car, RoadTrafficSection section, float dt)
        {
            if (car.TargetLateral != section.RightLane && m_Near[car.Section] && m_Own[car.Section] &&
                car.S - CarHalfLength > m_PlayerS[car.Section] + m_Boxes[0].HalfLength + LaneReturnGapM)
            {
                bool free = true;
                for (int i = 0; i < m_Cars.Length && free; i++)
                    free = m_Cars[i] == car || m_Cars[i].Phase != Phase.Driving || m_Cars[i].Section != car.Section ||
                           Mathf.Abs(m_Cars[i].S - car.S) > 45f;
                if (free) car.TargetLateral = section.RightLane;
            }
            float move = Mathf.Min(LaneMoveMs, 0.1f * car.Speed) * dt, d = car.TargetLateral - car.Lateral;
            car.Lateral += Mathf.Clamp(d, -move, move);
        }

        static void SetPose(Car car, RoadTrafficSection section)
        {
            const float half = Wheelbase / 2f;
            section.Point(car.S - half, car.Lateral, ref car.Hint, out double x0, out double y0, out _, out _);
            section.Point(car.S + half, car.Lateral, ref car.Hint, out double x1, out double y1, out _, out _);
            double dx = x1 - x0, dy = y1 - y0, len = Math.Sqrt(dx * dx + dy * dy);
            car.Pose.X = 0.5 * (x0 + x1); car.Pose.Y = 0.5 * (y0 + y1);
            car.Pose.Dx = (float)(dx / len); car.Pose.Dy = (float)(dy / len);
            car.Pose.HalfLength = CarHalfLength; car.Pose.HalfWidth = CarHalfWidth;
            car.Pose.Vx = car.Pose.Dx * car.Speed; car.Pose.Vy = car.Pose.Dy * car.Speed;
        }

        void CountMeeting(Car car)
        {
            if (car.Met || !m_Near[car.Section]) return;
            int k = car.Section;
            if (Mathf.Abs(car.S - m_PlayerS[k]) > 5f) return;
            car.Met = true;
            if (m_Own[k]) MetSameWay++; else MetOncoming++;
        }

        void Remove(Car car, in View view)
        {
            if (!Hidden(car.Pose.X, car.Pose.Y, view)) { VisibleRemovals++; LastRemovalSection = car.Section; LastRemovalS = car.S; LastRemovalStuckS = car.StuckS; }
            car.Phase = Phase.Free;
            ActiveCount--;
        }

        // ------------------------------------------------------------------ sight and contact

        bool HiddenAtEnd(RoadTrafficSection section, in View view) =>
            Hidden(section.X[section.X.Length - 1], section.Y[section.Y.Length - 1], view);

        /// <summary>Far away, or behind both the camera and the truck and already small in the mirrors.</summary>
        public bool Hidden(double x, double y, in View view)
        {
            double dx = x - view.Tractor.X, dy = y - view.Tractor.Y, d = dx * dx + dy * dy;
            if (d >= m_Config.hideM * m_Config.hideM) return true;
            return d >= m_Config.hideBehindM * m_Config.hideBehindM &&
                   dx * view.Tractor.Dx + dy * view.Tractor.Dy < 0 && dx * view.CameraDx + dy * view.CameraDy < 0;
        }

        bool Touches(Car car, in View view, float dt)
        {
            for (int i = 0; i < m_BoxCount; i++)
            {
                ref Box b = ref m_Boxes[i];
                float rx = b.Vx - car.Pose.Vx, ry = b.Vy - car.Pose.Vy;
                // Hand over just before the bodies meet, so that physics sees a loose car and not a moving wall.
                if (Overlap(car.Pose, b, 0.1f + Mathf.Sqrt(rx * rx + ry * ry) * dt)) return true;
            }
            return false;
        }

        /// <summary>Two rectangles closer than about margin (separating axes).</summary>
        public static bool Overlap(in Box a, in Box b, float margin)
        {
            float x = (float)(b.X - a.X), y = (float)(b.Y - a.Y);
            float cos = Mathf.Abs(a.Dx * b.Dx + a.Dy * b.Dy), sin = Mathf.Abs(a.Dx * b.Dy - a.Dy * b.Dx);
            return Mathf.Abs(x * a.Dx + y * a.Dy) < a.HalfLength + b.HalfLength * cos + b.HalfWidth * sin + margin &&
                   Mathf.Abs(x * a.Dy - y * a.Dx) < a.HalfWidth + b.HalfLength * sin + b.HalfWidth * cos + margin &&
                   Mathf.Abs(x * b.Dx + y * b.Dy) < b.HalfLength + a.HalfLength * cos + a.HalfWidth * sin + margin &&
                   Mathf.Abs(x * b.Dy - y * b.Dx) < b.HalfWidth + a.HalfLength * sin + a.HalfWidth * cos + margin;
        }

        // ------------------------------------------------------------------ new cars

        void Release(float dt, in View view)
        {
            m_Oncoming -= dt; m_Ahead -= dt; m_Overtake -= dt;
            if (!Releasing || ActiveCount >= m_Cars.Length) return;
            for (int k = 0; k < m_Sections.Length; k++)
            {
                if (!m_Near[k]) continue;
                var section = m_Sections[k];
                if (!m_Own[k])
                {
                    // Nobody new towards a truck that is driving on the wrong carriageway.
                    if (Mathf.Abs(m_PlayerLateral[k]) < WrongSideM && m_PlayerS[k] > 0f && m_PlayerS[k] < section.Length) continue;
                    // From the far end, at the latest when that end is still out of sight.
                    if (m_Oncoming <= 0f && Try(k, Mathf.Max(CarHalfLength, m_PlayerS[k] - Range(480f, 620f)), section.RightLane, Range(0.88f, 1f), view))
                        m_Oncoming = Range(m_Config.oncomingMinS, m_Config.oncomingMaxS);
                    continue;
                }
                if (m_Ahead <= 0f && Try(k, m_PlayerS[k] + Range(400f, 480f), section.RightLane, Range(0.92f, 1f), view))
                    m_Ahead = Range(m_Config.aheadMinS, m_Config.aheadMaxS);
                if (m_Overtake <= 0f && section.Lanes.Length > 1 && m_PlayerS[k] < section.Length &&
                    Try(k, m_PlayerS[k] - Range(170f, 260f), section.LeftLane, Range(0.97f, 1.05f), view))
                    m_Overtake = Range(m_Config.overtakeMinS, m_Config.overtakeMaxS);
            }
        }

        bool Try(int k, float s, float lateral, float factor, in View view)
        {
            var section = m_Sections[k];
            if (ActiveCount >= m_Cars.Length || s < CarHalfLength || s > section.Length - 60f || !LeavesUnseen(k, s, factor)) return false;
            int hint = 0;
            section.Point(s, lateral, ref hint, out double x, out double y, out _, out _);
            if (!Hidden(x, y, view) || m_World != null && !m_World.Ready(x, y)) return false;
            float speed = factor * section.SpeedAt(s, ref hint);
            Car car = null;
            for (int i = 0; i < m_Cars.Length; i++)
            {
                var c = m_Cars[i];
                if (c.Phase == Phase.Free) { car ??= c; continue; }
                if (c.Phase == Phase.Driving && c.Section == k && Mathf.Abs(c.S - s) < 30f + 1.5f * Mathf.Max(speed, c.Speed)) return false;
                double dx = c.Pose.X - x, dy = c.Pose.Y - y;
                if (c.Phase == Phase.Loose && dx * dx + dy * dy < 150 * 150) return false;
            }
            if (car == null) return false;
            car.Phase = Phase.Driving; car.Generation++; car.Section = k; car.S = s; car.Speed = car.Next = speed;
            car.Lateral = car.TargetLateral = lateral; car.Factor = factor;
            car.Acceleration = car.Age = car.StuckS = 0f; car.WorldCheckS = 0.5f; car.Hint = hint; car.Met = false;
            SetPose(car, section);
            car.Previous = car.Pose;
            ActiveCount++; Released++;
            return true;
        }

        float Range(float lo, float hi)
        {
            m_Random ^= m_Random << 13; m_Random ^= m_Random >> 17; m_Random ^= m_Random << 5;
            return lo + (hi - lo) * (m_Random & 0xFFFFFF) / 16777216f;
        }
    }
}
