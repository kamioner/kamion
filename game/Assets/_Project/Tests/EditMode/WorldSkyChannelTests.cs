using Game.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class WorldSkyChannelTests
    {
        [Test]
        public void Runtime_PresetDirectionsKeepTheBakedChannelsAfterB089()
        {
            var go = new GameObject("B-092 rotated tile");
            go.SetActive(false);
            var low = LightingPreset.CreateLowSun();
            var clear = LightingPreset.CreateClear();
            var overcast = LightingPreset.CreateOvercast();
            var dusk = LightingPreset.CreateDusk();
            try
            {
                var gi = go.AddComponent<WorldSkyVisibility>();
                go.transform.rotation = Quaternion.Euler(0f, 37f, 0f);
                gi.sunDirs = new[] { low.CreateModel().SunDirection, clear.CreateModel().SunDirection };
                Vector2 Weights(LightingPreset preset) =>
                    gi.SunWeights(go.transform.TransformDirection(preset.CreateModel().SunDirection));

                Assert.That(Weights(low), Is.EqualTo(new Vector2(1f, 0f)));
                Assert.That(Weights(clear), Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(Weights(overcast), Is.EqualTo(new Vector2(0f, 1f)), "41°/200° still matches baked Clear");
                Assert.That(Weights(dusk), Is.EqualTo(Vector2.zero));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(low);
                Object.DestroyImmediate(clear);
                Object.DestroyImmediate(overcast);
                Object.DestroyImmediate(dusk);
            }
        }
    }
}
