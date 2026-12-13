using Game.Editor.VisualQA;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using P = Game.Vehicle.Runtime.LampPhotometry;

namespace Game.Tests.EditMode
{
    public sealed class G12BrakeReleaseTests
    {
        const float Tolerance = 1e-4f; // GPU precision as in LampRegulationTests

        static bool MeetsContrast(float tail, float stop) =>
            tail > 0 && stop >= P.MinStopToTailRatio * tail;

        [Test]
        public void EqualLevelsFailContrast()
        {
            float tail = (float)P.DisplayedMax(P.TailNits, P.TailBrake, 1e-3);
            Assert.That(tail, Is.Positive);
            Assert.That(MeetsContrast(tail, tail), Is.False);
        }

        [TestCase(false, 1e-3f)]
        [TestCase(true, 1e-3f)]
        [TestCase(false, 1e-2f)]
        [TestCase(true, 1e-2f)]
        public void ReleaseRestoresTail(bool indicating, float exposure)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Linear lamp readback requires a graphics device");

            var texture = Shader.GetGlobalTexture("_TruckLightState");
            float scale = Shader.GetGlobalFloat("_TruckLightNitsScale");
            float previousExposure = Shader.GetGlobalFloat("_KamionExposure");
            var rearMin = Shader.GetGlobalVector("_KamionRearMin");
            var lamp = new GameObject("B-064 synthetic lamp");
            try
            {
                var lights = lamp.AddComponent<TruckLights>();
                lights.forceLowBeam = true;
                lights.indicatorLever = indicating ? -1 : 0;
                lights.flasherLit = indicating;
                // One constant texel centre per mask, independent of paint colour conversion.
                float Red(int group)
                {
                    string u = ((group + 0.5) / P.StateTexels).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                    string state = $"SAMPLE_TEXTURE2D_LOD(_TruckLightState, sampler_point_clamp, float2({u},0.5),0)";
                    var probe = TruckPaintProbe.BuildProbeShader(
                        $"TruckLampHueLimitRef(TruckLampRadiance({state}.rgb), TruckLampRadiance({state}.aaa).x, " +
                        "_LampHueKnee, _LampHueCeiling).rrr");
                    Shader.SetGlobalFloat("_KamionExposure", exposure);
                    Assert.That(Shader.GetGlobalTexture("_TruckLightState"), Is.EqualTo(lights.StateTexture));
                    return TruckPaintProbe.Read(probe, 1f, false, true, out _);
                }

                (float combined, float tail, float stop, float left) Sample(bool brake)
                {
                    lights.forceBrake = brake;
                    lights.Refresh();
                    return (Red(P.TailBrake), Red(P.Tail), Red(P.Stop), Red(P.IndL));
                }

                var before = Sample(false);
                var braking = Sample(true);
                var after = Sample(false);
                Debug.Log($"B-064 E={exposure:R} left={indicating} linear R " +
                    $"mask=({P.TailBrake},{P.Tail},{P.Stop},{P.IndL}) {before} -> {braking} -> {after}");

                Assert.That(MeetsContrast(before.combined, braking.combined), Is.True, "tractor");
                Assert.That(MeetsContrast(braking.tail, braking.stop), Is.True, "trailer");
                Assert.That(before.tail, Is.Positive);
                Assert.That(before.stop, Is.Zero.Within(Tolerance));
                Assert.That(braking.tail, Is.EqualTo(before.tail).Within(Tolerance));
                Assert.That(after.combined, Is.EqualTo(before.combined).Within(Tolerance));
                Assert.That(after.tail, Is.EqualTo(before.tail).Within(Tolerance));
                Assert.That(after.stop, Is.Zero.Within(Tolerance));
                if (indicating) Assert.That(before.left, Is.Positive);
                else Assert.That(before.left, Is.Zero.Within(Tolerance));
                Assert.That(braking.left, Is.EqualTo(before.left).Within(Tolerance));
                Assert.That(after.left, Is.EqualTo(before.left).Within(Tolerance));
            }
            finally
            {
                Object.DestroyImmediate(lamp);
                Shader.SetGlobalTexture("_TruckLightState", texture);
                Shader.SetGlobalFloat("_TruckLightNitsScale", scale);
                Shader.SetGlobalFloat("_KamionExposure", previousExposure);
                Shader.SetGlobalVector("_KamionRearMin", rearMin);
            }
        }
    }
}
