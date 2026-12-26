using System.Collections.Generic;

namespace Game.Controls
{
    /// <summary>
    /// Combines several <see cref="IDriverInput"/> sources:
    /// - steering: the first source (in priority order) that reports <see cref="DriverIntent.SteerActive"/>;
    ///   if none, the last active source's value is held by the sources themselves (each keeps its own state);
    /// - throttle / brake / clutch: maximum over sources (pedal on any device wins);
    /// - one-shot commands: merged (last non-None selector wins, shift deltas summed, toggles OR-ed).
    /// Menu gate (review #131 P1-1): while a settings panel / modal is open (<see cref="MenuOpen"/>), and for one more
    /// sample after it closed, every <see cref="IMenuGatedInput"/> source (pad, keyboards, PC wheel) contributes an
    /// empty intent - the same buttons navigate the menu. Autopilots, touch and gyro are not gated.
    /// Allocation-free per frame.
    /// </summary>
    public sealed class DriverInputMixer
    {
        readonly List<IDriverInput> m_Sources = new List<IDriverInput>(8);
        DriverIntent[] m_Scratch = new DriverIntent[8];

        /// <summary>Name of the source that steered in the last <see cref="Sample"/> (for the HUD).</summary>
        public string SteeringSource { get; private set; } = "-";

        /// <summary>Adds a source; earlier sources have higher steering priority.</summary>
        public void Add(IDriverInput source)
        {
            m_Sources.Add(source);
            if (m_Scratch.Length < m_Sources.Count) m_Scratch = new DriverIntent[m_Sources.Count * 2];
        }

        /// <summary>
        /// Inserts a source just before <paramref name="anchor"/> (its steering priority), or appends it when the
        /// anchor is not in the mixer (ADR 0264: the pad and rebindable keyboard take the old keyboard's place, ahead of
        /// the always-active touch wheel). Not in the driving loop.
        /// </summary>
        public void InsertBefore(IDriverInput anchor, IDriverInput source)
        {
            int i = anchor != null ? m_Sources.IndexOf(anchor) : -1;
            if (i < 0) m_Sources.Add(source); else m_Sources.Insert(i, source);
            if (m_Scratch.Length < m_Sources.Count) m_Scratch = new DriverIntent[m_Sources.Count * 2];
        }

        public IReadOnlyList<IDriverInput> Sources => m_Sources;

        /// <summary>
        /// Set by the gameplay bridge every frame before <see cref="Sample"/>: a settings panel or another modal owns the
        /// pad / keyboard (their buttons navigate it). The ONE place that keeps menu input out of the driving loop.
        /// </summary>
        public bool MenuOpen { get; set; }

        /// <summary>A non-modal choice uses this device's buttons. Pedals, steering and view stay live.</summary>
        public IDriverInput NavigationButtons { get; set; }

        /// <summary>
        /// The gate state used by the last <see cref="Sample"/>: <see cref="MenuOpen"/> now or in the sample before it.
        /// The extra sample covers the frame in which the panel closes, whatever the order of the UI event and this
        /// sample is: the button edge that closed it (pad B / Esc / pad A on "Zamknij") never reaches the vehicle.
        /// </summary>
        public bool MenuGateActive { get; private set; }
        bool m_MenuWasOpen;

        public DriverIntent Sample(float dt, in VehicleFeedback fb)
        {
            var result = new DriverIntent();
            bool steered = false;
            bool gate = MenuOpen || m_MenuWasOpen;
            m_MenuWasOpen = MenuOpen;
            MenuGateActive = gate;
            for (int i = 0; i < m_Sources.Count; i++)
            {
                var s = m_Sources[i];
                ref var it = ref m_Scratch[i];
                it.ClearCommands();
                if (!s.Enabled) { it.SteerActive = false; it.Throttle = 0; it.Brake = 0; it.Clutch = 0; continue; }
                if (gate && s is IMenuGatedInput gated)
                {
                    // Empty intent; the source drops its ramps / view commands and consumes its button edges.
                    gated.SampleBlocked(dt, fb);
                    it.Steer = 0; it.SteerActive = false; it.HandsOn = false; it.DirectSteer = false;
                    it.Throttle = 0; it.Brake = 0; it.Clutch = 0;
                    continue;
                }
                s.Sample(dt, fb, ref it);
                if (s == NavigationButtons) it.ClearCommands();
                if (!steered && it.SteerActive)
                {
                    result.Steer = it.Steer;
                    result.SteerActive = true;
                    result.HandsOn = it.HandsOn;
                    result.DirectSteer = it.DirectSteer;
                    steered = true;
                    SteeringSource = s.Name;
                }
                if (it.Throttle > result.Throttle) result.Throttle = it.Throttle;
                if (it.Brake > result.Brake) result.Brake = it.Brake;
                if (it.Clutch > result.Clutch) result.Clutch = it.Clutch;
                if (it.TargetGear != 0) result.TargetGear = it.TargetGear;
                if (it.Selector != SelectorRequest.None) result.Selector = it.Selector;
                result.ShiftDelta += it.ShiftDelta;
                result.ToggleParkingBrake |= it.ToggleParkingBrake;
                result.ToggleManual |= it.ToggleManual;
                result.RetarderDelta += it.RetarderDelta;
                result.ToggleCoupling |= it.ToggleCoupling;
                result.ToggleLandingGear |= it.ToggleLandingGear;
                result.ToggleBrakeCruise |= it.ToggleBrakeCruise;
                result.ToggleReverseCamera |= it.ToggleReverseCamera;
                if (it.TurnSignal != TurnSignalRequest.None) result.TurnSignal = it.TurnSignal;
            }
            if (!steered) SteeringSource = "-";
            return result;
        }
    }
}
