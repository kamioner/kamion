namespace Game.Gameplay
{
    /// <summary>
    /// Counts the tries of one docking manoeuvre and says which way out is open: "Spróbuj od nowa" during the manoeuvre,
    /// "Oddaj placowemu" after two failed tries. Pure logic, tested by tools/first-course-runner. It never moves the
    /// combination: <see cref="DeliveryDockAdapter"/> calls the placement given by the driving department.
    /// </summary>
    public sealed class DockAttempts
    {
        // WORKING_VALUE: a short pull forward is a normal correction, a long one starts the manoeuvre again.
        public const float StartedM = 2f, PullOutM = 12f;
        public const int HandOverAfter = 2;

        float m_BackM, m_ForwardM;

        /// <summary>The combination has stood at the start of the manoeuvre, so there is a place to return to.</summary>
        public bool Reached { get; private set; }
        public int Failed { get; private set; }
        /// <summary>The yard driver parked the combination: paid without the manoeuvre bonus.</summary>
        public bool HandedOver { get; private set; }
        public bool Trying => m_BackM >= StartedM;

        public bool CanRetry => Reached && !HandedOver;
        public bool CanHandOver => CanRetry && Failed >= HandOverAfter;

        /// <summary>New delivery or a new visit to the dock.</summary>
        public void Reset()
        {
            Reached = HandedOver = false;
            Failed = 0;
            m_BackM = m_ForwardM = 0f;
        }

        /// <summary>One frame at the dock. <paramref name="metres"/> = distance driven in it, negative when reversing.</summary>
        public void Tick(FirstCourseGuide.Dock phase, float metres)
        {
            if (phase == FirstCourseGuide.Dock.None || phase == FirstCourseGuide.Dock.Setup) return;
            if (phase == FirstCourseGuide.Dock.BackUp) Reached = true;
            if (!Reached || phase == FirstCourseGuide.Dock.Ready || HandedOver) return;
            if (metres < 0f)
            {
                m_BackM -= metres;
                m_ForwardM = 0f;
            }
            else if (Trying)
            {
                m_ForwardM += metres;
                if (m_ForwardM >= PullOutM) EndTry();
            }
        }

        /// <summary>Call after the combination was put back at the start of the manoeuvre.</summary>
        public bool Retried()
        {
            if (!CanRetry) return false;
            if (Trying) EndTry();
            return true;
        }

        /// <summary>Call after the combination was put into the dock.</summary>
        public bool GivenAway()
        {
            if (!CanHandOver) return false;
            HandedOver = true;
            return true;
        }

        void EndTry()
        {
            Failed++;
            m_BackM = m_ForwardM = 0f;
        }
    }
}
