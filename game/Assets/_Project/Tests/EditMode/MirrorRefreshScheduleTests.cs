using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// Mirror refresh schedule (ADR 0042, ADR 0046 addendum): per-frame cap, steady class II refresh on High, Low unchanged,
    /// no starvation of the convex mirrors, no allocation in the per-frame step.
    /// Order as built by TruckAssetBuilder: MainL, MainR (class II), WideL, WideR (IV), Kerb (V), Front (VI).
    /// </summary>
    public class MirrorRefreshScheduleTests
    {
        const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        const float MotionDt = 1f / 64f;

        static T MirrorCallback<T>(RenderTextureMirror mirror, string name) where T : Delegate =>
            (T)typeof(RenderTextureMirror).GetMethod(name, InstancePrivate).CreateDelegate(typeof(T), mirror);

        [Test]
        public void OriginShift_PreservesStandingAndHighRefreshFrameByFrame()
        {
            var reference = TraceMotion(rebase: false);
            var shifted = TraceMotion(rebase: true);

            int standingDifferences = 0, refreshDifferences = 0;
            for (int frame = 0; frame < reference.Length; frame++)
            {
                if (reference[frame].standing != shifted[frame].standing) standingDifferences++;
                if (reference[frame].selected != shifted[frame].selected) refreshDifferences++;
            }
            TestContext.WriteLine($"Frames={reference.Length}, Standing differences={standingDifferences}, refresh mask differences={refreshDifferences}");
            Assert.IsTrue(reference[33].standing, "Stationary before the first active shift");
            Assert.IsFalse(reference[44].standing, "Real translation in the shift frame breaks standing");
            Assert.IsTrue(reference[79].standing, "Standing again before the turn");
            Assert.IsFalse(reference[80].standing, "Yaw in the shift frame breaks standing");
            Assert.IsTrue(reference[120].standing, "First sample after re-enable ignores movement while disabled");
            Assert.IsTrue(reference[125].standing, "Standing after re-enabling");
            Assert.AreEqual(0, standingDifferences, "Standing must be independent of rebase");
            Assert.AreEqual(0, refreshDifferences, "The same class II/IV/V/VI mirrors must render each frame");
        }

        static (bool standing, int selected)[] TraceMotion(bool rebase, bool measure = false)
        {
            var trace = new (bool standing, int selected)[144];
            var entries = Six();
            // EditMode drives the same lifecycle methods and sampler as the player, with a reproducible frame clock.
            var go = new GameObject("Mirror motion test");
            go.SetActive(false);
            var mirror = go.AddComponent<RenderTextureMirror>();
            var enable = MirrorCallback<Action>(mirror, "OnEnable");
            var disable = MirrorCallback<Action>(mirror, "OnDisable");
            var sample = MirrorCallback<Action<float, int>>(mirror, "SampleMotion");
            var standingFor = typeof(RenderTextureMirror).GetField("s_StandingFor", StaticPrivate);
            var motionFrame = typeof(RenderTextureMirror).GetField("s_MotionFrame", StaticPrivate);
            var standing = typeof(RenderTextureMirror).GetProperty(nameof(RenderTextureMirror.Standing));
            var oldStandingFor = standingFor.GetValue(null);
            var oldMotionFrame = motionFrame.GetValue(null);
            bool oldStanding = RenderTextureMirror.Standing;
            Vector3 oldOffset = FloatingOrigin.TotalOffset;
            int oldShiftCount = FloatingOrigin.ShiftCount;
            var xShift = new Vector3(-2048f, 0f, 0f);
            var zShift = new Vector3(0f, 0f, 2048f);

            try
            {
                standingFor.SetValue(null, 0f);
                motionFrame.SetValue(null, -1);
                standing.SetValue(null, false);
                Shift(xShift); // The mirror is first enabled after a rebase.
                enable();
                for (int frame = 0; frame < trace.Length; frame++)
                {
                    if (frame == 34)
                    {
                        Shift(zShift);
                        Shift(-xShift);
                    }
                    if (frame >= 44 && frame < 48) go.transform.position += new Vector3(0.125f, 0f, 0f);
                    if (frame == 44) Shift(xShift);
                    if (frame == 80)
                    {
                        go.transform.rotation = Quaternion.Euler(0f, 5f, 0f);
                        Shift(-zShift);
                    }
                    if (frame == 120)
                    {
                        disable();
                        Shift(zShift);
                        go.transform.position += new Vector3(1f, 0f, 0f);
                        enable();
                    }
                    if (frame == 126) Shift(-zShift);
                    sample(MotionDt, frame);
                    trace[frame] = (RenderTextureMirror.Standing, StepHigh(entries));
                }
                if (measure)
                    Game.Tests.GcAllocCounter.AssertZero(Measure, warmup: Measure,
                        message: $"Motion sampling and High refresh after warmup, rebase={rebase}");
            }
            finally
            {
                disable();
                UnityEngine.Object.DestroyImmediate(go);
                standingFor.SetValue(null, oldStandingFor);
                motionFrame.SetValue(null, oldMotionFrame);
                standing.SetValue(null, oldStanding);
                typeof(FloatingOrigin).GetProperty(nameof(FloatingOrigin.TotalOffset)).SetValue(null, oldOffset);
                typeof(FloatingOrigin).GetProperty(nameof(FloatingOrigin.ShiftCount)).SetValue(null, oldShiftCount);
            }
            return trace;

            void Shift(Vector3 offset)
            {
                if (!rebase) return;
                go.transform.position += offset;
                FloatingOrigin.Notify(offset);
            }

            void Measure()
            {
                for (int i = 0; i < 128; i++)
                {
                    Shift(i % 2 == 0 ? xShift : -xShift);
                    sample(MotionDt, trace.Length + i);
                    StepHigh(entries);
                }
            }
        }

        static int StepHigh(MirrorRefreshSchedule.Entry[] entries)
        {
            const int high = 2;
            bool standing = RenderTextureMirror.Standing;
            for (int i = 0; i < entries.Length; i++)
            {
                int mirrorClass = i < 2 ? 2 : i < 4 ? 4 : i + 1;
                entries[i].interval = VehicleCameraBudget.MirrorIntervalFor(high, mirrorClass, standing, insets: false);
                entries[i].fill = mirrorClass <= 4;
            }
            MirrorRefreshSchedule.StepDue(entries, entries.Length, VehicleCameraBudget.MirrorsPerFrameFor(high),
                VehicleCameraBudget.FillSpare(high, insets: false, standing: standing));
            int selected = 0;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].selected) selected |= 1 << i;
            return selected;
        }

        [Test]
        public void OriginShift_MotionAndHighRefreshAllocateNothing()
        {
            TraceMotion(rebase: false, measure: true);
            TraceMotion(rebase: true, measure: true);
        }

        static MirrorRefreshSchedule.Entry[] Six(params bool[] visible)
        {
            var e = new MirrorRefreshSchedule.Entry[6];
            for (int i = 0; i < 6; i++)
                e[i] = new MirrorRefreshSchedule.Entry { phase = i, main = i < 2, weight = i < 2 ? 1f : 0.5f, candidate = visible.Length == 0 || visible[i] };
            return e;
        }

        /// <summary>Runs warm-up + measured frames; returns the set of render intervals (frames) per mirror and the max renders per frame.</summary>
        static (HashSet<int>[] intervals, int maxPerFrame) Run(MirrorRefreshSchedule.Entry[] e, int cap, int mainSlots, int frames = 96, int warmup = 16)
        {
            var last = new int[e.Length];
            var iv = new HashSet<int>[e.Length];
            for (int i = 0; i < e.Length; i++) { last[i] = -1; iv[i] = new HashSet<int>(); }
            int maxN = 0;
            for (int f = 0; f < warmup + frames; f++)
            {
                int n = MirrorRefreshSchedule.Step(e, e.Length, cap, mainSlots);
                int counted = 0;
                for (int i = 0; i < e.Length; i++)
                {
                    if (!e[i].selected) continue;
                    counted++;
                    Assert.IsTrue(e[i].candidate, $"mirror {i} rendered while not a candidate");
                    if (f >= warmup && last[i] >= 0) iv[i].Add(f - last[i]);
                    last[i] = f;
                }
                Assert.AreEqual(counted, n);
                if (n > maxN) maxN = n;
            }
            return (iv, maxN);
        }

        static void AssertEvery(HashSet<int>[] iv, int mirror, int frames)
        {
            CollectionAssert.AreEquivalent(new[] { frames }, iv[mirror], $"mirror {mirror}: intervals {string.Join(",", iv[mirror])}, expected a steady {frames}");
        }

        [Test]
        public void High_AllSix_ClassII_Every2ndFrameSteady_Convex_Every4th_CapTwo()
        {
            var (iv, maxN) = Run(Six(), cap: 2, mainSlots: 1);
            Assert.AreEqual(2, maxN);
            AssertEvery(iv, 0, 2); AssertEvery(iv, 1, 2);
            for (int i = 2; i < 6; i++) AssertEvery(iv, i, 4);
        }

        [Test]
        public void High_OneSideOnScreen_MainAndWide_EveryFrame()
        {
            var (iv, _) = Run(Six(true, false, true, false, false, false), cap: 2, mainSlots: 1);
            AssertEvery(iv, 0, 1); AssertEvery(iv, 2, 1);
            // Right side: main every frame, wide / kerb / front share the second slot.
            (iv, _) = Run(Six(false, true, false, true, true, true), cap: 2, mainSlots: 1);
            AssertEvery(iv, 1, 1);
            for (int i = 3; i < 6; i++) AssertEvery(iv, i, 3);
        }

        [Test]
        public void High_NoConvexOnScreen_SecondSlotGoesToMain()
        {
            var (iv, maxN) = Run(Six(true, true, false, false, false, false), cap: 2, mainSlots: 1);
            Assert.AreEqual(2, maxN);
            AssertEvery(iv, 0, 1); AssertEvery(iv, 1, 1);
        }

        [Test]
        public void Low_Unchanged_OneRenderPerFrame_Main4th_Convex8th()
        {
            var (iv, maxN) = Run(Six(), cap: 1, mainSlots: 0);
            Assert.AreEqual(1, maxN);
            AssertEvery(iv, 0, 4); AssertEvery(iv, 1, 4);
            for (int i = 2; i < 6; i++) AssertEvery(iv, i, 8);
        }

        [Test]
        public void Medium_Unchanged_Main2nd_Convex4th()
        {
            var (iv, maxN) = Run(Six(), cap: 2, mainSlots: 0);
            Assert.AreEqual(2, maxN);
            AssertEvery(iv, 0, 2); AssertEvery(iv, 1, 2);
            for (int i = 2; i < 6; i++) AssertEvery(iv, i, 4);
        }

        [Test]
        public void Budget_PerTier_MatchesAdr0046()
        {
            int[] cap = { 1, 2, 2, 6 }, reserved = { 0, 0, 1, 0 };
            for (int lvl = 0; lvl < 4; lvl++)
            {
                Assert.AreEqual(cap[lvl], VehicleCameraBudget.MirrorsPerFrameFor(lvl), $"level {lvl} MirrorsPerFrame");
                Assert.AreEqual(reserved[lvl], VehicleCameraBudget.MainMirrorSlotsFor(lvl), $"level {lvl} MainMirrorSlots");
            }
        }

        [Test]
        public void Step_DoesNotAllocate()
        {
            var e = Six();
            Game.Tests.GcAllocCounter.AssertZero(
                () => { for (int f = 0; f < 1000; f++) MirrorRefreshSchedule.Step(e, 6, 2, 1); },
                warmup: () => { for (int f = 0; f < 32; f++) MirrorRefreshSchedule.Step(e, 6, 2, 1); },
                message: "MirrorRefreshSchedule.Step must not allocate");
        }
    }
}
