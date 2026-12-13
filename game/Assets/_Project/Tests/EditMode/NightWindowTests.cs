using Game.Rendering;
using Game.Rendering.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>ADR 0192: lit windows (shares, data textures, material flags), twilight horizon without magenta, lamp glare mesh.</summary>
    public class NightWindowTests
    {
        [Test]
        public void SwitchOn_OffByDay_FullAtDusk_Monotone()
        {
            Assert.AreEqual(0f, NightWindows.SwitchOn(20f), 1e-6f);
            Assert.AreEqual(0f, NightWindows.SwitchOn(4f), 1e-6f);
            Assert.AreEqual(1f, NightWindows.SwitchOn(-6f), 1e-6f);
            float prev = -1f;
            for (float e = 6f; e >= -20f; e -= 0.5f)
            {
                float s = NightWindows.SwitchOn(e);
                Assert.GreaterOrEqual(s, prev - 1e-6f, $"switch-on not monotone at {e}");
                prev = s;
            }
        }

        [Test]
        public void Shares_PlausibleAtDuskAndNight()
        {
            var dusk = NightWindows.BaseShares(-6f, LightingPreset.DuskClockHour);
            var night = NightWindows.BaseShares(-18f, LightingPreset.NightClockHour);
            Assert.That(dusk.x, Is.InRange(0.2f, 0.3f), "flats lit at the end of civil twilight (ADR 0199: photo counts 6-28 %)");
            Assert.That(dusk.y, Is.GreaterThan(night.y), "offices empty later");
            Assert.That(night.x, Is.GreaterThanOrEqualTo(dusk.x), "more flats lit later");
            for (int i = 0; i < 4; i++) Assert.That(dusk[i], Is.InRange(0f, 1f));
        }

        [Test]
        public void NightData_TexturesLoadWithExactIdTexels()
        {
            foreach (var n in new[] { "Night/T_NightAtlasId", "Night/T_NightFarId" })
            {
                var t = Resources.Load<Texture2D>(n);
                Assert.IsNotNull(t, n);
                Assert.AreEqual(FilterMode.Point, t.filterMode, n + ": the id must be point sampled");
                Assert.AreEqual(1, t.mipmapCount, n + ": no mips on the id");
                Assert.AreEqual(TextureFormat.RGBA32, t.format, n + ": uncompressed (block compression splits windows)");
            }
            foreach (var n in new[] { "Night/T_NightAtlasT", "Night/T_NightFarT" })
            {
                var t = Resources.Load<Texture2D>(n);
                Assert.IsNotNull(t, n);
                var id = Resources.Load<Texture2D>(n.Substring(0, n.Length - 1) + "Id");
                Assert.AreEqual(id.width * 2, t.width);
                Assert.AreEqual(id.height * 2, t.height);
                Assert.Greater(t.mipmapCount, 1, n + ": transmission needs mips (no shimmer)");
            }
            Assert.IsNotNull(Resources.Load<Material>("Night/M_LampGlare"));
        }

        [Test]
        public void OfficeMask_UsesWindowHashClockAndOpaquePaneVeto()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Office mask requires a graphics device.");

            // Compare on GPU so hash rounding follows the same backend as the production include.
            const string source = @"Shader ""Hidden/Kamion/Tests/OfficeMask"" {
SubShader { Pass {
    ZTest Always Cull Off ZWrite Off
    HLSLPROGRAM
    #pragma target 4.5
    #pragma vertex vert_img
    #pragma fragment frag
    #include ""UnityCG.cginc""
    #define _NIGHTWIN 1
    #include ""Assets/_Project/Rendering/Shaders/KamionNightWindows.hlsl""
    #ifndef LOAD_TEXTURE2D
    #define LOAD_TEXTURE2D(tex, pos) tex.Load(int3(pos, 0))
    #endif
    Texture2D _KamionNightAtlasT, _KamionNightFarT;
    float4 frag(v2f_img i) : SV_Target
    {
        float2 cell = floor(i.pos.xy);
        float3 anchor = float3((cell.x + 0.5) * 1.5, (cell.y + 0.5) * 3.3, 3.5);
        float2 auv = float2(0.25, 0.25);
        float4 ts = float4(1,1,1,1);
        bool farRows = false;
        float lit = KamionNightWindow(anchor, 3.0, 0.5, 0.0, float3(1,1,1)).r;
        farRows = true;
        float gap = KamionNightWindow(anchor, 3.0, 0.5, 0.0, float3(1,1,1)).r;
        return float4(lit > 0, KamionNwHash(floor(anchor), 1.0) < _KamionWindows.y, gap > 0, 1);
    }
    ENDHLSL
} } }";
            var shader = UnityEditor.ShaderUtil.CreateShaderAsset(source, false);
            var material = new Material(shader);
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(16, 128, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var pixels = new Texture2D(16, 128, TextureFormat.RGBA32, false, true);
            try
            {
                material.SetTexture("_KamionNightAtlasT", Texture2D.whiteTexture);
                material.SetTexture("_KamionNightFarT", Texture2D.blackTexture);
                material.SetVector("_KamionWindowsLum", Vector4.one);
                foreach (float share in new[] { 0f, NightWindows.OfficeShareAtHour(22f), NightWindows.OfficeShareAtHour(16f) })
                {
                    material.SetVector("_KamionWindows", new Vector4(0, share, 0, 0));
                    Graphics.Blit(null, target, material);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, 16, 128), 0, 0);
                    int lit = 0;
                    foreach (var pixel in pixels.GetPixels32())
                    {
                        Assert.AreEqual(pixel.g, pixel.r, "office decision must follow the window hash");
                        Assert.AreEqual(0, pixel.b, "opaque pane with nonzero filtered transmission");
                        if (pixel.r > 0) lit++;
                    }
                    if (share > 0) Assert.That(lit, Is.InRange(1, pixels.width * pixels.height - 1));
                    else Assert.Zero(lit);
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(shader);
            }
        }

        [Test]
        public void MaterialModes()
        {
            Assert.AreEqual(1, NightWindowAssets.ModeFor("facade_atlas"));
            Assert.AreEqual(1, NightWindowAssets.ModeFor("M_facade_atlas"));
            Assert.AreEqual(2, NightWindowAssets.ModeFor("plaster_grey__far_block"));
            Assert.AreEqual(0, NightWindowAssets.ModeFor("far_field_buildings"));
            Assert.AreEqual(0, NightWindowAssets.ModeFor("glass"));
            var m = new Material(Shader.Find("Kamion/World PBR"));
            try
            {
                Assert.IsTrue(NightWindowAssets.ApplyMaterial(m, "plaster_grey__far_office"));
                Assert.IsTrue(m.IsKeywordEnabled("_NIGHTWIN"));
                Assert.AreEqual(2f, m.GetFloat("_NightWindows"));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void DuskSky_NoMagentaInTheLowDome_HorizonTowardSunWarm()
        {
            var m = LightingPreset.CreateDusk().CreateModel();
            int magenta = 0, n = 0;
            var bad = new System.Text.StringBuilder();
            for (int gi = 0; gi <= 18; gi++)
            for (int zi = 0; zi <= 6; zi++)
            {
                float cosT = Mathf.Sin(zi * 4f * Mathf.Deg2Rad);            // 0..24 deg above the horizon
                var c = m.ChromaAt(cosT, gi * 10f * Mathf.Deg2Rad);
                n++;
                // luminance-1 chroma; a pale lavender between LUT cells (excess ~0.05) is not pink
                if (Mathf.Min(c.r, c.b) - c.g > 0.06f) { magenta++; bad.Append($" [elev {zi * 4} gamma {gi * 10}: {c.r:F2} {c.g:F2} {c.b:F2}]"); }
            }
            Assert.AreEqual(0, magenta, $"magenta chroma in {magenta}/{n} samples of the low dome:{bad}");
            var h = m.ChromaAt(Mathf.Sin(2f * Mathf.Deg2Rad), 0f);
            Assert.Less(h.b, h.g, $"horizon toward the sun must be orange-yellow (B < G): {h}");
            Assert.Greater(h.r, h.g, $"horizon toward the sun warm: {h}");
        }

        [Test]
        public void SuppressMagenta_LeavesBlueAndOrangeAlone()
        {
            var blue = new Color(0.6f, 0.9f, 1.8f);
            Assert.AreEqual(blue, SkyModel.SuppressTwilightMagenta(blue, 1f, 1f));
            var orange = new Color(1.6f, 0.9f, 0.4f);
            Assert.AreEqual(orange, SkyModel.SuppressTwilightMagenta(orange, 1f, 1f));
            var pink = SkyModel.SuppressTwilightMagenta(new Color(1.3f, 0.9f, 1.2f), 1f, 1f);
            Assert.Less(pink.b, pink.g);
        }

        [Test]
        public void LampGlare_FourVerticesPerHead_OffByDay()
        {
            try
            {
                var heads = new[] { new Vector3(0, 8, 0), new Vector3(30, 8, 0), new Vector3(60, 8, 5) };
                LampGlare.Sync(heads, 3, 1f, 0.06f, new Color(1f, 0.93f, 0.82f));
                Assert.AreEqual(3, LampGlare.Count);
                Assert.AreEqual(12, LampGlare.MeshForTests.vertexCount);
                Assert.AreEqual(18, LampGlare.MeshForTests.triangles.Length);
                Assert.IsTrue(LampGlare.MeshForTests.bounds.Contains(new Vector3(60, 8, 5)));
                LampGlare.Sync(heads, 3, 0f, 0.06f, Color.white);     // lamps off: hidden, mesh kept
                Assert.AreEqual(3, LampGlare.Count);
            }
            finally { LampGlare.Dispose(); }
        }
    }
}
