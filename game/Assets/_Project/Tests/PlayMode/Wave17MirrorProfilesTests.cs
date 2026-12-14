using System.Reflection;
using Game.Controls;
using Game.UI.Driving;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave17MirrorProfilesTests
    {
        // WORKING_VALUE: synthetic angles, unrelated to the player's preferences.
        static readonly string[] Floats = {
            HudPreferences.PrefMirrorSize, HudPreferences.PrefMirrorDrop, HudPreferences.PrefMirrorInset,
            HudPreferences.PrefMirrorYaw, HudPreferences.PrefMirrorPitch,
            HudPreferences.PrefReverseYaw, HudPreferences.PrefReversePitch
        };
        static readonly string[] Ints = { HudPreferences.PrefDetail, HudPreferences.PrefCab, HudPreferences.PrefMirrorWide };

        static float? ReadFloat(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key) : (float?)null;
        static int? ReadInt(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;

        internal static void Apply(DrivingHud hud, VehicleBody vehicle, int gear)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            vehicle.Model.Amt.ForceState(gear, true);
            typeof(DrivingHud).GetField("m_Ctx", flags).SetValue(hud, new DrivingHudContext { Vehicle = vehicle });
            typeof(DrivingHud).GetMethod("ApplyMirrorAdjust", flags).Invoke(hud, null);
        }

        [Test]
        public void LegacySave_ReverseOnlyEdit_ReloadAndActualGearRoundTrip()
        {
            var floats = System.Array.ConvertAll(Floats, ReadFloat);
            var ints = System.Array.ConvertAll(Ints, ReadInt);
            var previous = HudPreferences.Current;
            float yaw = RenderTextureMirror.AdjustYawOutDeg, pitch = RenderTextureMirror.AdjustPitchDownDeg;
            bool pan = RenderTextureMirror.TrailerPanEnabled;
            var go = new GameObject("B341");
            go.SetActive(false);
            try
            {
                PlayerPrefs.SetFloat(HudPreferences.PrefMirrorYaw, 1f);
                PlayerPrefs.SetFloat(HudPreferences.PrefMirrorPitch, -1f);
                PlayerPrefs.DeleteKey(HudPreferences.PrefReverseYaw);
                PlayerPrefs.DeleteKey(HudPreferences.PrefReversePitch);
                HudPreferences.Reload();
                var p = HudPreferences.Current;
                Assert.AreEqual(1f, p.ReverseYawOut);
                Assert.AreEqual(-1f, p.ReversePitchDown);
                p.ReverseYawOut = -3f;
                p.ReversePitchDown = 3f;
                Assert.IsFalse(p.SameAs(HudPreferences.Current));
                HudPreferences.Set(p);
                var vehicle = go.AddComponent<VehicleBody>();
                vehicle.Initialize(Resources.Load<VehicleDataAsset>(VehicleDataAsset.DefaultResourcePath));
                var hud = go.AddComponent<DrivingHud>();
                // Initialize leaves the requested selector in D throughout this sequence.
                for (int pass = 0; pass < 2; pass++)
                {
                    if (pass == 1) HudPreferences.Reload();
                    Assert.IsTrue(p.SameAs(HudPreferences.Current));
                    int version = HudPreferences.Version;
                    foreach (int gear in new[] { 1, -1, 1, -1, 0 })
                    {
                        Apply(hud, vehicle, gear);
                        Assert.AreEqual(gear < 0 ? -3f : 1f, RenderTextureMirror.AdjustYawOutDeg);
                        Assert.AreEqual(gear < 0 ? 3f : -1f, RenderTextureMirror.AdjustPitchDownDeg);
                        Assert.AreEqual(pan, RenderTextureMirror.TrailerPanEnabled);
                        Assert.AreEqual(version, HudPreferences.Version);
                    }
                }
                p.MirrorYawOut = 2f;
                HudPreferences.Set(p);
                HudPreferences.Reload();
                Assert.AreEqual(-3f, HudPreferences.Current.ReverseYawOut);
                PlayerPrefs.DeleteKey(HudPreferences.PrefReversePitch);
                HudPreferences.Reload();
                Assert.AreEqual(-3f, HudPreferences.Current.ReverseYawOut);
                Assert.AreEqual(-1f, HudPreferences.Current.ReversePitchDown);
            }
            finally
            {
                for (int i = 0; i < Floats.Length; i++)
                    if (floats[i].HasValue) PlayerPrefs.SetFloat(Floats[i], floats[i].Value);
                    else PlayerPrefs.DeleteKey(Floats[i]);
                for (int i = 0; i < Ints.Length; i++)
                    if (ints[i].HasValue) PlayerPrefs.SetInt(Ints[i], ints[i].Value);
                    else PlayerPrefs.DeleteKey(Ints[i]);
                PlayerPrefs.Save();
                HudPreferences.Reload();
                HudPreferences.OverrideForSession(previous);
                RenderTextureMirror.AdjustYawOutDeg = yaw;
                RenderTextureMirror.AdjustPitchDownDeg = pitch;
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void InvalidReverseAxisFallsBackToValidatedDriveAngle()
        {
            var p = HudPrefsData.Defaults;
            p.MirrorYawOut = -6f;
            p.MirrorPitchDown = 1f;
            p.ReverseYawOut = float.NaN;
            p.ReversePitchDown = 4f;
            p.Sanitize();
            Assert.AreEqual(-6f, p.ReverseYawOut);
            Assert.AreEqual(1f, p.ReversePitchDown);
            p.ReverseYawOut = 6f;
            p.ReversePitchDown = -3f;
            p.Sanitize();
            Assert.AreEqual(6f, p.ReverseYawOut);
            Assert.AreEqual(-3f, p.ReversePitchDown);
        }
    }
}
#if UNITY_EDITOR
namespace Game.Tests
{
    using Game.Gameplay;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    static class MirrorProfilePreview
    {
        [InitializeOnLoadMethod]
        static void Register()
        {
            string mode = System.Environment.GetEnvironmentVariable("B341_PREVIEW");
            if (!Application.isBatchMode || (mode != "D" && mode != "R")) return;
            EditorSceneManager.sceneOpened += (scene, _) =>
            {
                if (scene.name != "DrivingLab") return;
                var lab = Object.FindAnyObjectByType<DrivingLabBootstrap>();
                if (!lab.vehicle || !lab.vehicle.Data)
                {
                    if (lab.vehicle) lab.vehicle.gameObject.SetActive(false);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/_Project/Vehicle/Runtime/Prefabs/Tractor4x2_Graybox.prefab");
                    lab.vehicle = Object.Instantiate(prefab).GetComponent<VehicleBody>();
                }
                // WORKING_VALUE
                var p = HudPrefsData.Defaults;
                p.MirrorYawOut = 1f;
                p.MirrorPitchDown = -1f;
                p.ReverseYawOut = -3f;
                p.ReversePitchDown = 3f;
                HudPreferences.OverrideForSession(p);
                lab.vehicle.Initialize(lab.vehicle.Data);
                var host = new GameObject("B341");
                host.SetActive(false);
                Wave17MirrorProfilesTests.Apply(host.AddComponent<DrivingHud>(), lab.vehicle, mode == "R" ? -1 : 1);
                Debug.Log($"B341 {mode} yaw={RenderTextureMirror.AdjustYawOutDeg} pitch={RenderTextureMirror.AdjustPitchDownDeg}");
            };
        }
    }
}
#endif
