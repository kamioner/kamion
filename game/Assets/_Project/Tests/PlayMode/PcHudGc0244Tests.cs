using System.Collections;
using System.Reflection;
using Game.Cameras;
using Game.Core;
using Game.Telemetry;
using Game.UI;
using Game.UI.Driving;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0244 (driving-loop GC audit), extension for the monitor HUD of ADR 0265: on a PC (touch controls hidden, mirror
    /// windows from <c>MirrorWindowLayout</c>, desktop canvas scale) the per-frame <see cref="DrivingHud"/> refresh must not
    /// allocate. 500 refreshes with varying cluster values on 16:9 and 21:9, mirror windows on, expect 0 GC.Alloc samples
    /// (<see cref="GcAllocCounter"/>, the mechanism of <c>HudTextAllocTests</c>, which covers the touch HUD).
    /// </summary>
    public class PcHudGc0244Tests
    {
        DrivingHud m_Hud;
        RenderTexture m_Mirror;
        GameObject m_Tractor;
        GameObject m_DiagnosticsFixture;
        DiagnosticsOverlay m_DiagnosticsOverlay;
        bool m_Capturing;

        [TearDown]
        public void TearDown()
        {
            if (m_Capturing)
            {
                Profiler.enabled = false;
                Profiler.enableBinaryLog = false;
                Profiler.logFile = "";
                m_Capturing = false;
            }
            if (m_Hud != null) Object.Destroy(m_Hud.gameObject);
            if (m_Mirror != null) { m_Mirror.Release(); Object.Destroy(m_Mirror); }
            if (m_Tractor != null) Object.Destroy(m_Tractor);
            if (m_DiagnosticsFixture != null) Object.Destroy(m_DiagnosticsFixture);
            if (m_DiagnosticsOverlay != null) Object.Destroy(m_DiagnosticsOverlay.gameObject);
        }

        [UnityTest]
        public IEnumerator DesktopTelemetry_AllocationAndText()
        {
            m_Tractor = new GameObject("Telemetry tractor");
            var tractor = m_Tractor.AddComponent<VehicleBody>();
            tractor.Initialize(VehicleDataAsset.LoadDefault());
            tractor.enabled = false;
            m_Tractor.GetComponent<Rigidbody>().isKinematic = true;
            m_Hud = DrivingHud.Create(null, new DrivingHudContext { Vehicle = tractor, DevDiagnostics = true }, overlay: true);
            m_Hud.enabled = false;
            m_Hud.OverrideScreen(new Vector2(1920, 1080), new Rect(0, 0, 1920, 1080), 96, desktop: true);
            var label = m_Hud.transform.Find("SafeArea/Telemetry/Body").GetComponent<Text>();
            var nextRefresh = typeof(DrivingHud).GetField("m_NextTelemetry", BindingFlags.Instance | BindingFlags.NonPublic);
            System.Action refresh = m_Hud.RefreshNow;
            yield return null;

            string profile = System.Environment.GetEnvironmentVariable("KAMION_HUD_PROFILE");
            if (!Application.isEditor && !string.IsNullOrEmpty(profile))
            {
                Profiler.logFile = profile;
                Profiler.enableBinaryLog = true;
                Profiler.enabled = true;
                m_Capturing = true;
                yield return null;
                Profiler.BeginSample("B-098.Control");
                System.GC.KeepAlive(new byte[64]);
                Profiler.EndSample();
                yield return null;
            }

            const int samples = 32;
            foreach (bool visible in new[] { false, true })
            {
                m_Hud.SetTelemetryVisible(visible);
                tractor.Input = new DriverInput { Steer = 0.134f };
                nextRefresh.SetValue(m_Hud, 0f);
                refresh();
                if (visible) StringAssert.Contains("skręt +0,13", label.text);
                int unchanged = 0, changing = 0, between = 0;
                string prefix = visible ? "B-098.On." : "B-098.Off.";
                System.Action sameSample = Profile(prefix + "Unchanged", refresh);
                System.Action changeSample = Profile(prefix + "Changing", refresh);
                System.Action frameSample = Profile(prefix + "Between", refresh);
                for (int i = 0; i < samples; i++)
                {
                    nextRefresh.SetValue(m_Hud, 0f);
                    unchanged += GcAllocCounter.Count(sameSample);
                    between += GcAllocCounter.Count(frameSample);
                    tractor.Input.Steer = -tractor.Input.Steer;
                    nextRefresh.SetValue(m_Hud, 0f);
                    changing += GcAllocCounter.Count(changeSample);
                    if (visible) StringAssert.Contains(tractor.Input.Steer < 0 ? "skręt -0,13" : "skręt +0,13", label.text);
                    yield return null;
                }
                Debug.Log($"B-098 visible={visible} samples={samples} GC.Alloc unchanged={unchanged} changing={changing} between={between}");
                Assert.That(unchanged, Is.Zero);
                Assert.That(between, Is.Zero);
                Assert.That(changing, Is.LessThanOrEqualTo(visible ? samples : 0));
            }
        }

        [UnityTest]
        public IEnumerator DiagnosticsOverlay_KeepsTextAndReusesStableLabel()
        {
            m_DiagnosticsFixture = new GameObject("Diagnostics snapshot");
            m_DiagnosticsFixture.SetActive(false);   // Set a snapshot without starting the sampler or writing its CSV.
            var sampler = m_DiagnosticsFixture.AddComponent<DiagnosticsSampler>();
            var snapshot = new DiagnosticsSnapshot
            {
                Frames = new FrameTimeSummary(120, 16f, 16.26f, 18.5f, 23.75f, 27f),
                BatteryTempC = 26.75f,
                ThermalStatus = 2,
                ThermalHeadroom = 0.125f,
                PssKb = 128 * 1024,
                UnityAllocatedBytes = 256L << 20,
                UnityReservedBytes = 512L << 20,
                SessionSeconds = 12f
            };
            var snapshotField = typeof(DiagnosticsSampler).GetField("m_Snapshot", BindingFlags.Instance | BindingFlags.NonPublic);
            snapshotField.SetValue(sampler, snapshot);

            var root = new GameObject("Diagnostics camera");
            root.transform.SetParent(m_DiagnosticsFixture.transform, false);
            var overlay = m_DiagnosticsOverlay = DiagnosticsOverlay.Create(root.AddComponent<Camera>(), null, sampler);
            overlay.OverrideScreen(new Vector2(1920, 1080), new Rect(0, 0, 1920, 1080), 96, desktop: true);
            overlay.SetVisible(true);
            overlay.RefreshNow();

            var label = overlay.PanelRect.Find("Body").GetComponent<Text>();
            string stable = label.text;
            StringAssert.Contains("p50 16,3 · p95 18,5", stable);
            StringAssert.Contains("Pamięć PSS: 128 MB  ·  Unity: zajęte 256 / zarezerwowane 512 MB", stable);
            StringAssert.Contains("stan termiczny: umiarkowany", stable);
            yield return null;
            GcAllocCounter.AssertZero(() =>
            {
                for (int i = 0; i < 32; i++) overlay.RefreshNow();
            });
            Assert.AreSame(stable, label.text);

            snapshotField.SetValue(sampler, default(DiagnosticsSnapshot));
            overlay.RefreshNow();
            StringAssert.Contains("Akumulator brak danych", label.text);
            StringAssert.Contains("Pamięć PSS: brak danych", label.text);
        }

        static System.Action Profile(string name, System.Action refresh)
        {
            var marker = new Unity.Profiling.ProfilerMarker(name);
            return () =>
            {
                using (marker.Auto()) refresh();
            };
        }

#if UNITY_EDITOR
        // Batchmode entry point for the opt-in Win64 test capture.
        public static void ExportHudProfile()
        {
            string path = System.Environment.GetEnvironmentVariable("KAMION_HUD_PROFILE");
            if (!UnityEditorInternal.ProfilerDriver.LoadProfile(path, false))
                throw new System.InvalidOperationException("Could not load the HUD capture");

            var samples = new System.Collections.Generic.Dictionary<string, (int count, long bytes)>();
            for (int frame = UnityEditorInternal.ProfilerDriver.firstFrameIndex; frame <= UnityEditorInternal.ProfilerDriver.lastFrameIndex; frame++)
            {
                using var data = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(frame, 0);
                if (!data.valid) continue;
                int alloc = data.GetMarkerId("GC.Alloc");
                for (int i = 0; i < data.sampleCount; i++)
                {
                    string name = data.GetSampleName(i);
                    if (!name.StartsWith("B-098.", System.StringComparison.Ordinal)) continue;
                    samples.TryGetValue(name, out var total);
                    total.count++;
                    int end = i + data.GetSampleChildrenCountRecursive(i);
                    while (i < end)
                    {
                        if (data.GetSampleMarkerId(++i) == alloc)
                            total.bytes += data.GetSampleMetadataAsLong(i, 0);
                    }
                    samples[name] = total;
                }
            }
            if (!samples.TryGetValue("B-098.Control", out var control) || control.bytes < 64 || samples.Count != 7)
                throw new System.InvalidOperationException("Incomplete HUD capture or inactive allocation counter");
            using var output = System.IO.File.CreateText(System.IO.Path.ChangeExtension(path, ".csv"));
            output.WriteLine("marker,calls,total_bytes");
            foreach (var sample in samples) output.WriteLine($"{sample.Key},{sample.Value.count},{sample.Value.bytes}");
        }
#endif

        [UnityTest]
        public IEnumerator DesktopHud_MirrorWindows_500Refreshes_ZeroGcAlloc()
        {
            m_Mirror = new RenderTexture(110, 200, 16);   // class II glass aspect 0.55 (RenderTextureMirror default)
            float cruise = 0f; int lever = 0, signal = 0;
            float pillarY = 0.8f;
            var ctx = new DrivingHudContext
            {
                IsGyroMode = () => false,
                CameraModeOverride = () => CameraMode.Cab,
                LeftMirrorTexture = () => m_Mirror,
                RightMirrorTexture = () => m_Mirror,
                RightMirrorMountViewport = () => new Vector3(1.3f, pillarY, 1f),
                BrakeCruiseKmh = () => cruise,
                RetarderLever = () => lever,
                TurnSignalLever = () => signal,
                TurnSignalLit = () => signal != 0,
            };
            m_Hud = DrivingHud.Create(null, ctx, overlay: true);
            yield return null;

            foreach (var px in new[] { new Vector2(1920f, 1080f), new Vector2(2560f, 1080f) })
            {
                m_Hud.OverrideScreen(px, new Rect(0f, 0f, px.x, px.y), 96f, desktop: true);
                m_Hud.RefreshNow();
                yield return null;
                Assert.IsFalse(m_Hud.TouchControlsShown, px + ": monitor HUD (touch controls hidden)");
                Assert.IsTrue(m_Hud.Layout.ShowMirrorLeft && m_Hud.Layout.ShowMirrorRight, px + ": mirror windows shown");
                var head = m_Hud.transform.Find("SafeArea/MirrorInsetR");
                Assert.IsTrue(head.Find("BracketTube").gameObject.activeInHierarchy);
                Assert.IsTrue(head.Find("BracketStrut").gameObject.activeInHierarchy);
                Assert.IsFalse(head.Find("BracketFoot").gameObject.activeSelf);

                for (int i = 0; i < 20; i++) m_Hud.RefreshNow();   // warm-up (prebuilt strings, first SetActive)
                int allocs = GcAllocCounter.Count(() =>
                {
                    for (int i = 0; i < 500; i++)
                    {
                        cruise = i % 3 == 0 ? 0f : 30f + (i % 61);
                        lever = i % 6;
                        signal = (i / 25) % 4 - 1;   // -1, 0, 1, 2
                        pillarY = 0.77f + 0.001f * (i % 60);
                        m_Hud.RefreshNow();
                    }
                });
                yield return null;
                Assert.AreEqual(0, allocs, $"{px}: 500 monitor-HUD refreshes allocated {allocs} GC.Alloc samples (expected 0)");
            }
        }

        /// <summary>
        /// ADR 0283: the monitor strip (speed / gear / air, telltale row, warning tiles) and the extended row (key I) refresh
        /// without allocation, also while the extended detail and the mirror preferences change (re-layout on
        /// <see cref="Game.Controls.HudPreferences.Version"/>), on 16:9 and 32:9.
        /// </summary>
        [UnityTest]
        public IEnumerator DesktopStrip_Extended_PrefsChanging_ZeroGcAlloc()
        {
            var saved = Game.Controls.HudPreferences.Current;
            m_Mirror = new RenderTexture(110, 200, 16);
            float cruise = 0f; int lever = 0, signal = 0; bool abs = false;
            var ctx = new DrivingHudContext
            {
                IsGyroMode = () => false,
                LeftMirrorTexture = () => m_Mirror,
                RightMirrorTexture = () => m_Mirror,
                BrakeCruiseKmh = () => cruise,
                RetarderLever = () => lever,
                TurnSignalLever = () => signal,
                TurnSignalLit = () => signal != 0,
                AbsFault = () => abs,
            };
            try
            {
                var ext = saved; ext.Detail = Game.Controls.HudDetail.Extended;
                Game.Controls.HudPreferences.Set(ext);
                m_Hud = DrivingHud.Create(null, ctx, overlay: true);
                yield return null;
                foreach (var px in new[] { new Vector2(1920f, 1080f), new Vector2(5120f, 1440f) })
                {
                    m_Hud.OverrideScreen(px, new Rect(0f, 0f, px.x, px.y), 96f, desktop: true);
                    m_Hud.RefreshNow();
                    yield return null;
                    Assert.IsTrue(m_Hud.DesktopVisibility.Extended, px + ": extended detail");
                    Assert.IsTrue(m_Hud.DesktopLayout.ShowStrip, px + ": strip");
                    Assert.IsTrue(m_Hud.Layout.ShowMirrorLeft && m_Hud.Layout.ShowMirrorRight, px + ": mirror windows");
                    var a = ext; var b = ext; b.MirrorSize = 0.5f; b.MirrorDrop = 0.4f;
                    for (int i = 0; i < 20; i++) { abs = i % 2 == 0; m_Hud.RefreshNow(); }
                    Game.Controls.HudPreferences.Set(b); m_Hud.RefreshNow();
                    Game.Controls.HudPreferences.Set(a); m_Hud.RefreshNow();   // warm-up of the re-layout path
                    int allocs = GcAllocCounter.Count(() =>
                    {
                        for (int i = 0; i < 500; i++)
                        {
                            cruise = i % 3 == 0 ? 0f : 30f + (i % 61);
                            lever = i % 6;
                            signal = (i / 25) % 4 - 1;
                            abs = (i / 50) % 2 == 0;
                            m_Hud.RefreshNow();
                        }
                    });
                    yield return null;
                    Assert.AreEqual(0, allocs, $"{px}: 500 strip refreshes allocated {allocs} GC.Alloc samples (expected 0)");
                }
            }
            finally
            {
                Game.Controls.HudPreferences.Set(saved);
            }
        }
    }
}
