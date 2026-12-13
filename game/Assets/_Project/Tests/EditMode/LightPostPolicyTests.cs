using System.Linq;
using Game.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Tests
{
    public class LightPostPolicyTests
    {
        [Test]
        public void CameraReplacementReappliesSkyAndOutputDitherIndependentlyOfMsaa()
        {
            const string sky = "_KamionSkyDitherOff";
            float previousSky = Shader.GetGlobalFloat(sky);
            var msaa = RenderOverrides.Msaa;
            var output = RenderOverrides.Dither;
            var preLut = RenderOverrides.SkyDither;
            var first = new GameObject("First").AddComponent<Camera>();
            var next = new GameObject("Replacement").AddComponent<Camera>();
            try
            {
                var high = QualityProfile.Defaults().Single(t => t.name == "High");
                var low = QualityProfile.Defaults().Single(t => t.name == "Low");
                var pc = PcGraphicsTiers.Overlay(high);
                Assert.AreEqual(UpscalingFilterSelection.Auto, pc.upscalingFilter);
                Assert.AreEqual(4, pc.msaa);

                void Check(Camera camera, QualityProfile.Tier tier, bool final, float skyOff, bool allowMsaa)
                {
                    QualityProfileApplier.ApplyCameraAndSky(RenderOverrides.ApplyTo(tier), camera);
                    var data = camera.GetUniversalAdditionalCameraData();
                    Assert.AreEqual(final, data.dithering);
                    Assert.AreEqual(skyOff, Shader.GetGlobalFloat(sky));
                    Assert.AreEqual(allowMsaa, camera.allowMSAA);
                    Assert.AreEqual(AntialiasingMode.None, data.antialiasing);
                }

                RenderOverrides.Msaa = null;
                RenderOverrides.Dither = RenderOverrides.SkyDither = null;
                Check(first, pc, true, 1f, true);
                RenderOverrides.Msaa = 1;
                Check(first, pc, true, 1f, false);
                RenderOverrides.Msaa = null;
                RenderOverrides.Dither = false;
                Check(first, pc, false, 1f, true);
                RenderOverrides.Dither = null;
                RenderOverrides.SkyDither = true;
                Check(first, pc, true, 0f, true);
                RenderOverrides.SkyDither = null;
                Check(next, low, false, 0f, true);
                Check(next, pc, true, 1f, true);
                Check(next, high, false, 1f, true);
                Check(next, PcGraphicsTiers.Overlay(low), true, 1f, true);
            }
            finally
            {
                RenderOverrides.Msaa = msaa;
                RenderOverrides.Dither = output;
                RenderOverrides.SkyDither = preLut;
                Shader.SetGlobalFloat(sky, previousSky);
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(next.gameObject);
            }
        }

        [Test]
        public void LowSunFilterOptInIsRestrictedToHighAndResetsForOtherPresets()
        {
            var lowSun = LightingPreset.CreateLowSun();
            var clear = LightingPreset.CreateClear();
            try
            {
                Assert.AreEqual(SoftShadowQuality.High, EnvironmentLighting.SunShadowFilter(lowSun, "High"));
                foreach (string tier in new[] { "Low", "Medium", "Ultra", null })
                    Assert.AreEqual(SoftShadowQuality.UsePipelineSettings, EnvironmentLighting.SunShadowFilter(lowSun, tier));
                Assert.AreEqual(SoftShadowQuality.UsePipelineSettings, EnvironmentLighting.SunShadowFilter(clear, "High"));
                lowSun.highSunShadowFilter = 0;
                Assert.AreEqual(SoftShadowQuality.UsePipelineSettings, EnvironmentLighting.SunShadowFilter(lowSun, "High"));
            }
            finally { Object.DestroyImmediate(lowSun); Object.DestroyImmediate(clear); }
        }

        [Test]
        public void PhotographicSkyAlignsSunWithoutAzimuthInducedHorizonRoll()
        {
            var preset = LightingPreset.CreateClear();
            try
            {
                Vector3 sun = preset.CreateModel().SunDirection;
                for (int azimuth = 0; azimuth < 360; azimuth += 30)
                {
                    float a = azimuth * Mathf.Deg2Rad, elevation = 48f * Mathf.Deg2Rad;
                    var sourceSun = new Vector3(Mathf.Sin(a)*Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(a)*Mathf.Cos(elevation));
                    var rotation = PhotographicClouds.SourceRotation(sun, sourceSun);
                    Assert.Less(Vector3.Angle(rotation*sun, sourceSun), 0.03f, "source sun alignment");
                    Assert.LessOrEqual(Vector3.Angle(rotation*Vector3.up, Vector3.up), 6.03f,
                        "changing azimuth must not roll the horizon; only the 42 to 48 degree elevation difference remains");
                }
            }
            finally { Object.DestroyImmediate(preset); }
        }

        [Test]
        public void HighRcasRestoresLegacyZeroButHonoursExplicitZeroAndOtherTiers()
        {
            var saved = RenderOverrides.FsrSharpness;
            try
            {
                RenderOverrides.FsrSharpness = null;
                foreach (var tier in QualityProfile.Defaults())
                {
                    var resolved = QualityProfileApplier.ApplyLightPolicy(tier);
                    Assert.AreEqual(tier.name == "High" ? 0.75f : tier.fsrSharpness, resolved.fsrSharpness, tier.name);
                    Assert.AreEqual(tier.renderScale, resolved.renderScale);
                    Assert.AreEqual(tier.postProcessing, resolved.postProcessing);
                }
                var high = QualityProfile.Defaults().Single(t => t.name == "High");
                foreach (float sharpness in new[] { 0f, 0.25f, 0.5f, 0.75f })
                {
                    RenderOverrides.FsrSharpness = sharpness;
                    Assert.AreEqual(sharpness,
                        QualityProfileApplier.ApplyLightPolicy(RenderOverrides.ApplyTo(high)).fsrSharpness,
                        "diagnostic zero must still disable RCAS");
                }
                RenderOverrides.FsrSharpness = null;
                high.upscalingFilter = UpscalingFilterSelection.Linear;
                Assert.AreEqual(0f, QualityProfileApplier.ApplyLightPolicy(high).fsrSharpness);
            }
            finally { RenderOverrides.FsrSharpness = saved; }
        }

        [Test]
        public void ClearShoulderPreservesAsphaltAndMidGreyAnchors()
        {
            var preset = LightingPreset.CreateClear();
            try
            {
                var before = new AnimationCurve(LookGrading.MasterCurveKeys(preset.lookBlackLevel, 0.7f));
                var after = new AnimationCurve(LookGrading.MasterCurveKeys(preset.lookBlackLevel, preset.lookWhiteClip));
                foreach (float scene in new[] { 0.01f, 0.03f, 0.05f, 0.08f, 0.12f, 0.18f })
                    Assert.AreEqual(LookGrading.Display(before, scene), LookGrading.Display(after, scene), 0.001f, $"scene {scene}: asphalt/mid-grey preserved");
                Assert.Less(LookGrading.Display(after, 0.8f), LookGrading.Display(before, 0.8f), "bright wall compresses without changing exposure");
                Assert.AreEqual(0f, preset.exposureCompensation);
            }
            finally { Object.DestroyImmediate(preset); }
        }

        [TestCase("Low", 0f), TestCase("Medium", 0.08f), TestCase("High", 0.08f), TestCase("Ultra", 0f)]
        public void GlassReceiverScopeAndWorkingValueBound(string name, float expected)
        {
            var tier = QualityProfile.Defaults().Single(t => t.name == name);
            Assert.AreEqual(expected, QualityProfileApplier.ArchitecturalGlassBias(tier));
            Assert.AreEqual(0f, QualityProfileApplier.ArchitecturalGlassBias(tier, -1f));
            Assert.AreEqual(0.08f, QualityProfileApplier.ArchitecturalGlassBias(tier, 1f));
        }

        [TestCase("Low"), TestCase("Medium"), TestCase("High")]
        public void SerializedPolicyAndActualPipelineAgreeWithoutOverrides(string name)
        {
            var profile = QualityProfile.Load();
            Assert.IsNotNull(profile);
            Assert.IsTrue(profile.TryGet(name, out var tier));
            var factory = QualityProfile.Defaults().Single(t => t.name == name);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/_Project/Rendering/Settings/URP_{name}.asset");
            Assert.IsNotNull(pipeline);
            Assert.AreEqual(factory.shadowDepthBias, tier.shadowDepthBias);
            Assert.AreEqual(factory.shadowNormalBias, tier.shadowNormalBias);
            Assert.AreEqual(tier.shadowDepthBias, pipeline.shadowDepthBias);
            Assert.AreEqual(tier.shadowNormalBias, pipeline.shadowNormalBias);
            Assert.AreEqual(tier.shadowResolution, pipeline.mainLightShadowmapResolution);
            Assert.AreEqual(tier.shadowCascades, pipeline.shadowCascadeCount);
            if (name == "High")
            {
                Assert.IsTrue(pipeline.fsrOverrideSharpness, "zero must not select URP's default sharpening");
                Assert.AreEqual(0f, pipeline.fsrSharpness);
                Assert.AreEqual(new Vector2(tier.cascade4Split.x, tier.cascade4Split.y), pipeline.cascade3Split);
            }
            if (name == "Low")
            {
                Assert.AreEqual(35f, pipeline.shadowDistance);
                Assert.AreEqual(1024, pipeline.mainLightShadowmapResolution);
                Assert.AreEqual(1, pipeline.shadowCascadeCount);
                Assert.AreEqual(0.4f, pipeline.shadowDepthBias);   // ADR 0240 (was 1.0 / 1.0)
                Assert.AreEqual(0.3f, pipeline.shadowNormalBias);
                Assert.IsFalse(tier.postProcessing);
            }
        }

        [Test]
        public void ImportedGlassSemanticIsRestrictedAndStillReceivesShadows()
        {
            const string directory = "Assets/_Generated/World/bialystok-industrial-c/Materials";
            // test-hygiene-s24: Assets/_Generated/World is outside git and a fresh worktree copies _Generated from main,
            // which has no imported region; FindAssets on the missing folder found 0 materials and the test failed
            // with a misleading importer message. Not imported = nothing to check; an imported region is checked fully.
            if (!AssetDatabase.IsValidFolder(directory))
                Assert.Ignore("region bialystok-industrial-c not imported in this checkout (Assets/_Generated/World is outside git): " +
                              "pwsh scripts/import-region.ps1 -Region bialystok-industrial-c");
            var flagged = AssetDatabase.FindAssets("t:Material", new[] { directory })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(m => m != null && m.HasProperty("_ArchitecturalGlass") && m.GetFloat("_ArchitecturalGlass") > 0.5f).ToArray();
            Assert.AreEqual(1, flagged.Length, "canonical importer must flag only the actual hero pane material");
            Assert.AreEqual("M_kp_glass_block", flagged[0].name);
            Assert.AreEqual("Kamion/World Surface", flagged[0].shader.name);
            Assert.AreEqual(1f, flagged[0].GetFloat("_ReceiveShadows"), "frame/structure shadows remain enabled");
        }
    }
}
