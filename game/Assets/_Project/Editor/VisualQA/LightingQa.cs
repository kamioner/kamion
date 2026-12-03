using System;
using System.Globalization;
using Game.Rendering;
using UnityEngine;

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
            if (environment?.Model == null) throw new InvalidOperationException("Lighting audit requires EnvironmentLighting.");
            var p = camera.transform.position;
            var d = camera.transform.forward;
            var sun = Shader.GetGlobalVector("_KamionGISun");
            var gi = Shader.GetGlobalVector("_KamionGIHeight");
            var map = WorldSkyVisibility.Active;
            string mapScene = map != null && map.map != null ? map.gameObject.scene.name : "none";
            float ev = -Mathf.Log(1.2f * environment.Model.Exposure, 2f);
            return FormattableString.Invariant(
                $"[LIGHTING] camera={id} pos={p.x:R},{p.y:R},{p.z:R} dir={d.x:R},{d.y:R},{d.z:R} vfov={camera.fieldOfView:R} ev={ev:R} mapScene={mapScene} gi={gi.w:R} sunG={sun.x:R} sunB={sun.y:R} farSun={sun.z:R}");
        }
    }
}
