using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Core
{
    public enum StartupState { Idle, Running, Done, Failed }

    /// <summary>How one step of the start ended.</summary>
    public enum StartupOutcome { Ok, Skipped, Failed }

    /// <summary>One step of the game start. <see cref="Begin"/> runs once, <see cref="Poll"/> once per frame with the seconds
    /// spent in the step; it returns the real progress of the step (0..1, 1 = finished).</summary>
    public sealed class StartupStep
    {
        public readonly string Id, Label;
        public readonly double Weight, LimitS;
        /// <summary>True: an exception or a stall ends the start with a message. False: the step is skipped and the start goes on.</summary>
        public readonly bool Required;
        public readonly Action Begin;
        public readonly Func<double, double> Poll;

        /// <param name="limitS">Required step: seconds without any progress. Optional step: seconds in total.</param>
        public StartupStep(string id, string label, double weight, double limitS, bool required, Action begin, Func<double, double> poll)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("step id", nameof(id));
            if (!(weight > 0)) throw new ArgumentOutOfRangeException(nameof(weight));
            if (!(limitS > 0)) throw new ArgumentOutOfRangeException(nameof(limitS));
            Id = id; Label = label ?? ""; Weight = weight; LimitS = limitS; Required = required;
            Begin = begin; Poll = poll ?? throw new ArgumentNullException(nameof(poll));
        }
    }

    /// <summary>Measured times of one finished step (one log line).</summary>
    public sealed class StartupRecord
    {
        public string Id;
        public double StartS, Seconds, WorstFrameMs;
        public int Frames;
        public StartupOutcome Outcome;
        public string Reason = "";

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "[STARTUP] stage={0} start={1:F2}s took={2:F2}s frames={3} worst={4:F0}ms result={5}{6}",
            Id, StartS, Seconds, Frames, WorstFrameMs, Outcome.ToString().ToLowerInvariant(), Reason.Length > 0 ? " reason=" + Reason : "");
    }

    /// <summary>
    /// The start of a drive as an ordered queue (dzial silnik, docs/studio/silnik.md): at most one step works per frame, so the
    /// loading screen is drawn between the steps; progress is the weighted sum of what the steps report and never goes back.
    /// No Unity types: the clock comes in with <see cref="Tick"/>, tested by tools/startup-runner.
    /// </summary>
    public sealed class StartupQueue
    {
        /// <summary>A longer pause (frozen frame, sleeping PC, debugger) counts as this much towards a limit, so one long frame
        /// can never fail a start that is moving on.</summary>
        public const double MaxCountedFrameS = 1.0;

        readonly List<StartupStep> m_Steps;
        readonly Action<StartupRecord> m_OnRecord;
        readonly double m_TotalWeight;
        double m_DoneWeight, m_StepProgress, m_Start, m_Last, m_InStep, m_Idle, m_StepStart;
        int m_Index;
        bool m_Begun;
        // Record the last tick worked on: the length of that frame is only known at the next tick.
        StartupRecord m_Record;
        bool m_RecordClosed;

        public StartupState State { get; private set; } = StartupState.Idle;
        /// <summary>0..1, never decreasing; 1 only when everything is finished.</summary>
        public double Progress { get; private set; }
        /// <summary>Player text of the step that works in the next frame (set before a long step blocks the frame).</summary>
        public string Label => m_Index < m_Steps.Count ? m_Steps[m_Index].Label : "";
        public string FailedStep { get; private set; } = "";
        public Exception Error { get; private set; }
        public double ElapsedS => m_Last - m_Start;
        public double WorstFrameMs { get; private set; }

        public StartupQueue(IEnumerable<StartupStep> steps, Action<StartupRecord> onRecord = null)
        {
            m_Steps = new List<StartupStep>(steps ?? throw new ArgumentNullException(nameof(steps)));
            if (m_Steps.Count == 0) throw new ArgumentException("no steps", nameof(steps));
            foreach (var s in m_Steps) m_TotalWeight += s.Weight;
            m_OnRecord = onRecord;
        }

        /// <summary>One frame. <paramref name="now"/> = monotonic seconds.</summary>
        public StartupState Tick(double now)
        {
            if (State == StartupState.Done || State == StartupState.Failed) return State;
            if (State == StartupState.Idle)
            {
                State = StartupState.Running;
                m_Start = m_Last = now;
            }
            double frame = Math.Max(0, now - m_Last);
            m_Last = Math.Max(m_Last, now);
            ChargeFrame(frame);
            if (m_Index == m_Steps.Count)
            {
                Progress = 1;
                return State = StartupState.Done;
            }

            var step = m_Steps[m_Index];
            double before = m_StepProgress;
            try
            {
                if (!m_Begun)
                {
                    m_Begun = true;
                    m_InStep = m_Idle = m_StepProgress = before = 0;
                    m_StepStart = m_Last;
                    m_Record = new StartupRecord { Id = step.Id, StartS = m_Last - m_Start };
                    m_RecordClosed = false;
                    step.Begin?.Invoke();
                }
                else
                {
                    double counted = Math.Min(frame, MaxCountedFrameS);
                    m_InStep += counted;
                    m_Idle += counted;
                }
                double p = step.Poll(m_InStep);
                if (double.IsNaN(p)) p = 0;
                if (p >= 1) { Close(StartupOutcome.Ok, ""); return State; }
                m_StepProgress = Math.Max(before, Math.Max(0, p));
                if (m_StepProgress > before) m_Idle = 0;
            }
            catch (Exception e)
            {
                return End(step, e);
            }
            Progress = Math.Max(Progress, Math.Min(0.999, (m_DoneWeight + step.Weight * m_StepProgress) / m_TotalWeight));
            if ((step.Required ? m_Idle : m_InStep) >= step.LimitS)
                return End(step, new TimeoutException(string.Format(CultureInfo.InvariantCulture,
                    step.Required ? "no progress for {0:F0} s" : "limit {0:F0} s", step.LimitS)));
            return State;
        }

        StartupState End(StartupStep step, Exception e)
        {
            string reason = e.GetType().Name + ": " + (e.Message ?? "").Replace('\r', ' ').Replace('\n', ' ');
            if (!step.Required) { Close(StartupOutcome.Skipped, reason); return State; }
            FailedStep = step.Id;
            Error = e;
            State = StartupState.Failed;
            Close(StartupOutcome.Failed, reason);
            Publish();   // no next tick: the record goes out without the length of its last frame
            return State;
        }

        void Close(StartupOutcome outcome, string reason)
        {
            m_Record.Outcome = outcome;
            m_Record.Reason = reason;
            m_RecordClosed = true;
            if (outcome == StartupOutcome.Failed) return;
            m_DoneWeight += m_Steps[m_Index].Weight;
            Progress = Math.Max(Progress, Math.Min(0.999, m_DoneWeight / m_TotalWeight));
            m_Index++;
            m_Begun = false;
            m_StepProgress = 0;
        }

        void ChargeFrame(double frame)
        {
            if (m_Record == null) return;
            double ms = frame * 1000;
            WorstFrameMs = Math.Max(WorstFrameMs, ms);
            m_Record.WorstFrameMs = Math.Max(m_Record.WorstFrameMs, ms);
            m_Record.Frames++;
            if (m_RecordClosed) Publish();
        }

        void Publish()
        {
            var r = m_Record;
            m_Record = null;
            r.Seconds = m_Last - m_StepStart;
            m_OnRecord?.Invoke(r);
        }
    }

    /// <summary>Frame lengths after the loading screen is gone (the number the player feels). No allocation per frame.</summary>
    public struct StartupFrameTally
    {
        public int Frames, Over50, Over100;
        public double WorstMs, Seconds;

        public void Add(double ms)
        {
            Frames++;
            Seconds += ms / 1000;
            if (ms > WorstMs) WorstMs = ms;
            if (ms > 50) Over50++;
            if (ms > 100) Over100++;
        }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "[STARTUP] after-reveal seconds={0:F1} frames={1} worst={2:F0}ms over50={3} over100={4}", Seconds, Frames, WorstMs, Over50, Over100);
    }

    /// <summary>True after <c>needed</c> consecutive frames not longer than the limit (the picture has settled).</summary>
    public sealed class SteadyFrames
    {
        readonly int m_Needed;
        readonly double m_LimitMs;
        int m_Run;

        public SteadyFrames(int needed, double limitMs) { m_Needed = Math.Max(1, needed); m_LimitMs = limitMs; }

        /// <returns>Part of the needed run reached (0..1).</returns>
        public double Add(double ms)
        {
            m_Run = ms <= m_LimitMs ? m_Run + 1 : 0;
            return Math.Min(1.0, (double)m_Run / m_Needed);
        }
    }
}
