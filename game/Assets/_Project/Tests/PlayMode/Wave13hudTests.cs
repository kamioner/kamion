#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using Game.Core;
using Game.UI.Driving;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    public class Wave13hudTests
    {
        const int Samples = 32;
        static readonly string[] Names = { "Wave13.OnStable", "Wave13.OnChanging",
            "Wave13.OffStable", "Wave13.OffChanging", "Wave13.Control" };

        [UnityTest]
        public IEnumerator TelemetryBytesAcrossHide()
        {
            var root = new GameObject("Wave13 tractor");
            DrivingHud hud = null;
            bool recording = Profiler.enabled;
            string previousLog = Profiler.logFile;
            bool binary = Profiler.enableBinaryLog;
            string path = System.IO.Path.GetFullPath("Temp/Wave13hud.raw");
            try
            {
                var vehicle = root.AddComponent<VehicleBody>();
                vehicle.Initialize(VehicleDataAsset.LoadDefault());
                vehicle.enabled = false;
                root.GetComponent<Rigidbody>().isKinematic = true;
                hud = DrivingHud.Create(null, new DrivingHudContext { Vehicle = vehicle, DevDiagnostics = true }, overlay: true);
                hud.enabled = false;
                hud.OverrideScreen(new Vector2(1920, 1080), new Rect(0, 0, 1920, 1080), 96, desktop: true);
                var label = hud.transform.Find("SafeArea/Telemetry/Body").GetComponent<Text>();
                var deadline = typeof(DrivingHud).GetField("m_NextTelemetry", BindingFlags.Instance | BindingFlags.NonPublic);
                Profiler.logFile = path;
                Profiler.enableBinaryLog = true;
                Profiler.enabled = true;
                yield return null;
                yield return null;


                for (int group = 0; group < Names.Length; group++)
                {
                    bool visible = group < 2;
                    bool changing = group == 1 || group == 3;
                    hud.SetTelemetryVisible(visible);
                    Assert.AreEqual(visible, hud.TelemetryVisible);
                    var marker = new ProfilerMarker(Names[group]);
                    string frozen = label.text;
                    // Warm both signs. Only RefreshNow and the positive control enter the marker.
                    for (int i = -8; i < Samples; i++)
                    {
                        bool negative = changing && (i & 1) != 0;
                        vehicle.Input.Steer = negative ? -0.134f : 0.134f;
                        deadline.SetValue(hud, 0f);
                        if (i < 0) hud.RefreshNow();
                        else
                        {
                            using (marker.Auto())
                            {
                                hud.RefreshNow();
                                if (group == 4) System.GC.KeepAlive(new byte[64]);
                            }
                        }
                        if (visible) StringAssert.Contains(negative ? "skręt -0,13" : "skręt +0,13", label.text);
                        else Assert.AreSame(frozen, label.text);
                    }
                }
                yield return null;
                yield return null;
                Profiler.enabled = false;
                Profiler.enableBinaryLog = false;
                Profiler.logFile = "";
                Assert.IsTrue(ProfilerDriver.LoadProfile(path, false), "HUD profile");
                VerifyCapture();
            }
            finally
            {
                Profiler.enabled = false;
                Profiler.enableBinaryLog = false;
                Profiler.logFile = previousLog;
                Profiler.enableBinaryLog = binary;
                Profiler.enabled = recording;
                if (hud != null) Object.Destroy(hud.gameObject);
                Object.Destroy(root);
            }
        }

        static void VerifyCapture()
        {
            var bytes = new long[Names.Length];
            var calls = new int[Names.Length];
            for (int frame = ProfilerDriver.firstFrameIndex; frame <= ProfilerDriver.lastFrameIndex; frame++)
            {
                using var data = ProfilerDriver.GetRawFrameDataView(frame, 0);
                if (!data.valid) continue;
                int alloc = data.GetMarkerId("GC.Alloc");
                for (int i = 0; i < data.sampleCount; i++)
                {
                    int group = System.Array.IndexOf(Names, data.GetSampleName(i));
                    if (group < 0) continue;
                    calls[group]++;
                    int end = i + data.GetSampleChildrenCountRecursive(i);
                    while (i < end)
                        if (data.GetSampleMarkerId(++i) == alloc)
                            bytes[group] += data.GetSampleMetadataAsLong(i, 0);
                }
            }
            for (int i = 0; i < Names.Length; i++)
            {
                Debug.Log($"{Names[i]} calls={calls[i]} bytes={bytes[i]}");
                Assert.AreEqual(Samples, calls[i], Names[i]);
            }
            Assert.GreaterOrEqual(bytes[4] - bytes[2], 64L * Samples);
            Assert.Zero(bytes[0]);
            Assert.Zero(bytes[2]);
            Assert.Zero(bytes[3]);
            Assert.Greater(bytes[1], bytes[0]);
        }
    }
}
#endif
