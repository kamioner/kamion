using System;
using System.Globalization;
using System.Security.Cryptography;
using Game.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.VisualQA
{
    static class LightingQa
    {
        public static Quaternion ParseSkyView(string value)
        {
            var angles = value.Split(',');
            if (angles.Length != 2 ||
                !float.TryParse(angles[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float yaw) ||
                !float.TryParse(angles[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float elevation) ||
                !(yaw >= 0f && yaw < 360f && elevation > -90f && elevation < 90f))
                throw new ArgumentException("-qaSkyView expects yaw in [0, 360) and elevation in (-90, 90), in degrees.");
            return Quaternion.Euler(-elevation, yaw, 0f);
        }

        public static string Describe(Camera camera, string id, EnvironmentLighting environment)
        {
            var model = environment?.Model;
            var preset = environment?.Active;
            if (model == null || preset == null)
                throw new InvalidOperationException("Lighting audit requires an active EnvironmentLighting preset.");
            var p = camera.transform.position;
            var d = camera.transform.forward;
            var sun = Shader.GetGlobalVector("_KamionGISun");
            var gi = Shader.GetGlobalVector("_KamionGIHeight");
            var map = WorldSkyVisibility.Active;
            string mapScene = map != null && map.map != null ? map.gameObject.scene.name : "none";
            float ev = -Mathf.Log(1.2f * model.Exposure, 2f);
            float wet = Shader.GetGlobalVector("_KamionWet").x;
            int ssao = CameraHasSsao(camera) ? 1 : 0;
            return FormattableString.Invariant(
                $"[LIGHTING] camera={id} pos={p.x:R},{p.y:R},{p.z:R} dir={d.x:R},{d.y:R},{d.z:R} vfov={camera.fieldOfView:R} ev={ev:R} mapScene={mapScene} gi={gi.w:R} sunG={sun.x:R} sunB={sun.y:R} farSun={sun.z:R} preset={preset.name} wb={model.WhiteBalanceAdaptation:R} wet={wet:R} ssao={ssao}");
        }

        public static string PngSha256(byte[] png)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(png)).Replace("-", "").ToLowerInvariant();
        }

        static bool CameraHasSsao(Camera camera)
        {
            var asset = UniversalRenderPipeline.asset;
            if (asset == null) throw new InvalidOperationException("Lighting audit requires an active URP asset.");
            var renderer = camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)
                ? data.scriptableRenderer
                : asset.scriptableRenderer;
            var renderers = asset.rendererDataList;
            for (int i = 0; i < renderers.Length; i++)
            {
                var rendererData = renderers[i];
                if (rendererData == null || asset.GetRenderer(i) != renderer) continue;
                foreach (var feature in rendererData.rendererFeatures)
                    if (feature is ScreenSpaceAmbientOcclusion && feature.isActive) return true;
                return false;
            }
            throw new InvalidOperationException("Lighting audit could not identify the camera's URP renderer.");
        }
    }
}
