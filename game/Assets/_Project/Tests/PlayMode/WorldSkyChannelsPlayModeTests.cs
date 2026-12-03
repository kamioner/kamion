using Game.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class WorldSkyChannelsPlayModeTests
    {
        [Test]
        public void PushReflectsLiveSunAndDisablingMapClearsShaderWeights()
        {
            var oldSun = RenderSettings.sun;
            var oldMap = WorldSkyVisibility.Active;
            var host = new GameObject("B-092 lighting probe");
            host.SetActive(false);
            var map = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            var sunObject = new GameObject("B-092 sun");
            try
            {
                var sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1f;
                RenderSettings.sun = sun;
                var gi = host.AddComponent<WorldSkyVisibility>();
                gi.map = map;
                Vector3 low = new Vector3(0.85f, 0.16f, 0.49f).normalized;
                Vector3 clear = new Vector3(-0.25f, 0.67f, -0.7f).normalized;
                gi.sunDirs = new[] { low, clear };
                // The channel weights are written independently of the tier's far-shadow switch.
                host.SetActive(true);
                Vector4 Push(Vector3 direction)
                {
                    sun.transform.rotation = Quaternion.LookRotation(-direction);
                    gi.Push();
                    return Shader.GetGlobalVector("_KamionGISun");
                }

                var weights = Push(low);
                Assert.That(new Vector2(weights.x, weights.y), Is.EqualTo(new Vector2(1f, 0f)));
                weights = Push(clear);
                Assert.That(new Vector2(weights.x, weights.y), Is.EqualTo(new Vector2(0f, 1f)));
                weights = Push(Vector3.forward);
                Assert.That(new Vector2(weights.x, weights.y), Is.EqualTo(Vector2.zero));
                sun.intensity = 0f;
                weights = Push(clear);
                Assert.That(new Vector2(weights.x, weights.y), Is.EqualTo(Vector2.zero));
                host.SetActive(false);
                Assert.That(Shader.GetGlobalVector("_KamionGIHeight").w, Is.Zero);
                Assert.That(Shader.GetGlobalVector("_KamionGISun"), Is.EqualTo(Vector4.zero));
            }
            finally
            {
                host.SetActive(false);
                RenderSettings.sun = oldSun;
                if (oldMap != null && oldMap.isActiveAndEnabled)
                {
                    // Refresh both registration and uniforms if a prior test left a world scene active.
                    oldMap.enabled = false;
                    oldMap.enabled = true;
                }
                Object.Destroy(host);
                Object.Destroy(sunObject);
                Object.Destroy(map);
            }
        }
    }
}
